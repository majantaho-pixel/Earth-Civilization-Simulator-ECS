using System;
using UnityEngine;
using ECS.Core;

namespace ECS.Humans
{
    /// <summary>Connects the family model to the same clock used by the population system.</summary>
    public sealed class HumanFamilySystem : MonoBehaviour
    {
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private SimulationDriver simulation;
        private HumanFamilySimulation familySimulation;
        private double previousTickGameSeconds;

        private void Start()
        {
            if (population == null)
                population = FindFirstObjectByType<HumanSimulationSystem>();
            if (simulation == null)
                simulation = FindFirstObjectByType<SimulationDriver>();

            if (population == null || simulation == null || simulation.Clock == null)
            {
                Debug.LogError("HumanFamilySystem requires HumanSimulationSystem and an active SimulationDriver.", this);
                enabled = false;
                return;
            }

            familySimulation = new HumanFamilySimulation();
            previousTickGameSeconds = simulation.Clock.ElapsedGameSeconds;
            simulation.Clock.Tick += OnSimulationTick;
        }

        public void ResetTimeBaseline(double elapsedGameSeconds)
        {
            previousTickGameSeconds = elapsedGameSeconds;
        }

        private void OnSimulationTick(long tick, double elapsedGameSeconds)
        {
            double delta = Math.Max(0d, elapsedGameSeconds - previousTickGameSeconds);
            previousTickGameSeconds = elapsedGameSeconds;
            familySimulation.Advance(population.MutableHumans, (float)(delta / 86400d), tick);
        }

        private void OnDestroy()
        {
            if (simulation != null && simulation.Clock != null)
                simulation.Clock.Tick -= OnSimulationTick;
        }
    }
}