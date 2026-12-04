using UnityEngine;

namespace ECS.Core
{
    [CreateAssetMenu(fileName = "ECS_SimulationSettings", menuName = "ECS/Simulation Settings", order = 0)]
    public sealed class SimulationSettings : ScriptableObject
    {
        [Header("Simulation Clock")]
        [SerializeField, Min(0f)] private float startingSpeedMultiplier = 1f;
        [SerializeField, Min(1f)] private float tickIntervalInGameSeconds = 3600f;
        [SerializeField, Min(1)] private int logCalendarEveryNTicks = 24;
        [Header("Calendar")]
        [SerializeField, Min(1)] private int startingYear = 1;

        public float StartingSpeedMultiplier => startingSpeedMultiplier;
        public double TickIntervalInGameSeconds => tickIntervalInGameSeconds;
        public int LogCalendarEveryNTicks => logCalendarEveryNTicks;
        public int StartingYear => startingYear;

        private void OnValidate()
        {
            startingSpeedMultiplier = Mathf.Max(0f, startingSpeedMultiplier);
            tickIntervalInGameSeconds = Mathf.Max(1f, tickIntervalInGameSeconds);
            logCalendarEveryNTicks = Mathf.Max(1, logCalendarEveryNTicks);
            startingYear = Mathf.Max(1, startingYear);
        }
    }
}
