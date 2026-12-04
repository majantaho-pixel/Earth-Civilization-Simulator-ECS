using UnityEngine;
using ECS.Core;
using ECS.CameraSystem;

namespace ECS.Humans
{
    public enum WorldControlMode { Observer, GodMode, HumanMode }

    /// <summary>Mode-gated player commands for observation, world editing and direct human orders.</summary>
    public sealed class WorldControlSystem : MonoBehaviour
    {
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private SimulationDriver simulation;
        [SerializeField] private PlanetaryCameraController planetaryCamera;
        [SerializeField] private CharacterExplorationAccessSystem explorationAccess;

        public WorldControlMode Mode { get; private set; } = WorldControlMode.Observer;
        public string SelectedHumanId { get; private set; }
        private float speedBeforePause = 1f;

        private void Start()
        {
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (simulation == null) simulation = FindFirstObjectByType<SimulationDriver>();
            if (planetaryCamera == null) planetaryCamera = FindFirstObjectByType<PlanetaryCameraController>();
            if (explorationAccess == null) explorationAccess = FindFirstObjectByType<CharacterExplorationAccessSystem>();
            if (population != null && population.Humans.Count > 0)
                SelectedHumanId = population.Humans[0].id;
        }

        private void Update()
        {
            if (population != null && string.IsNullOrEmpty(SelectedHumanId) && population.Humans.Count > 0)
                SelectedHumanId = population.Humans[0].id;
        }

        public void SetMode(WorldControlMode mode) { Mode = mode; }

        public void SetSpeed(float multiplier)
        {
            if (simulation == null || float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier < 0f) return;
            simulation.SetSimulationSpeed(multiplier);
            if (explorationAccess != null) explorationAccess.SetGameplayPaused(multiplier <= 0f);
            if (multiplier > 0f) speedBeforePause = multiplier;
        }

        public void TogglePause()
        {
            if (simulation == null || simulation.Clock == null) return;
            if (simulation.Clock.SpeedMultiplier > 0f)
            {
                speedBeforePause = simulation.Clock.SpeedMultiplier;
                SetSpeed(0f);
            }
            else SetSpeed(Mathf.Max(0.1f, speedBeforePause));
        }

        public bool SelectHuman(string id)
        {
            HumanAgent human = FindHuman(id);
            if (human == null) return false;
            SelectedHumanId = id;
            return true;
        }

        public bool SelectNextHuman()
        {
            if (population == null || population.Humans.Count == 0) return false;
            int index = -1;
            for (int i = 0; i < population.Humans.Count; i++)
                if (population.Humans[i].id == SelectedHumanId) { index = i; break; }
            index = (index + 1) % population.Humans.Count;
            SelectedHumanId = population.Humans[index].id;
            return true;
        }

        public bool RenameSelected(string newName)
        {
            if (Mode != WorldControlMode.GodMode || string.IsNullOrWhiteSpace(newName)) return false;
            HumanAgent human = FindHuman(SelectedHumanId);
            if (human == null) return false;
            human.displayName = newName.Trim();
            return true;
        }

        public bool SpawnHuman(string displayName, BiologicalSex sex)
        {
            if (Mode != WorldControlMode.GodMode || population == null) return false;
            Vector3 spawn = population.Settlement != null
                ? population.Settlement.center : Vector3.up * 1000f;
            HumanAgent human = HumanAgent.CreateFounder(displayName, sex,
                spawn, 7919 * (population.Humans.Count + 1));
            population.AddHuman(human);
            SelectedHumanId = human.id;
            return true;
        }

        public bool GrantResources(float food, float water, float wood)
        {
            if (Mode != WorldControlMode.GodMode || population == null) return false;
            if (!IsFiniteNonNegative(food) || !IsFiniteNonNegative(water) || !IsFiniteNonNegative(wood))
                return false;
            HumanResourcePool stock = population.Resources;
            stock.food = Mathf.Min(stock.foodCapacity, stock.food + food);
            stock.water = Mathf.Min(stock.waterCapacity, stock.water + water);
            stock.wood += wood;
            return true;
        }

        public bool SetSelectedNeeds(float hunger, float thirst, float fatigue)
        {
            if (Mode != WorldControlMode.GodMode) return false;
            HumanAgent human = FindHuman(SelectedHumanId);
            if (human == null || !IsFiniteNonNegative(hunger) ||
                !IsFiniteNonNegative(thirst) || !IsFiniteNonNegative(fatigue)) return false;
            human.needs.hunger = Mathf.Clamp(hunger, 0f, 100f);
            human.needs.thirst = Mathf.Clamp(thirst, 0f, 100f);
            human.needs.fatigue = Mathf.Clamp(fatigue, 0f, 100f);
            return true;
        }

        public bool MoveSelectedHuman(Vector3 destination)
        {
            if (Mode != WorldControlMode.HumanMode) return false;
            HumanAgent human = FindHuman(SelectedHumanId);
            if (human == null || float.IsNaN(destination.x) || float.IsInfinity(destination.x) ||
                float.IsNaN(destination.y) || float.IsInfinity(destination.y) ||
                float.IsNaN(destination.z) || float.IsInfinity(destination.z)) return false;
            human.manualDestination = destination;
            human.hasManualDestination = true;
            return true;
        }

        public bool FocusSelected()
        {
            HumanAgent human = FindHuman(SelectedHumanId);
            if (human == null || planetaryCamera == null) return false;
            planetaryCamera.FocusPoint(human.worldPosition, 8f);
            return true;
        }

        public HumanAgent GetSelectedHuman() { return FindHuman(SelectedHumanId); }

        private HumanAgent FindHuman(string id)
        {
            if (population == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < population.Humans.Count; i++)
                if (population.Humans[i] != null && population.Humans[i].id == id)
                    return population.Humans[i];
            return null;
        }

        private static bool IsFiniteNonNegative(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }
}
