using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ECS.Humans;
using ECS.Planet;

namespace ECS.Tests
{
    public sealed class AdvancedWorldSystemsTests
    {
        [Test]
        public void RewardedExplorationTimeUsesFinalizedThreeAdSchedule()
        {
            Assert.AreEqual(180d, CharacterExplorationAccessSystem.GetRewardSecondsForAdCount(1));
            Assert.AreEqual(180d, CharacterExplorationAccessSystem.GetRewardSecondsForAdCount(2));
            Assert.AreEqual(240d, CharacterExplorationAccessSystem.GetRewardSecondsForAdCount(3));
            Assert.AreEqual(0d, CharacterExplorationAccessSystem.GetRewardSecondsForAdCount(0));
            Assert.AreEqual(0d, CharacterExplorationAccessSystem.GetRewardSecondsForAdCount(4));
        }

        [Test]
        public void ExplorationTimerConsumesDailyFreeAllowanceBeforeRewardedTime()
        {
            double free = 120d;
            double rewarded = 300d;
            CharacterExplorationAccessSystem.ConsumeTime(ref free, ref rewarded, 180d);
            Assert.AreEqual(0d, free, 0.001d);
            Assert.AreEqual(240d, rewarded, 0.001d);
            CharacterExplorationAccessSystem.ConsumeTime(ref free, ref rewarded, 600d);
            Assert.AreEqual(0d, free, 0.001d);
            Assert.AreEqual(0d, rewarded, 0.001d);
        }

        [Test]
        public void ExplorationTimerIgnoresInvalidOrNegativeElapsedTime()
        {
            double free = 300d;
            double rewarded = 180d;
            CharacterExplorationAccessSystem.ConsumeTime(ref free, ref rewarded, double.NaN);
            CharacterExplorationAccessSystem.ConsumeTime(ref free, ref rewarded, -10d);
            Assert.AreEqual(300d, free, 0.001d);
            Assert.AreEqual(180d, rewarded, 0.001d);
        }

        [Test]
        public void SphericalPathfinderFindsTraversableRoute()
        {
            var nodes = new List<WorldWaypoint>
            {
                new WorldWaypoint { id = "a", position = new Vector3(0, 0, 100), traversable = true },
                new WorldWaypoint { id = "blocked", position = new Vector3(0, 50, 86.6f), traversable = false },
                new WorldWaypoint { id = "b", position = new Vector3(0, 100, 0), traversable = true }
            };
            List<Vector3> path = SphericalPathfinder.FindPath(nodes, 0, 2, 200f, 100f);
            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(nodes[0].position, path[0]);
            Assert.AreEqual(nodes[2].position, path[1]);
        }

        [Test]
        public void BuildingPlacementRejectsWaterAndCloseStructures()
        {
            Assert.AreEqual(PlacementFailure.Water,
                BuildingPlacementValidator.Validate(Vector3.up * 100, Vector3.up, null, 10, 20, 100, Vector3.zero, true));
            Assert.AreEqual(PlacementFailure.TooClose,
                BuildingPlacementValidator.Validate(Vector3.up * 100, Vector3.up,
                    new List<Vector3> { Vector3.up * 104 }, 10, 20, 100, Vector3.zero, false));
        }

        [Test]
        public void ProductionConsumesInputsAndCreatesOutput()
        {
            var inventory = new ProductionInventory { wagePerWorkerHour = 1f, taxRate = 0.1f, treasury = 100f };
            inventory.Add("wood", 10f);
            var recipe = new ProductionRecipe
            {
                id = "planks", outputGood = "plank", outputAmount = 2f, workHours = 1f,
                inputs = new List<GoodAmount> { new GoodAmount { good = "wood", amount = 2f } }
            };
            Assert.IsTrue(inventory.Run(recipe, 2f, 2f));
            Assert.AreEqual(4f, inventory.Get("plank"), 0.001f);
            Assert.AreEqual(6f, inventory.Get("wood"), 0.001f);
        }

        [Test]
        public void ProductionRejectsNegativeIngredientsWithoutChangingInventory()
        {
            var inventory = new ProductionInventory();
            inventory.Add("wood", 10f);
            var recipe = new ProductionRecipe
            {
                outputGood = "plank",
                outputAmount = 1f,
                workHours = 1f,
                inputs = new List<GoodAmount> { new GoodAmount { good = "wood", amount = -2f } }
            };

            Assert.IsFalse(inventory.Run(recipe, 1f, 1f));
            Assert.AreEqual(10f, inventory.Get("wood"), 0.001f);
            Assert.AreEqual(0f, inventory.Get("plank"), 0.001f);
            Assert.IsFalse(inventory.TryConsume("wood", -5f));
        }

        [Test]
        public void ProductionAggregatesDuplicateIngredientsBeforeConsuming()
        {
            var inventory = new ProductionInventory();
            inventory.Add("wood", 10f);
            var recipe = new ProductionRecipe
            {
                outputGood = "plank",
                outputAmount = 1f,
                workHours = 1f,
                inputs = new List<GoodAmount>
                {
                    new GoodAmount { good = "wood", amount = 6f },
                    new GoodAmount { good = "wood", amount = 6f }
                }
            };

            Assert.IsTrue(inventory.Run(recipe, 2f, 1f));
            Assert.AreEqual(0f, inventory.Get("wood"), 0.001f);
            Assert.AreEqual(10f / 12f, inventory.Get("plank"), 0.001f);
        }

        [Test]
        public void NationFormationRequiresPopulationAndSettlementInstitutions()
        {
            var state = new ExtendedWorldState();
            var settlement = new SettlementModel { displayName = "River Town" };
            settlement.buildings.Add(new SettlementBuilding { kind = SettlementBuildingKind.Shelter });
            settlement.buildings.Add(new SettlementBuilding { kind = SettlementBuildingKind.Storehouse });

            GovernanceSimulation.Advance(state, settlement, 7, 100f, 100f, 100f, 10f);
            Assert.AreEqual(0, state.nations.Count);

            GovernanceSimulation.Advance(state, settlement, 8, 100f, 100f, 100f, 10f);
            Assert.AreEqual(1, state.nations.Count);
            Assert.AreEqual("River Town Nation", state.nations[0].name);
            Assert.Greater(state.nations[0].legitimacy, 0.55f);

            state.nations.Add(new NationState { id = "nation_other", name = "Other Nation" });
            GovernanceSimulation.Advance(state, settlement, 8, 100f, 100f, 100f, 1f);
            Assert.AreEqual(1, state.diplomacy.Count);
            Assert.AreEqual(DiplomaticRelation.Neutral, state.diplomacy[0].relation);
        }

        [Test]
        public void GovernanceAndEcosystemAdvanceDeterministically()
        {
            var government = new GovernanceState();
            Assert.IsTrue(government.SetRelation("a", "b", DiplomaticRelation.Allied));
            Assert.AreEqual(DiplomaticRelation.Allied, government.relations[0].relation);
            var ecology = new EcosystemState();
            ecology.species.Add(new WildlifeSpecies
            {
                id = "deer", population = 40f, carryingCapacity = 100f,
                growthRate = 0.02f, foodAvailability = 1f, habitatQuality = 1f
            });
            ecology.Advance(10f);
            Assert.Greater(ecology.species[0].population, 40f);
        }

        [Test]
        public void EcosystemSanitizesInvalidSpeciesAndEnvironmentValues()
        {
            var ecology = new EcosystemState
            {
                pollution = float.NaN,
                temperatureAnomaly = float.PositiveInfinity
            };
            ecology.species.Add(new WildlifeSpecies
            {
                id = "invalid",
                population = float.NaN,
                carryingCapacity = float.PositiveInfinity,
                growthRate = float.NaN,
                foodAvailability = float.PositiveInfinity,
                habitatQuality = float.NaN,
                harvestPressure = float.NegativeInfinity
            });

            Assert.DoesNotThrow(() => ecology.Advance(5f));
            Assert.IsFalse(float.IsNaN(ecology.species[0].population));
            Assert.IsFalse(float.IsInfinity(ecology.species[0].population));
            Assert.AreEqual(0f, ecology.pollution);
            Assert.AreEqual(0f, ecology.temperatureAnomaly);
        }

        [Test]
        public void KnowledgeDiffusionUsesSurfaceArcRatherThanChordDistance()
        {
            HumanAgent a = HumanAgent.CreateFounder("A", BiologicalSex.Male, new Vector3(0f, 0f, 1000f), 1);
            HumanAgent b = HumanAgent.CreateFounder("B", BiologicalSex.Female, new Vector3(1000f, 0f, 0f), 2);
            a.knownFacts.Add("surface navigation");

            // The straight chord is about 1414 units, but the spherical arc is about 1571.
            // A 1500-unit interaction radius must therefore reject this exchange.
            int transfers = KnowledgeDiffusion.Exchange(new List<HumanAgent> { a, b }, 1500f);
            Assert.AreEqual(0, transfers);
            Assert.IsFalse(b.knownFacts.Contains("surface navigation"));
        }

        [Test]
        public void EarthReferenceDataRecognizesContinentsAndOcean()
        {
            Assert.IsTrue(EarthGeographyData.IsLand(40f, -100f));
            Assert.IsTrue(EarthGeographyData.IsLand(-5f, 20f));
            Assert.IsFalse(EarthGeographyData.IsLand(0f, -140f));
        }

        [Test]
        public void SaveSystemNormalizesExtendedWorldStateBeforePersistence()
        {
            var root = new GameObject("Save normalization test");
            try
            {
                var saves = root.AddComponent<HumanSaveSystem>();
                var state = new ExtendedWorldState
                {
                    nations = null,
                    diplomacy = null,
                    wildlife = null,
                    worldEdits = null,
                    pollution = float.NaN,
                    temperatureAnomaly = float.PositiveInfinity
                };

                saves.SetExtendedState(state);

                Assert.NotNull(saves.ExtendedState.nations);
                Assert.NotNull(saves.ExtendedState.diplomacy);
                Assert.NotNull(saves.ExtendedState.wildlife);
                Assert.NotNull(saves.ExtendedState.worldEdits);
                Assert.AreEqual(0f, saves.ExtendedState.pollution);
                Assert.AreEqual(0f, saves.ExtendedState.temperatureAnomaly);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ExtendedWorldStateRoundTripsPersistentSystems()
        {
            var state = new ExtendedWorldState();
            state.nations.Add(new NationState { id = "n1", name = "Test Nation", population = 25 });
            state.wildlife.Add(new WildlifeSpecies { id = "w1", population = 12 });
            state.worldEdits.AdjustSeaLevel(0.2f);
            ExtendedWorldState restored = ExtendedWorldState.FromJson(state.ToJson());
            Assert.AreEqual("Test Nation", restored.nations[0].name);
            Assert.AreEqual(12f, restored.wildlife[0].population);
            Assert.AreEqual(0.2f, restored.worldEdits.seaLevelOffset, 0.001f);
        }
    }
}
