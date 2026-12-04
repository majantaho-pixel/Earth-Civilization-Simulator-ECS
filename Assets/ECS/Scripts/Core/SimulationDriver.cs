using UnityEngine;

namespace ECS.Core
{
    [DisallowMultipleComponent]
    public sealed class SimulationDriver : MonoBehaviour
    {
        [SerializeField] private SimulationSettings settings;
        private SimulationClock clock;

        public SimulationClock Clock => clock;

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("SimulationSettings is not assigned. Create an ECS Simulation Settings asset and assign it in the Inspector.", this);
                enabled = false;
                return;
            }

            clock = new SimulationClock(settings.TickIntervalInGameSeconds, settings.StartingSpeedMultiplier);
            clock.Tick += HandleSimulationTick;
        }

        private void Update()
        {
            if (clock != null)
                clock.Advance(Time.unscaledDeltaTime);
        }

        public void SetSimulationSpeed(float multiplier)
        {
            if (clock != null)
                clock.SetSpeedMultiplier(multiplier);
        }

        private void HandleSimulationTick(long tickNumber, double elapsedGameSeconds)
        {
            if (tickNumber % settings.LogCalendarEveryNTicks != 0)
                return;

            Debug.Log($"[ECS] {clock.GetDate(settings.StartingYear)} | Speed: {clock.SpeedMultiplier:0.##}x", this);
        }

        private void OnDestroy()
        {
            if (clock != null)
                clock.Tick -= HandleSimulationTick;
        }
    }
}
