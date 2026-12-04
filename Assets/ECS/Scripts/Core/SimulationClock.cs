using System;

namespace ECS.Core
{
    /// <summary>
    /// Frame-rate-independent clock. At 1x, one real day advances one 365-day game year.
    /// This service has no UnityEngine dependency and can be unit-tested independently.
    /// </summary>
    public sealed class SimulationClock
    {
        public const double GameSecondsPerRealSecondAtOneX = 365d;
        public const double GameSecondsPerDay = 86400d;

        private readonly double tickInterval;
        private double tickAccumulator;
        private double elapsedGameSeconds;

        public event Action<long, double> Tick;
        public double ElapsedGameSeconds => elapsedGameSeconds;
        public long TotalTicks { get; private set; }
        public float SpeedMultiplier { get; private set; }

        public SimulationClock(double tickIntervalInGameSeconds, float startingSpeedMultiplier = 1f)
        {
            if (double.IsNaN(tickIntervalInGameSeconds) || double.IsInfinity(tickIntervalInGameSeconds) || tickIntervalInGameSeconds <= 0d)
                throw new ArgumentOutOfRangeException(nameof(tickIntervalInGameSeconds), "Tick interval must be finite and greater than zero.");

            tickInterval = tickIntervalInGameSeconds;
            SetSpeedMultiplier(startingSpeedMultiplier);
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier < 0f)
                throw new ArgumentOutOfRangeException(nameof(multiplier), "Speed must be finite and non-negative.");

            SpeedMultiplier = multiplier;
        }

        public void RestoreState(double restoredElapsedGameSeconds, float restoredSpeedMultiplier)
        {
            if (double.IsNaN(restoredElapsedGameSeconds) || double.IsInfinity(restoredElapsedGameSeconds) || restoredElapsedGameSeconds < 0d)
                throw new ArgumentOutOfRangeException(nameof(restoredElapsedGameSeconds));

            SetSpeedMultiplier(restoredSpeedMultiplier);
            elapsedGameSeconds = restoredElapsedGameSeconds;
            tickAccumulator = restoredElapsedGameSeconds % tickInterval;
            TotalTicks = (long)Math.Floor(restoredElapsedGameSeconds / tickInterval);
        }

        public void Advance(double realDeltaSeconds)
        {
            if (double.IsNaN(realDeltaSeconds) || double.IsInfinity(realDeltaSeconds) || realDeltaSeconds < 0d)
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds), "Elapsed real time must be finite and non-negative.");

            if (realDeltaSeconds == 0d || SpeedMultiplier == 0f)
                return;

            double gameDelta = realDeltaSeconds * GameSecondsPerRealSecondAtOneX * SpeedMultiplier;
            elapsedGameSeconds += gameDelta;
            tickAccumulator += gameDelta;

            while (tickAccumulator >= tickInterval)
            {
                tickAccumulator -= tickInterval;
                TotalTicks++;
                // Publish the exact simulation boundary, not the end of the rendered frame.
                double tickGameSeconds = TotalTicks * tickInterval;
                Tick?.Invoke(TotalTicks, tickGameSeconds);
            }
        }

        public SimulationDate GetDate(int startingYear = 1)
        {
            if (startingYear < 1)
                throw new ArgumentOutOfRangeException(nameof(startingYear));

            long wholeDays = (long)Math.Floor(elapsedGameSeconds / GameSecondsPerDay);
            int year = startingYear + (int)(wholeDays / 365L);
            int dayOfYear = (int)(wholeDays % 365L);
            int month = Math.Min(12, (dayOfYear / 30) + 1);
            int dayOfMonth = month == 12 ? dayOfYear - 330 + 1 : (dayOfYear % 30) + 1;
            double secondsToday = elapsedGameSeconds % GameSecondsPerDay;
            int hour = (int)(secondsToday / 3600d);
            int minute = (int)((secondsToday % 3600d) / 60d);

            return new SimulationDate(year, month, dayOfMonth, hour, minute);
        }
    }

    public readonly struct SimulationDate
    {
        public int Year { get; }
        public int Month { get; }
        public int Day { get; }
        public int Hour { get; }
        public int Minute { get; }

        public SimulationDate(int year, int month, int day, int hour, int minute)
        {
            Year = year;
            Month = month;
            Day = day;
            Hour = hour;
            Minute = minute;
        }

        public override string ToString() => $"Year {Year}, Month {Month}, Day {Day} — {Hour:00}:{Minute:00}";
    }
}
