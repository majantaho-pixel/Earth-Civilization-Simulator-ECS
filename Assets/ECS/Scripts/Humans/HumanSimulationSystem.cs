using System.Collections.Generic;
using UnityEngine;
using ECS.Core;
using ECS.Planet;

namespace ECS.Humans
{
    /// <summary>
    /// Tick-driven population loop with utility decisions, camp needs and local spatial resource actions.
    /// </summary>
    public sealed class HumanSimulationSystem : MonoBehaviour
    {
        [SerializeField] private SimulationDriver simulation;
        [SerializeField] private SocialCognitionSystem socialCognition;
        [SerializeField] private AdvancedWorldSimulationSystem advancedWorld;
        [SerializeField] private WorldControlSystem worldControls;
        [SerializeField] private bool createTwoFounders = true;
        [SerializeField] private string maleFounderName = "Manu";
        [SerializeField] private string femaleFounderName = "Ira";
        [SerializeField, Min(0f)] private float hungerPerGameHour = 0.12f;
        [SerializeField, Min(0f)] private float thirstPerGameHour = 0.18f;
        [SerializeField, Min(0f)] private float fatiguePerGameHour = 0.08f;
        [SerializeField] private HumanResourcePool resources = new HumanResourcePool();
        [SerializeField] private WorldResourceField worldResources;
        [SerializeField] private SettlementModel settlement = new SettlementModel();
        [SerializeField] private TechnologyProgression technology = new TechnologyProgression();
        [SerializeField] private MarketEconomy market = new MarketEconomy();

        private readonly List<HumanAgent> humans = new List<HumanAgent>();
        private readonly UtilityAiPlanner planner = new UtilityAiPlanner();
        private readonly HumanActionExecutor actionExecutor = new HumanActionExecutor();
        private readonly HumanWorldActionExecutor worldActionExecutor = new HumanWorldActionExecutor();
        private double previousTickGameSeconds;
        private PlanetMeshGenerator planetGenerator;

        public IReadOnlyList<HumanAgent> Humans => humans;
        public IList<HumanAgent> MutableHumans => humans;
        public HumanResourcePool Resources => resources;
        public WorldResourceField WorldResources => worldResources;
        public SettlementModel Settlement => settlement;
        public TechnologyProgression Technology => technology;
        public MarketEconomy Market => market;
        public Vector3 SurfaceOrigin => GetSurfaceOrigin();
        public double SimulationDay => simulation != null && simulation.Clock != null ? simulation.Clock.ElapsedGameSeconds / 86400d : 0d;

        public void RestorePopulation(List<HumanAgent> restoredHumans, HumanResourcePool restoredResources, WorldResourceField restoredWorldResources = null, SettlementModel restoredSettlement = null, TechnologyProgression restoredTechnology = null, MarketEconomy restoredMarket = null)
        {
            humans.Clear();
            if (restoredHumans != null)
            {
                for (int i = 0; i < restoredHumans.Count; i++)
                {
                    HumanAgent restored = restoredHumans[i];
                    if (restored == null) continue;
                    if (string.IsNullOrEmpty(restored.id)) restored.id = System.Guid.NewGuid().ToString("N");
                    if (string.IsNullOrWhiteSpace(restored.displayName)) restored.displayName = "Settler " + (humans.Count + 1);
                    if (restored.needs == null) restored.needs = new HumanNeeds();
                    if (restored.knownFacts == null) restored.knownFacts = new List<string>();
                    if (restored.personality == null) restored.personality = new HumanPersonality();
                    SocialCognitionSystem.EnsureState(restored);
                    humans.Add(restored);
                }
            }
            if (restoredResources != null) resources = restoredResources;
            if (restoredWorldResources != null) worldResources = restoredWorldResources;
            if (worldResources == null) worldResources = WorldResourceField.CreateStarterField(GetSurfaceOrigin());
            if (restoredSettlement != null) settlement = restoredSettlement;
            if (settlement == null) settlement = new SettlementModel();
            if (settlement.center == Vector3.zero) settlement.center = GetSurfaceOrigin();
            if (restoredTechnology != null) technology = restoredTechnology;
            if (technology == null) technology = new TechnologyProgression();
            if (restoredMarket != null) market = restoredMarket;
            if (market == null) market = new MarketEconomy();
            market.EnsureInitialized();
            previousTickGameSeconds = simulation != null && simulation.Clock != null
                ? simulation.Clock.ElapsedGameSeconds : 0d;
        }

        public bool BuyFromMarket(MarketGood good, float quantity, out string reason)
        {
            return market.TryBuy(good, quantity, resources, simulation != null && simulation.Clock != null ? simulation.Clock.ElapsedGameSeconds : 0d, out reason);
        }

        public bool SellToMarket(MarketGood good, float quantity, out string reason)
        {
            return market.TrySell(good, quantity, resources, simulation != null && simulation.Clock != null ? simulation.Clock.ElapsedGameSeconds : 0d, out reason);
        }

        public void AddHuman(HumanAgent human)
        {
            if (human == null) throw new System.ArgumentNullException(nameof(human));
            if (humans.Exists(existing => existing.id == human.id))
                throw new System.InvalidOperationException("A human with this ID is already registered.");
            humans.Add(human);
        }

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

            planetGenerator = FindFirstObjectByType<PlanetMeshGenerator>();
            if (advancedWorld == null) advancedWorld = FindFirstObjectByType<AdvancedWorldSimulationSystem>();
            if (worldControls == null) worldControls = FindFirstObjectByType<WorldControlSystem>();
            Vector3 surfaceOrigin = GetSurfaceOrigin();
            if (createTwoFounders && humans.Count == 0)
            {
                humans.Add(HumanAgent.CreateFounder(maleFounderName, BiologicalSex.Male, surfaceOrigin, 1001));
                humans.Add(HumanAgent.CreateFounder(femaleFounderName, BiologicalSex.Female, surfaceOrigin, 2002));
                for (int i = 0; i < humans.Count; i++) SocialCognitionSystem.EnsureState(humans[i]);
            }

            if (worldResources == null) worldResources = WorldResourceField.CreateStarterField(surfaceOrigin);
            if (settlement == null) settlement = new SettlementModel();
            if (settlement.center == Vector3.zero) settlement.center = surfaceOrigin;
            if (technology == null) technology = new TechnologyProgression();
            if (market == null) market = new MarketEconomy();
            market.EnsureInitialized();
            previousTickGameSeconds = simulation.Clock.ElapsedGameSeconds;
            simulation.Clock.Tick += OnSimulationTick;
        }

        private void OnSimulationTick(long tick, double elapsedGameSeconds)
        {
            double elapsedDelta = System.Math.Max(0d, elapsedGameSeconds - previousTickGameSeconds);
            previousTickGameSeconds = elapsedGameSeconds;
            float gameHours = (float)(elapsedDelta / 3600d);
            float gameYears = gameHours / (24f * 365f);
            float resourceMultiplier = advancedWorld != null ? advancedWorld.ResourceMultiplier : 1f;
            float resourceHours = gameHours * Mathf.Clamp(resourceMultiplier, 0f, 10f);
            actionExecutor.RegenerateResources(resources, resourceHours);
            worldResources.Regenerate(resourceHours);

            bool godModeActive = worldControls != null && worldControls.Mode == WorldControlMode.GodMode;
            if (!godModeActive && settlement.activeProject == null && humans.Count >= 2)
                settlement.TryStartRecommendedProject(humans.Count, resources, out _);

            float nextBuildingWood = settlement.activeProject == null ? settlement.GetRecommendedWoodRequirement(humans.Count) : -1f;
            bool needsSettlementWood = nextBuildingWood > resources.wood && nextBuildingWood >= 0f;
            float nextResearchWood = technology.GetNextResearchWoodRequirement(humans.Count);
            bool needsResearchWood = string.IsNullOrEmpty(technology.ActiveResearchId) && nextResearchWood > resources.wood && nextResearchWood >= 0f;
            if (humans.Count > 0 && string.IsNullOrEmpty(technology.ActiveResearchId))
                technology.TryBeginNextAvailable(humans.Count, resources, out _);
            int constructionWorkers = 0;
            bool researchAssigned = false;
            float researchPoints = 0f;
            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent human = humans[i];
                if (human == null || human.health <= 0f) continue;

                human.ageYears += gameYears;
                human.needs.hunger = Mathf.Clamp(human.needs.hunger + hungerPerGameHour * gameHours, 0f, 100f);
                human.needs.thirst = Mathf.Clamp(human.needs.thirst + thirstPerGameHour * gameHours, 0f, 100f);
                human.needs.fatigue = Mathf.Clamp(human.needs.fatigue + fatiguePerGameHour * gameHours, 0f, 100f);
                if (human.isPlayerControlled)
                {
                    if (human.currentActivity == HumanActivity.Research && !string.IsNullOrEmpty(technology.ActiveResearchId))
                        researchPoints += gameHours * (0.5f + human.personality.industriousness);
                    if (human.currentActivity == HumanActivity.BuildShelter && settlement.activeProject != null)
                        constructionWorkers++;
                    actionExecutor.Execute(human, resources, gameHours, false);
                    worldActionExecutor.Execute(human, worldResources, resources, gameHours);
                    continue;
                }
                if (human.hasManualDestination && human.needs.hunger < 85f && human.needs.thirst < 85f)
                {
                    MoveHumanAlongSurface(human, 5f * gameHours);
                    human.currentActivity = HumanActivity.Explore;
                    if (Vector3.Distance(human.worldPosition, human.manualDestination) <= 0.5f)
                        human.hasManualDestination = false;
                }
                else
                {
                    human.hasManualDestination = false;
                    human.currentActivity = (needsSettlementWood || needsResearchWood) ? HumanActivity.Gather : planner.ChooseActivity(human);
                }
                if (!human.hasManualDestination && !researchAssigned && !string.IsNullOrEmpty(technology.ActiveResearchId) &&
                    human.needs.hunger < 65f && human.needs.thirst < 65f &&
                    human.needs.fatigue < 70f && human.health > 50f)
                {
                    human.currentActivity = HumanActivity.Research;
                    researchAssigned = true;
                    researchPoints += gameHours * (0.5f + human.personality.industriousness);
                }
                if (settlement.activeProject != null && !human.hasManualDestination && human.currentActivity != HumanActivity.Research && human.needs.hunger < 65f &&
                    human.needs.thirst < 65f && human.needs.fatigue < 70f && human.health > 50f)
                {
                    human.currentActivity = HumanActivity.BuildShelter;
                    constructionWorkers++;
                }
                actionExecutor.Execute(human, resources, gameHours, false);
                worldActionExecutor.Execute(human, worldResources, resources, gameHours);
            }

            settlement.AdvanceConstruction(gameHours, constructionWorkers);
            settlement.Produce(gameHours, resources);
            if (researchPoints > 0f)
            {
                string completedResearchId = technology.ActiveResearchId;
                if (technology.AddResearchPoints(researchPoints) &&
                    !string.IsNullOrEmpty(completedResearchId) && technology.IsCompleted(completedResearchId))
                {
                    string discovery = "Research discovery completed: " + completedResearchId;
                    var collaboratingResearchers = new List<HumanAgent>();
                    for (int i = 0; i < humans.Count; i++)
                    {
                        HumanAgent researcher = humans[i];
                        if (researcher == null || researcher.currentActivity != HumanActivity.Research) continue;
                        collaboratingResearchers.Add(researcher);
                        if (researcher.knownFacts == null) researcher.knownFacts = new List<string>();
                        if (!researcher.knownFacts.Contains(discovery)) researcher.knownFacts.Add(discovery);
                    }
                    if (socialCognition == null) socialCognition = FindFirstObjectByType<SocialCognitionSystem>();
                    if (socialCognition != null) socialCognition.RecordResearchCollaboration(collaboratingResearchers, completedResearchId);
                }
            }
        }

        private Vector3 GetSurfaceOrigin()
        {
            if (planetGenerator == null) planetGenerator = FindFirstObjectByType<PlanetMeshGenerator>();
            // Start the first settlement on the approximate North American land mask,
            // rather than at the north pole where the current geographic dataset is ocean.
            float latitude = 40f * Mathf.Deg2Rad;
            float longitude = -100f * Mathf.Deg2Rad;
            Vector3 startingDirection = new Vector3(
                Mathf.Cos(latitude) * Mathf.Cos(longitude),
                Mathf.Sin(latitude),
                Mathf.Cos(latitude) * Mathf.Sin(longitude)).normalized;
            if (planetGenerator != null)
                return planetGenerator.GetSurfacePoint(startingDirection, 0.5f);
            return startingDirection * 1000.5f;
        }

        private void MoveHumanAlongSurface(HumanAgent human, float distance)
        {
            if (human == null || distance <= 0f) return;
            Vector3 fromDirection = human.worldPosition.sqrMagnitude > 0.001f
                ? human.worldPosition.normalized : Vector3.up;
            Vector3 toDirection = human.manualDestination.sqrMagnitude > 0.001f
                ? human.manualDestination.normalized : fromDirection;
            float angleRadians = Vector3.Angle(fromDirection, toDirection) * Mathf.Deg2Rad;
            float radius = planetGenerator != null ? planetGenerator.PlanetRadius : 1000f;
            float angularStep = distance / Mathf.Max(1f, radius);
            if (angleRadians <= angularStep)
            {
                human.worldPosition = human.manualDestination;
                human.hasManualDestination = false;
                return;
            }
            Vector3 direction = Vector3.Slerp(fromDirection, toDirection,
                Mathf.Clamp01(angularStep / angleRadians)).normalized;
            human.worldPosition = planetGenerator != null
                ? planetGenerator.GetSurfacePoint(direction, 0.5f)
                : direction * radius;
        }

        private void OnDestroy()
        {
            if (simulation != null && simulation.Clock != null)
                simulation.Clock.Tick -= OnSimulationTick;
        }
    }
}