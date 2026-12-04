using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ECS.Core;

namespace ECS.Humans
{
    [Serializable]
    public sealed class HumanWorldSaveData
    {
        public int formatVersion = 7;
        public double elapsedGameSeconds;
        public float speedMultiplier = 1f;
        public List<HumanAgent> humans = new List<HumanAgent>();
        public HumanResourcePool resources = new HumanResourcePool();
        public WorldResourceField worldResources;
        public SettlementModel settlement;
        public TechnologyProgression technology;
        public MarketEconomy market;
        public ExtendedWorldState extendedWorld = new ExtendedWorldState();
    }

    /// <summary>
    /// Local JSON persistence for the current human simulation slice.
    /// Saves automatically every configured real-time interval and on app pause/quit.
    /// </summary>
    public sealed class HumanSaveSystem : MonoBehaviour
    {
        [SerializeField] private SimulationDriver simulation;
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private HumanFamilySystem familySystem;
        [SerializeField, Min(10f)] private float autoSaveIntervalRealSeconds = 120f;

        private float autoSaveElapsed;
        private bool initialized;
        [SerializeField] private ExtendedWorldState extendedWorld = new ExtendedWorldState();

        public ExtendedWorldState ExtendedState => extendedWorld;

        public void SetExtendedState(ExtendedWorldState state)
        {
            extendedWorld = state ?? new ExtendedWorldState();
            if (extendedWorld.schemaVersion != 1) extendedWorld.schemaVersion = 1;
            if (extendedWorld.nations == null) extendedWorld.nations = new List<NationState>();
            if (extendedWorld.diplomacy == null) extendedWorld.diplomacy = new List<DiplomaticRecord>();
            if (extendedWorld.wildlife == null) extendedWorld.wildlife = new List<WildlifeSpecies>();
            if (extendedWorld.worldEdits == null) extendedWorld.worldEdits = new GodModeWorldEdits();
            extendedWorld.pollution = Mathf.Clamp(IsFinite(extendedWorld.pollution) ? extendedWorld.pollution : 0f, 0f, 100f);
            extendedWorld.temperatureAnomaly = Mathf.Clamp(IsFinite(extendedWorld.temperatureAnomaly) ? extendedWorld.temperatureAnomaly : 0f, -20f, 20f);
            extendedWorld.worldEdits.seaLevelOffset = Mathf.Clamp(IsFinite(extendedWorld.worldEdits.seaLevelOffset) ? extendedWorld.worldEdits.seaLevelOffset : 0f, -1f, 1f);
            extendedWorld.worldEdits.globalTemperatureOffset = Mathf.Clamp(IsFinite(extendedWorld.worldEdits.globalTemperatureOffset) ? extendedWorld.worldEdits.globalTemperatureOffset : 0f, -10f, 10f);
            extendedWorld.worldEdits.vegetationBoost = Mathf.Clamp(IsFinite(extendedWorld.worldEdits.vegetationBoost) ? extendedWorld.worldEdits.vegetationBoost : 1f, 0f, 5f);
            extendedWorld.worldEdits.resourceMultiplier = Mathf.Clamp(IsFinite(extendedWorld.worldEdits.resourceMultiplier) ? extendedWorld.worldEdits.resourceMultiplier : 1f, 0f, 10f);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public string SavePath => Path.Combine(Application.persistentDataPath, "earth_civilization_save.json");
        public string BackupPath => SavePath + ".bak";

        private void Start()
        {
            if (simulation == null) simulation = FindFirstObjectByType<SimulationDriver>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (familySystem == null) familySystem = FindFirstObjectByType<HumanFamilySystem>();
        }

        private void Update()
        {
            if (!initialized)
            {
                if (simulation == null || simulation.Clock == null || population == null)
                    return;

                if (File.Exists(SavePath) || File.Exists(BackupPath))
                    LoadNow();

                initialized = true;
                return;
            }

            autoSaveElapsed += Time.unscaledDeltaTime;
            if (autoSaveElapsed >= Mathf.Max(10f, autoSaveIntervalRealSeconds))
                SaveNow();
        }

        public bool SaveNow()
        {
            if (simulation == null || simulation.Clock == null || population == null)
                return false;

            try
            {
                SetExtendedState(extendedWorld);
                var data = new HumanWorldSaveData
                {
                    elapsedGameSeconds = simulation.Clock.ElapsedGameSeconds,
                    speedMultiplier = simulation.Clock.SpeedMultiplier,
                    formatVersion = 7,
                    humans = new List<HumanAgent>(population.Humans),
                    resources = population.Resources,
                    worldResources = population.WorldResources,
                    settlement = population.Settlement,
                    technology = population.Technology,
                    market = population.Market,
                    extendedWorld = extendedWorld ?? new ExtendedWorldState()
                };

                string json = JsonUtility.ToJson(data, true);
                string temporaryPath = SavePath + ".tmp";
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temporaryPath, json);

                bool hadPreviousSave = File.Exists(SavePath);
                if (hadPreviousSave) File.Copy(SavePath, BackupPath, true);
                try
                {
                    if (hadPreviousSave) File.Delete(SavePath);
                    File.Move(temporaryPath, SavePath);
                }
                catch
                {
                    if (hadPreviousSave && File.Exists(BackupPath))
                    {
                        if (File.Exists(SavePath)) File.Delete(SavePath);
                        File.Copy(BackupPath, SavePath, true);
                    }
                    throw;
                }

                autoSaveElapsed = 0f;
                Debug.Log("[ECS] Local world save completed: " + SavePath, this);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ECS] Local save failed: " + exception.Message, this);
                return false;
            }
        }

        public bool LoadNow()
        {
            if (simulation == null || simulation.Clock == null || population == null ||
                (!File.Exists(SavePath) && !File.Exists(BackupPath)))
                return false;

            try
            {
                HumanWorldSaveData data = null;
                Exception primaryLoadError = null;
                if (File.Exists(SavePath))
                {
                    try { data = ReadAndValidateSave(SavePath); }
                    catch (Exception exception) { primaryLoadError = exception; }
                }
                if (data == null && File.Exists(BackupPath))
                {
                    data = ReadAndValidateSave(BackupPath);
                    Debug.LogWarning("[ECS] Primary save was invalid; recovered from backup.", this);
                }
                if (data == null)
                    throw new InvalidDataException("No valid save file was found.", primaryLoadError);

                if (data.formatVersion < 5) MigrateLegacySurfaceCoordinates(data);
                simulation.Clock.RestoreState(data.elapsedGameSeconds, data.speedMultiplier);
                population.RestorePopulation(data.humans, data.resources, data.worldResources, data.settlement, data.technology, data.market);
                FirstPersonPlayerController playerController = FindFirstObjectByType<FirstPersonPlayerController>();
                if (playerController != null) playerController.RefreshPlayerAgent();
                SetExtendedState(data.extendedWorld);
                if (familySystem != null)
                    familySystem.ResetTimeBaseline(simulation.Clock.ElapsedGameSeconds);

                autoSaveElapsed = 0f;
                Debug.Log("[ECS] Local world save loaded.", this);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ECS] Local load failed; the current session was kept. " + exception.Message, this);
                return false;
            }
        }

        private static HumanWorldSaveData ReadAndValidateSave(string path)
        {
            string json = File.ReadAllText(path);
            HumanWorldSaveData data = JsonUtility.FromJson<HumanWorldSaveData>(json);
            if (data == null || (data.formatVersion != 1 && data.formatVersion != 2 &&
                data.formatVersion != 3 && data.formatVersion != 4 && data.formatVersion != 5 && data.formatVersion != 6 && data.formatVersion != 7))
                throw new InvalidDataException("Unsupported or empty save format.");
            return data;
        }

        private void MigrateLegacySurfaceCoordinates(HumanWorldSaveData data)
        {
            Vector3 offset = population.SurfaceOrigin;
            bool alreadySurfaceAligned = false;
            if (data.humans != null)
            {
                for (int i = 0; i < data.humans.Count; i++)
                {
                    HumanAgent human = data.humans[i];
                    if (human != null && human.worldPosition.sqrMagnitude > offset.sqrMagnitude * 0.25f)
                    {
                        alreadySurfaceAligned = true;
                        break;
                    }
                }
            }
            if (!alreadySurfaceAligned && data.worldResources != null)
            {
                IReadOnlyList<WorldResourceNode> nodes = data.worldResources.Nodes;
                for (int i = 0; i < nodes.Count; i++)
                    if (nodes[i] != null && nodes[i].position.sqrMagnitude > offset.sqrMagnitude * 0.25f)
                    {
                        alreadySurfaceAligned = true;
                        break;
                    }
            }
            if (!alreadySurfaceAligned)
            {
                if (data.humans != null)
                    for (int i = 0; i < data.humans.Count; i++)
                    {
                        HumanAgent human = data.humans[i];
                        if (human == null) continue;
                        human.worldPosition += offset;
                        if (human.hasManualDestination) human.manualDestination += offset;
                    }
                if (data.worldResources != null)
                {
                    IReadOnlyList<WorldResourceNode> nodes = data.worldResources.Nodes;
                    for (int i = 0; i < nodes.Count; i++)
                        if (nodes[i] != null) nodes[i].position += offset;
                }
                if (data.settlement != null) data.settlement.center += offset;
            }
            data.formatVersion = 7;
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused && initialized) SaveNow();
        }

        private void OnApplicationQuit()
        {
            if (initialized) SaveNow();
        }
    }
}