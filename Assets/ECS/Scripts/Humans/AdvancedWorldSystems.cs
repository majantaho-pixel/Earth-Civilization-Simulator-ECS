using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    // Deterministic, offline simulation primitives for the next ECS delivery stages.
    // These systems are intentionally data-oriented and can be scheduled from SimulationDriver.

    [Serializable]
    public sealed class WorldWaypoint
    {
        public string id;
        public Vector3 position;
        public bool traversable = true;
        [Min(0.01f)] public float movementCost = 1f;
    }

    public static class SphericalPathfinder
    {
        // A* over caller-provided surface samples. Edges are only created between nearby samples,
        // so callers control navigation resolution and can omit cliffs/water/blocked terrain.
        public static List<Vector3> FindPath(IList<WorldWaypoint> nodes, int startIndex, int goalIndex,
            float maximumEdgeDistance, float planetRadius)
        {
            if (nodes == null) throw new ArgumentNullException(nameof(nodes));
            if (startIndex < 0 || startIndex >= nodes.Count || goalIndex < 0 || goalIndex >= nodes.Count)
                throw new ArgumentOutOfRangeException("Path endpoint is outside the waypoint list.");
            if (maximumEdgeDistance <= 0f || planetRadius <= 0f)
                throw new ArgumentOutOfRangeException("Navigation distances must be positive.");
            var path = new List<Vector3>();
            if (!nodes[startIndex].traversable || !nodes[goalIndex].traversable) return path;

            int count = nodes.Count;
            var g = new float[count];
            var parent = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++) { g[i] = float.PositiveInfinity; parent[i] = -1; }
            g[startIndex] = 0f;
            for (int iteration = 0; iteration < count; iteration++)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    if (closed[i] || !nodes[i].traversable) continue;
                    float score = g[i] + ArcDistance(nodes[i].position, nodes[goalIndex].position, planetRadius);
                    if (score < best) { best = score; current = i; }
                }
                if (current < 0) break;
                if (current == goalIndex) break;
                closed[current] = true;
                for (int next = 0; next < count; next++)
                {
                    if (closed[next] || next == current || !nodes[next].traversable) continue;
                    float edge = ArcDistance(nodes[current].position, nodes[next].position, planetRadius);
                    if (edge > maximumEdgeDistance) continue;
                    float candidate = g[current] + edge * Mathf.Max(0.01f, nodes[next].movementCost);
                    if (candidate < g[next]) { g[next] = candidate; parent[next] = current; }
                }
            }
            if (startIndex != goalIndex && parent[goalIndex] < 0) return path;
            int cursor = goalIndex;
            while (cursor >= 0)
            {
                path.Add(nodes[cursor].position);
                if (cursor == startIndex) break;
                cursor = parent[cursor];
            }
            if (path.Count == 0 || cursor < 0) { path.Clear(); return path; }
            path.Reverse();
            return path;
        }

        public static float ArcDistance(Vector3 a, Vector3 b, float radius)
        {
            Vector3 na = a.normalized, nb = b.normalized;
            return Mathf.Acos(Mathf.Clamp(Vector3.Dot(na, nb), -1f, 1f)) * radius;
        }
    }

    public enum PlacementFailure { None, InvalidSurface, TooSteep, TooClose, OutsideBuildRadius, Water }
    public static class BuildingPlacementValidator
    {
        public static PlacementFailure Validate(Vector3 candidate, Vector3 surfaceNormal,
            IList<Vector3> existingBuildings, float minimumSpacing, float maximumSlopeDegrees,
            float buildRadius, Vector3 settlementCenter, bool isWater)
        {
            if (isWater) return PlacementFailure.Water;
            if (surfaceNormal.sqrMagnitude < 0.0001f) return PlacementFailure.InvalidSurface;
            if (Vector3.Angle(surfaceNormal.normalized, candidate.normalized) > maximumSlopeDegrees)
                return PlacementFailure.TooSteep;
            if (Vector3.Distance(candidate, settlementCenter) > buildRadius)
                return PlacementFailure.OutsideBuildRadius;
            if (existingBuildings != null)
                for (int i = 0; i < existingBuildings.Count; i++)
                    if (Vector3.Distance(candidate, existingBuildings[i]) < minimumSpacing)
                        return PlacementFailure.TooClose;
            return PlacementFailure.None;
        }
    }

    [Serializable]
    public sealed class ProductionRecipe
    {
        public string id;
        public string outputGood;
        public float outputAmount = 1f;
        public float workHours = 1f;
        public List<GoodAmount> inputs = new List<GoodAmount>();
    }

    [Serializable]
    public sealed class GoodAmount
    {
        public string good;
        public float amount;
    }

    [Serializable]
    public sealed class ProductionInventory
    {
        public List<GoodAmount> goods = new List<GoodAmount>();
        public float treasury;
        public float taxRate;
        public float wagePerWorkerHour;
        public float Get(string good) { GoodAmount x = Find(good); return x == null ? 0f : x.amount; }
        public void Add(string good, float amount)
        {
            if (string.IsNullOrWhiteSpace(good) || !IsFinite(amount) || amount < 0f)
                throw new ArgumentOutOfRangeException(nameof(amount));
            if (goods == null) goods = new List<GoodAmount>();
            GoodAmount x = Find(good);
            float updatedAmount = (x == null ? 0f : x.amount) + amount;
            if (!IsFinite(updatedAmount)) throw new InvalidOperationException("Inventory amount overflowed.");
            if (x == null) { x = new GoodAmount { good = good }; goods.Add(x); }
            x.amount = updatedAmount;
        }

        public bool TryConsume(string good, float amount)
        {
            if (string.IsNullOrWhiteSpace(good) || !IsFinite(amount) || amount < 0f) return false;
            GoodAmount x = Find(good);
            if (x == null || !IsFinite(x.amount) || x.amount + 0.0001f < amount) return false;
            x.amount = Mathf.Max(0f, x.amount - amount);
            return true;
        }

        public bool Run(ProductionRecipe recipe, float workers, float availableHours)
        {
            if (recipe == null || string.IsNullOrWhiteSpace(recipe.outputGood) ||
                !IsFinite(workers) || workers <= 0f ||
                !IsFinite(availableHours) || availableHours <= 0f ||
                !IsFinite(recipe.workHours) || recipe.workHours <= 0f ||
                !IsFinite(recipe.outputAmount) || recipe.outputAmount <= 0f ||
                !IsFinite(wagePerWorkerHour) || !IsFinite(taxRate) || !IsFinite(treasury))
                return false;

            if (recipe.inputs == null) recipe.inputs = new List<GoodAmount>();
            float batches = Mathf.Min(workers * availableHours / recipe.workHours, 100000f);
            if (!IsFinite(batches) || batches <= 0f) return false;

            // Validate all ingredients first; then aggregate duplicate goods before
            // calculating batches, preventing partial consumption and negative-input exploits.
            for (int i = 0; i < recipe.inputs.Count; i++)
            {
                GoodAmount input = recipe.inputs[i];
                if (input == null || string.IsNullOrWhiteSpace(input.good) ||
                    !IsFinite(input.amount) || input.amount <= 0f) return false;
            }

            for (int i = 0; i < recipe.inputs.Count; i++)
            {
                GoodAmount input = recipe.inputs[i];
                bool firstOccurrence = true;
                for (int j = 0; j < i; j++)
                    if (recipe.inputs[j].good == input.good) { firstOccurrence = false; break; }
                if (!firstOccurrence) continue;

                float requiredPerBatch = 0f;
                for (int j = i; j < recipe.inputs.Count; j++)
                    if (recipe.inputs[j].good == input.good) requiredPerBatch += recipe.inputs[j].amount;
                if (!IsFinite(requiredPerBatch) || requiredPerBatch <= 0f) return false;
                batches = Mathf.Min(batches, Get(input.good) / requiredPerBatch);
            }
            if (!IsFinite(batches) || batches <= 0f) return false;

            float output = recipe.outputAmount * batches;
            float wages = workers * availableHours * Mathf.Max(0f, wagePerWorkerHour);
            float updatedTreasury = treasury - wages * (1f - Mathf.Clamp01(taxRate));
            if (!IsFinite(output) || output <= 0f || !IsFinite(wages) || !IsFinite(updatedTreasury)) return false;
            GoodAmount existingOutput = Find(recipe.outputGood);
            if (existingOutput != null && !IsFinite(existingOutput.amount + output)) return false;

            // All inputs and output have been preflighted; these mutations now form one transaction.
            for (int i = 0; i < recipe.inputs.Count; i++)
            {
                GoodAmount input = recipe.inputs[i];
                bool firstOccurrence = true;
                for (int j = 0; j < i; j++)
                    if (recipe.inputs[j].good == input.good) { firstOccurrence = false; break; }
                if (!firstOccurrence) continue;

                float requiredPerBatch = 0f;
                for (int j = i; j < recipe.inputs.Count; j++)
                    if (recipe.inputs[j].good == input.good) requiredPerBatch += recipe.inputs[j].amount;
                if (!TryConsume(input.good, requiredPerBatch * batches))
                    throw new InvalidOperationException("Prevalidated production inventory changed unexpectedly.");
            }

            Add(recipe.outputGood, output);
            treasury = updatedTreasury;
            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private GoodAmount Find(string good)
        {
            if (goods == null) goods = new List<GoodAmount>();
            return goods.Find(x => x != null && x.good == good);
        }
    }

    public enum DiplomaticRelation { Neutral, Friendly, Allied, Tense, Hostile, War }
    [Serializable]
    public sealed class NationState
    {
        public string id;
        public string name;
        public string settlementId;
        public float population;
        public float treasury;
        public float legitimacy = 0.5f;
        public List<string> laws = new List<string>();
    }
    [Serializable]
    public sealed class DiplomaticRecord
    {
        public string nationA;
        public string nationB;
        public DiplomaticRelation relation;
        public float trust;
        public int tradeTreaties;
        public int borderIncidents;
    }
    [Serializable]
    public sealed class GovernanceState
    {
        public List<NationState> nations = new List<NationState>();
        public List<DiplomaticRecord> relations = new List<DiplomaticRecord>();
        public bool SetRelation(string a, string b, DiplomaticRelation relation)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b) return false;
            if (relations == null) relations = new List<DiplomaticRecord>();
            DiplomaticRecord record = relations.Find(x =>
                (x.nationA == a && x.nationB == b) || (x.nationA == b && x.nationB == a));
            if (record == null) { record = new DiplomaticRecord { nationA = a, nationB = b }; relations.Add(record); }
            record.relation = relation; return true;
        }
    }

    public static class GovernanceSimulation
    {
        public static void Advance(ExtendedWorldState state, SettlementModel settlement,
            int livingPopulation, float treasury, float foodStock, float waterStock, float gameDays)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (settlement == null) return;
            if (!IsFinite(gameDays) || gameDays < 0f) throw new ArgumentOutOfRangeException(nameof(gameDays));
            if (state.nations == null) state.nations = new List<NationState>();
            if (state.diplomacy == null) state.diplomacy = new List<DiplomaticRecord>();

            string nationId = "nation_" + settlement.settlementId;
            NationState nation = state.nations.Find(x => x != null && x.id == nationId);
            bool institutionsReady = livingPopulation >= 8 &&
                settlement.BuildingCount(SettlementBuildingKind.Shelter) > 0 &&
                settlement.BuildingCount(SettlementBuildingKind.Storehouse) > 0;
            if (nation == null && institutionsReady)
            {
                nation = new NationState
                {
                    id = nationId,
                    name = string.IsNullOrWhiteSpace(settlement.displayName)
                        ? "First Nation" : settlement.displayName + " Nation",
                    settlementId = settlement.settlementId,
                    population = livingPopulation,
                    treasury = Mathf.Max(0f, IsFinite(treasury) ? treasury : 0f),
                    legitimacy = 0.55f,
                    laws = new List<string> { "Community charter" }
                };
                state.nations.Add(nation);
            }

            if (nation == null) return;
            nation.population = Mathf.Max(0, livingPopulation);
            nation.treasury = Mathf.Max(0f, IsFinite(treasury) ? treasury : 0f);
            float foodSecurity = Mathf.Clamp01((IsFinite(foodStock) ? foodStock : 0f) / 100f);
            float waterSecurity = Mathf.Clamp01((IsFinite(waterStock) ? waterStock : 0f) / 100f);
            float serviceScore = (foodSecurity + waterSecurity) * 0.5f;
            float adjustment = (serviceScore - 0.5f) * Mathf.Min(gameDays, 30f) * 0.01f;
            nation.legitimacy = Mathf.Clamp01((IsFinite(nation.legitimacy) ? nation.legitimacy : 0.5f) + adjustment);

            for (int i = 0; i < state.nations.Count; i++)
            {
                NationState a = state.nations[i];
                if (a == null || string.IsNullOrEmpty(a.id)) continue;
                for (int j = i + 1; j < state.nations.Count; j++)
                {
                    NationState b = state.nations[j];
                    if (b == null || string.IsNullOrEmpty(b.id)) continue;
                    bool exists = state.diplomacy.Exists(x => x != null &&
                        ((x.nationA == a.id && x.nationB == b.id) ||
                         (x.nationA == b.id && x.nationB == a.id)));
                    if (!exists)
                        state.diplomacy.Add(new DiplomaticRecord
                        {
                            nationA = a.id,
                            nationB = b.id,
                            relation = DiplomaticRelation.Neutral,
                            trust = 0.5f
                        });
                }
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    [Serializable]
    public sealed class WildlifeSpecies
    {
        public string id;
        public string name;
        public float population;
        public float carryingCapacity = 100f;
        public float growthRate = 0.02f;
        public float foodAvailability = 1f;
        public float habitatQuality = 1f;
        public float harvestPressure;
    }
    [Serializable]
    public sealed class EcosystemState
    {
        public List<WildlifeSpecies> species = new List<WildlifeSpecies>();
        public float pollution;
        public float temperatureAnomaly;

        public void Advance(float gameDays)
        {
            if (!IsFinite(gameDays) || gameDays < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameDays));
            if (species == null) species = new List<WildlifeSpecies>();

            pollution = Mathf.Clamp(IsFinite(pollution) ? pollution : 0f, 0f, 100f);
            temperatureAnomaly = Mathf.Clamp(IsFinite(temperatureAnomaly) ? temperatureAnomaly : 0f, -20f, 20f);
            float pollutionPenalty = pollution / 100f;
            float temperaturePenalty = Mathf.Clamp01(Mathf.Abs(temperatureAnomaly) / 20f) * 0.35f;

            for (int i = 0; i < species.Count; i++)
            {
                WildlifeSpecies s = species[i];
                if (s == null) continue;

                float population = Mathf.Max(0f, IsFinite(s.population) ? s.population : 0f);
                float baseCapacity = Mathf.Max(0f, IsFinite(s.carryingCapacity) ? s.carryingCapacity : 0f);
                float habitat = Mathf.Clamp01(IsFinite(s.habitatQuality) ? s.habitatQuality : 0f);
                float food = Mathf.Clamp01(IsFinite(s.foodAvailability) ? s.foodAvailability : 0f);
                float growthRate = Mathf.Clamp(IsFinite(s.growthRate) ? s.growthRate : 0f, 0f, 1f);
                float harvest = Mathf.Max(0f, IsFinite(s.harvestPressure) ? s.harvestPressure : 0f);
                float capacity = baseCapacity * habitat * food * (1f - pollutionPenalty) * (1f - temperaturePenalty);
                float growth = growthRate * population *
                    (1f - population / Mathf.Max(1f, capacity));
                float nextPopulation = population + (growth - harvest) * gameDays;
                s.population = Mathf.Clamp(IsFinite(nextPopulation) ? nextPopulation : 0f,
                    0f, Mathf.Max(capacity, population));
                s.carryingCapacity = baseCapacity;
                s.habitatQuality = habitat;
                s.foodAvailability = food;
                s.growthRate = growthRate;
                s.harvestPressure = harvest;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    public static class KnowledgeDiffusion
    {
        // Transfers only explicit facts; this is not semantic understanding or source verification.
        public static int Exchange(IList<HumanAgent> people, float radius, int maxFactsPerPair = 2)
        {
            if (people == null) throw new ArgumentNullException(nameof(people));
            int transfers = 0;
            for (int i = 0; i < people.Count; i++)
                for (int j = i + 1; j < people.Count; j++)
                {
                    HumanAgent a = people[i], b = people[j];
                    if (a == null || b == null) continue;
                    float meanRadius = (a.worldPosition.magnitude + b.worldPosition.magnitude) * 0.5f;
                    bool bothOnSphere = a.worldPosition.sqrMagnitude > 0.001f &&
                        b.worldPosition.sqrMagnitude > 0.001f;
                    float separation = bothOnSphere
                        ? SphericalPathfinder.ArcDistance(a.worldPosition, b.worldPosition, meanRadius)
                        : Vector3.Distance(a.worldPosition, b.worldPosition);
                    if (separation > radius) continue;
                    transfers += CopyMissing(a, b, maxFactsPerPair);
                    transfers += CopyMissing(b, a, maxFactsPerPair);
                }
            return transfers;
        }
        private static int CopyMissing(HumanAgent from, HumanAgent to, int limit)
        {
            if (from.knownFacts == null || to.knownFacts == null) return 0;
            int copied = 0;
            for (int i = 0; i < from.knownFacts.Count && copied < Mathf.Max(0, limit); i++)
                if (!string.IsNullOrWhiteSpace(from.knownFacts[i]) && !to.knownFacts.Contains(from.knownFacts[i]))
                { to.knownFacts.Add(from.knownFacts[i]); copied++; }
            return copied;
        }
    }

    [Serializable]
    public sealed class GodModeWorldEdits
    {
        public float seaLevelOffset;
        public float globalTemperatureOffset;
        public float vegetationBoost = 1f;
        public float resourceMultiplier = 1f;
        public bool pausedByPlayer;
        public void AdjustSeaLevel(float delta)
        {
            if (!IsFinite(delta)) return;
            seaLevelOffset = Mathf.Clamp((IsFinite(seaLevelOffset) ? seaLevelOffset : 0f) + delta, -1f, 1f);
        }
        public void AdjustClimate(float delta)
        {
            if (!IsFinite(delta)) return;
            globalTemperatureOffset = Mathf.Clamp((IsFinite(globalTemperatureOffset) ? globalTemperatureOffset : 0f) + delta, -10f, 10f);
        }
        public void SetVegetation(float value)
        {
            if (IsFinite(value)) vegetationBoost = Mathf.Clamp(value, 0f, 5f);
        }
        public void SetResourceMultiplier(float value)
        {
            if (IsFinite(value)) resourceMultiplier = Mathf.Clamp(value, 0f, 10f);
        }
        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    [Serializable]
    public sealed class ExtendedWorldState
    {
        public int schemaVersion = 1;
        public List<NationState> nations = new List<NationState>();
        public List<DiplomaticRecord> diplomacy = new List<DiplomaticRecord>();
        public List<WildlifeSpecies> wildlife = new List<WildlifeSpecies>();
        public float pollution;
        public float temperatureAnomaly;
        public GodModeWorldEdits worldEdits = new GodModeWorldEdits();
        public string ToJson() { return JsonUtility.ToJson(this, true); }
        public static ExtendedWorldState FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Save JSON is empty.");
            ExtendedWorldState state = JsonUtility.FromJson<ExtendedWorldState>(json);
            if (state == null || state.schemaVersion != 1) throw new InvalidOperationException("Unsupported world-state schema.");
            if (state.nations == null) state.nations = new List<NationState>();
            if (state.diplomacy == null) state.diplomacy = new List<DiplomaticRecord>();
            if (state.wildlife == null) state.wildlife = new List<WildlifeSpecies>();
            if (state.worldEdits == null) state.worldEdits = new GodModeWorldEdits();
            return state;
        }
    }

    /// <summary>
    /// Schedules the extended offline world systems on simulation ticks and shares
    /// their mutable state with the versioned local save system.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AdvancedWorldSimulationSystem : MonoBehaviour
    {
        [SerializeField] private ECS.Core.SimulationDriver simulation;
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private HumanSaveSystem saveSystem;
        [SerializeField] private ECS.Planet.PlanetMeshGenerator planet;
        [SerializeField, Min(0.1f)] private float knowledgeExchangeIntervalGameDays = 1f;
        [SerializeField, Min(0f)] private float knowledgeExchangeRadius = 25f;
        [SerializeField, Min(0)] private int maximumFactsPerPair = 2;

        private double previousGameSeconds;
        private double knowledgeAccumulatorSeconds;
        private ExtendedWorldState state;

        public ExtendedWorldState State => state;
        public float ResourceMultiplier => state != null && state.worldEdits != null
            ? Mathf.Clamp(state.worldEdits.resourceMultiplier, 0f, 10f) : 1f;

        private void Start()
        {
            if (simulation == null) simulation = FindFirstObjectByType<ECS.Core.SimulationDriver>();
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (saveSystem == null) saveSystem = FindFirstObjectByType<HumanSaveSystem>();
            if (planet == null) planet = FindFirstObjectByType<ECS.Planet.PlanetMeshGenerator>();
            if (simulation == null || simulation.Clock == null || population == null || saveSystem == null)
            {
                Debug.LogError("AdvancedWorldSimulationSystem requires SimulationDriver, HumanSimulationSystem and HumanSaveSystem.", this);
                enabled = false;
                return;
            }

            state = saveSystem.ExtendedState ?? new ExtendedWorldState();
            NormalizeState();
            EnsureStarterWildlife();
            ApplyPlanetParameters();
            previousGameSeconds = simulation.Clock.ElapsedGameSeconds;
            simulation.Clock.Tick += OnSimulationTick;
        }

        public void Advance(double elapsedGameSeconds)
        {
            if (double.IsNaN(elapsedGameSeconds) || double.IsInfinity(elapsedGameSeconds)) return;
            ExtendedWorldState latestState = saveSystem != null ? saveSystem.ExtendedState : null;
            if (latestState != null && !object.ReferenceEquals(latestState, state))
            {
                state = latestState;
                NormalizeState();
                EnsureStarterWildlife();
                previousGameSeconds = elapsedGameSeconds;
                knowledgeAccumulatorSeconds = 0d;
                ApplyPlanetParameters();
                return;
            }
            if (state == null) state = new ExtendedWorldState();
            NormalizeState();
            if (elapsedGameSeconds < previousGameSeconds) return;

            double deltaSeconds = elapsedGameSeconds - previousGameSeconds;
            previousGameSeconds = elapsedGameSeconds;
            if (deltaSeconds <= 0d || state.worldEdits.pausedByPlayer) return;

            double deltaDays = deltaSeconds / 86400d;
            if (deltaDays > 0d && deltaDays <= 36500d)
            {
                var ecosystem = new EcosystemState
                {
                    species = state.wildlife,
                    pollution = state.pollution,
                    temperatureAnomaly = state.temperatureAnomaly
                };
                ecosystem.Advance((float)deltaDays);
                state.wildlife = ecosystem.species;
                state.pollution = ecosystem.pollution;
                state.temperatureAnomaly = ecosystem.temperatureAnomaly;
            }

            if (population != null && population.Settlement != null)
            {
                int livingPopulation = 0;
                for (int i = 0; i < population.Humans.Count; i++)
                    if (population.Humans[i] != null && population.Humans[i].health > 0f)
                        livingPopulation++;
                float treasury = population.Market != null ? population.Market.treasury : 0f;
                float food = population.Resources != null ? population.Resources.food : 0f;
                float water = population.Resources != null ? population.Resources.water : 0f;
                GovernanceSimulation.Advance(state, population.Settlement, livingPopulation,
                    treasury, food, water, (float)deltaDays);
            }

            knowledgeAccumulatorSeconds += deltaSeconds;
            double interval = Math.Max(0.1d, knowledgeExchangeIntervalGameDays) * 86400d;
            if (knowledgeAccumulatorSeconds >= interval)
            {
                int intervals = (int)Math.Min(100d, Math.Floor(knowledgeAccumulatorSeconds / interval));
                knowledgeAccumulatorSeconds -= intervals * interval;
                if (knowledgeExchangeRadius > 0f && population != null)
                    for (int i = 0; i < intervals; i++)
                        KnowledgeDiffusion.Exchange(population.MutableHumans, knowledgeExchangeRadius,
                            Mathf.Max(0, maximumFactsPerPair));
            }
        }

        private void OnSimulationTick(long tick, double elapsedGameSeconds)
        {
            Advance(elapsedGameSeconds);
        }

        public void AdjustSeaLevel(float delta)
        {
            if (state == null || !IsFinite(delta)) return;
            state.worldEdits.AdjustSeaLevel(delta);
            ApplyPlanetParameters();
        }

        public void AdjustClimate(float delta)
        {
            if (state == null || !IsFinite(delta)) return;
            state.worldEdits.AdjustClimate(delta);
            state.temperatureAnomaly = state.worldEdits.globalTemperatureOffset;
            ApplyPlanetParameters();
        }

        public void SetVegetation(float value)
        {
            if (state == null || !IsFinite(value)) return;
            state.worldEdits.SetVegetation(value);
            ApplyPlanetParameters();
        }

        public void SetResourceMultiplier(float value)
        {
            if (state == null || !IsFinite(value)) return;
            state.worldEdits.SetResourceMultiplier(value);
        }

        public void ToggleAdvancedPause()
        {
            if (state == null) return;
            state.worldEdits.pausedByPlayer = !state.worldEdits.pausedByPlayer;
        }

        private void ApplyPlanetParameters()
        {
            if (planet == null) planet = FindFirstObjectByType<ECS.Planet.PlanetMeshGenerator>();
            if (planet != null && state != null && state.worldEdits != null)
                planet.ApplyWorldParameters(state.worldEdits.seaLevelOffset,
                    state.worldEdits.globalTemperatureOffset, state.worldEdits.vegetationBoost);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private void EnsureStarterWildlife()
        {
            if (state == null || state.wildlife == null || state.wildlife.Count > 0) return;
            state.wildlife.Add(new WildlifeSpecies
            {
                id = "wildlife_deer",
                name = "Deer",
                population = 55f,
                carryingCapacity = 100f,
                growthRate = 0.012f,
                foodAvailability = 0.82f,
                habitatQuality = 0.88f
            });
            state.wildlife.Add(new WildlifeSpecies
            {
                id = "wildlife_rabbit",
                name = "Rabbit",
                population = 120f,
                carryingCapacity = 220f,
                growthRate = 0.035f,
                foodAvailability = 0.92f,
                habitatQuality = 0.9f
            });
            state.wildlife.Add(new WildlifeSpecies
            {
                id = "wildlife_fox",
                name = "Fox",
                population = 18f,
                carryingCapacity = 35f,
                growthRate = 0.014f,
                foodAvailability = 0.55f,
                habitatQuality = 0.78f
            });
        }

        private void NormalizeState()
        {
            if (state.nations == null) state.nations = new List<NationState>();
            if (state.diplomacy == null) state.diplomacy = new List<DiplomaticRecord>();
            if (state.wildlife == null) state.wildlife = new List<WildlifeSpecies>();
            if (state.worldEdits == null) state.worldEdits = new GodModeWorldEdits();
            state.worldEdits.seaLevelOffset = Mathf.Clamp(IsFinite(state.worldEdits.seaLevelOffset) ? state.worldEdits.seaLevelOffset : 0f, -1f, 1f);
            state.worldEdits.globalTemperatureOffset = Mathf.Clamp(IsFinite(state.worldEdits.globalTemperatureOffset) ? state.worldEdits.globalTemperatureOffset : 0f, -10f, 10f);
            state.worldEdits.vegetationBoost = Mathf.Clamp(IsFinite(state.worldEdits.vegetationBoost) ? state.worldEdits.vegetationBoost : 1f, 0f, 5f);
            state.worldEdits.resourceMultiplier = Mathf.Clamp(IsFinite(state.worldEdits.resourceMultiplier) ? state.worldEdits.resourceMultiplier : 1f, 0f, 10f);
        }

        private void OnDestroy()
        {
            if (simulation != null && simulation.Clock != null)
                simulation.Clock.Tick -= OnSimulationTick;
            if (saveSystem != null)
            {
                if (saveSystem.ExtendedState != null) state = saveSystem.ExtendedState;
                if (state != null) saveSystem.SetExtendedState(state);
            }
        }
    }


}
