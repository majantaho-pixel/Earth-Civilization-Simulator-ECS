using System.Collections.Generic;
using UnityEngine;
using ECS.Core;

namespace ECS.Humans
{
    /// <summary>
    /// Tick-driven first human simulation slice. Models needs and decisions; it does not yet
    /// animate, pathfind, gather world resources, reproduce or construct physical objects.
    /// </summary>
    public sealed class HumanSimulationSystem : MonoBehaviour
    {
        [SerializeField] private SimulationDriver simulation;
        [SerializeField] private bool createTwoFounders = true;
        [SerializeField] private string maleFounderName = "Manu";
        [SerializeField] private string femaleFounderName = "Ira";
        [SerializeField, Min(0f)] private float hungerPerGameHour = 0.12f;
        [SerializeField, Min(0f)] private float thirstPerGameHour = 0.18f;
        [SerializeField, Min(0f)] private float fatiguePerGameHour = 0.08f;

        private readonly List<HumanAgent> humans = new List<HumanAgent>();
        private readonly UtilityAiPlanner planner = new UtilityAiPlanner();
        private double previousTickGameSeconds;

        public IReadOnlyList<HumanAgent> Humans => humans;

        private void Start()
        {
            if (simulation == null)
                simulation = FindFirstObjectByType<SimulationDriver>();

            if (simulation == null || simulation.Clock == null)
            {
                Debug.LogError("HumanSimulationSystem requires an active SimulationDriver.", this);
                enabled = false;
                return;
            }

            if (createTwoFounders && humans.Count == 0)
            {
                humans.Add(HumanAgent.CreateFounder(maleFounderName, BiologicalSex.Male, Vector3.zero, 1001));
                humans.Add(HumanAgent.CreateFounder(femaleFounderName, BiologicalSex.Female, Vector3.zero, 2002));
            }

            simulation.Clock.Tick += OnSimulationTick;
        }

        private void OnSimulationTick(long tick, double elapsedGameSeconds)
        {
            double elapsedDelta = System.Math.Max(0d, elapsedGameSeconds - previousTickGameSeconds);
            previousTickGameSeconds = elapsedGameSeconds;
            float gameHours = (float)(elapsedDelta / 3600d);
            float gameYears = gameHours / (24f * 365f);

            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent human = humans[i];
                if (human.health <= 0f) continue;

                human.ageYears += gameYears;
                human.needs.hunger = Mathf.Clamp(human.needs.hunger + hungerPerGameHour, 0f, 100f);
                human.needs.thirst = Mathf.Clamp(human.needs.thirst + thirstPerGameHour, 0f, 100f);
                human.needs.fatigue = Mathf.Clamp(human.needs.fatigue + fatiguePerGameHour, 0f, 100f);
                human.currentActivity = planner.ChooseActivity(human);
            }
        }

        private void OnDestroy()
        {
            if (simulation != null && simulation.Clock != null)
                simulation.Clock.Tick -= OnSimulationTick;
        }
    }
}