using System;
using UnityEngine;
using ECS.Core;

namespace ECS.Humans
{
    /// <summary>
    /// Local, offline access ledger for optional first-person exploration.
    /// Civilization simulation time is deliberately not referenced or modified here.
    /// A rewarded-ad adapter must call CompleteRewardedAd(true) only after its
    /// provider has verified the reward callback (prefer server-side verification).
    /// </summary>
    public sealed class CharacterExplorationAccessSystem : MonoBehaviour
    {
        private const string Prefix = "ECS.Exploration.";
        private const double DailyFreeSeconds = 300d;
        private static readonly double[] RewardSeconds = { 0d, 180d, 180d, 240d };
        private const double MinimumResetIntervalSeconds = 24d * 60d * 60d;

        [SerializeField] private FirstPersonPlayerController player;
        [SerializeField] private SimulationDriver simulation;
        [SerializeField] private bool gameplayPaused;
        [SerializeField] private bool loadingScreenActive;

        private double freeSecondsRemaining;
        private double rewardedSecondsRemaining;
        private long lastObservedUtcTicks;
        private long lastFreeResetUtcTicks;
        private int rewardedAdsToday;
        private bool rewardedAdInFlight;
        private bool applicationPaused;
        private bool explorationActive;
        private double saveAccumulator;
        private string statusMessage = "Civilization Overview is always free.";

        public double FreeSecondsRemaining => freeSecondsRemaining;
        public double RewardedSecondsRemaining => rewardedSecondsRemaining;
        public double TotalSecondsRemaining => freeSecondsRemaining + rewardedSecondsRemaining;
        public int RewardedAdsToday => rewardedAdsToday;
        public bool RewardedAdInFlight => rewardedAdInFlight;
        public string StatusMessage => statusMessage;
        public bool IsExplorationActive => explorationActive;

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<FirstPersonPlayerController>();
            if (simulation == null) simulation = FindFirstObjectByType<SimulationDriver>();
            LoadLedger();
            RefreshDailyAllowance();
        }

        private void Update()
        {
            RefreshDailyAllowance();
            if (!explorationActive || applicationPaused || gameplayPaused || loadingScreenActive ||
                Time.timeScale <= 0f || (simulation != null && simulation.Clock != null && simulation.Clock.SpeedMultiplier <= 0f) || !Application.isFocused ||
                player == null || !player.IsFirstPerson)
                return;

            double delta = Math.Max(0d, Time.unscaledDeltaTime);
            ConsumeActiveTime(delta);
            saveAccumulator += delta;
            if (saveAccumulator >= 1d) SaveLedger();

            if (TotalSecondsRemaining <= 0.0001d)
            {
                SaveLedger();
                explorationActive = false;
                statusMessage = "Exploration time is finished. Civilization Overview remains available.";
                if (player != null) player.SetFirstPerson(false);
            }
        }

        public bool TryBeginExploration()
        {
            RefreshDailyAllowance();
            if (TotalSecondsRemaining <= 0.0001d)
            {
                statusMessage = "No exploration time remains. You can return tomorrow or use an optional rewarded ad when available.";
                return false;
            }
            explorationActive = true;
            statusMessage = "Character Exploration is active.";
            return true;
        }

        public void EndExploration()
        {
            explorationActive = false;
            SaveLedger();
        }

        public void SetGameplayPaused(bool paused) { gameplayPaused = paused; }
        public void SetLoadingScreenActive(bool active) { loadingScreenActive = active; }

        /// <summary>Call before presenting an opt-in rewarded ad. No ad is requested here.</summary>
        public bool TryBeginRewardedAd()
        {
            RefreshDailyAllowance();
            if (rewardedAdInFlight || rewardedAdsToday >= 3)
            {
                statusMessage = "The daily rewarded-ad limit has been reached.";
                return false;
            }
            rewardedAdInFlight = true;
            statusMessage = "Rewarded ad requested. No time is granted until verified completion.";
            return true;
        }

        /// <summary>
        /// Adapter callback. Pass true only for a provider-verified completed reward;
        /// pass false for unavailable, skipped, failed or unverified ads.
        /// </summary>
        public bool CompleteRewardedAd(bool rewardVerified)
        {
            if (!rewardedAdInFlight) return false;
            rewardedAdInFlight = false;
            if (!rewardVerified)
            {
                statusMessage = "The ad did not complete successfully. Existing exploration time is unchanged.";
                SaveLedger();
                return false;
            }

            rewardedAdsToday++;
            rewardedSecondsRemaining += RewardSeconds[rewardedAdsToday];
            statusMessage = "Reward verified. " + RewardSeconds[rewardedAdsToday] / 60d +
                " minutes of exploration time added.";
            SaveLedger();
            return true;
        }

        public void CancelRewardedAd()
        {
            if (!rewardedAdInFlight) return;
            rewardedAdInFlight = false;
            statusMessage = "Rewarded ad unavailable. Existing exploration time is unchanged.";
        }

        public static double GetRewardSecondsForAdCount(int completedAds)
        {
            if (completedAds < 1 || completedAds > 3) return 0d;
            return RewardSeconds[completedAds];
        }

        public static void ConsumeTime(ref double freeSeconds, ref double rewardedSeconds, double elapsedSeconds)
        {
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds <= 0d) return;
            freeSeconds = Math.Max(0d, freeSeconds);
            rewardedSeconds = Math.Max(0d, rewardedSeconds);
            double freeUse = Math.Min(freeSeconds, elapsedSeconds);
            freeSeconds -= freeUse;
            double remainder = elapsedSeconds - freeUse;
            if (remainder > 0d) rewardedSeconds = Math.Max(0d, rewardedSeconds - remainder);
        }

        private void ConsumeActiveTime(double seconds)
        {
            ConsumeTime(ref freeSecondsRemaining, ref rewardedSecondsRemaining, seconds);
        }

        private void RefreshDailyAllowance()
        {
            long now = DateTime.UtcNow.Ticks;
            if (lastObservedUtcTicks <= 0)
            {
                lastObservedUtcTicks = now;
                lastFreeResetUtcTicks = now;
                freeSecondsRemaining = DailyFreeSeconds;
                SaveLedger();
                return;
            }

            // Reject backward time and implausibly large forward jumps. Offline-only
            // clock checks are best-effort; a trusted server is required for strong anti-tamper.
            if (now < lastObservedUtcTicks) now = lastObservedUtcTicks;
            long elapsedTicks = now - lastFreeResetUtcTicks;
            double elapsedSeconds = elapsedTicks / (double)TimeSpan.TicksPerSecond;
            if (elapsedSeconds >= MinimumResetIntervalSeconds)
            {
                // Award at most one daily allowance after a long absence; unused
                // free time expires, while unused rewarded time is retained.
                freeSecondsRemaining = DailyFreeSeconds;
                rewardedAdsToday = 0;
                lastFreeResetUtcTicks = now;
                lastObservedUtcTicks = now;
                SaveLedger();
                return;
            }
            lastObservedUtcTicks = now;
        }

        private void LoadLedger()
        {
            freeSecondsRemaining = PlayerPrefs.GetFloat(Prefix + "FreeSeconds", (float)DailyFreeSeconds);
            rewardedSecondsRemaining = PlayerPrefs.GetFloat(Prefix + "RewardSeconds", 0f);
            rewardedAdsToday = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "AdsToday", 0), 0, 3);
            lastObservedUtcTicks = long.TryParse(PlayerPrefs.GetString(Prefix + "LastUtc", "0"), out long observed)
                ? observed : 0;
            lastFreeResetUtcTicks = long.TryParse(PlayerPrefs.GetString(Prefix + "LastResetUtc", "0"), out long reset)
                ? reset : 0;
            freeSecondsRemaining = Math.Max(0d, Math.Min(DailyFreeSeconds, freeSecondsRemaining));
            rewardedSecondsRemaining = Math.Max(0d, Math.Min(86400d, rewardedSecondsRemaining));
        }

        private void SaveLedger()
        {
            PlayerPrefs.SetFloat(Prefix + "FreeSeconds", (float)freeSecondsRemaining);
            PlayerPrefs.SetFloat(Prefix + "RewardSeconds", (float)rewardedSecondsRemaining);
            PlayerPrefs.SetInt(Prefix + "AdsToday", rewardedAdsToday);
            PlayerPrefs.SetString(Prefix + "LastUtc", lastObservedUtcTicks.ToString());
            PlayerPrefs.SetString(Prefix + "LastResetUtc", lastFreeResetUtcTicks.ToString());
            PlayerPrefs.Save();
            saveAccumulator = 0d;
        }

        private void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            if (paused) SaveLedger();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SaveLedger();
        }

        private void OnApplicationQuit()
        {
            SaveLedger();
        }
    }
}