using NUnit.Framework;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class SettlementModelTests
    {
        [Test]
        public void ConstructionRequiresPopulationAndMaterials()
        {
            var settlement = new SettlementModel();
            var stock = new HumanResourcePool { wood = 10f };
            string reason;
            Assert.IsFalse(settlement.QueueConstruction(SettlementBuildingKind.Shelter, 1, stock, out reason));
            Assert.IsFalse(settlement.QueueConstruction(SettlementBuildingKind.Shelter, 2, stock, out reason));
            Assert.AreEqual(10f, stock.wood);
        }

        [Test]
        public void BuildingCompletesOnlyAfterSufficientLabour()
        {
            var settlement = new SettlementModel();
            var stock = new HumanResourcePool { wood = 30f };
            string reason;
            Assert.IsTrue(settlement.QueueConstruction(SettlementBuildingKind.Shelter, 2, stock, out reason));
            Assert.AreEqual(18f, stock.wood);
            Assert.IsFalse(settlement.AdvanceConstruction(4f, 1));
            Assert.AreEqual(0, settlement.BuildingCount(SettlementBuildingKind.Shelter));
            Assert.IsTrue(settlement.AdvanceConstruction(4f, 1));
            Assert.AreEqual(1, settlement.BuildingCount(SettlementBuildingKind.Shelter));
            Assert.AreEqual(6, settlement.HousingCapacity);
        }

        [Test]
        public void CompletedBuildingsUseValidatedSpacedSurfacePositions()
        {
            var settlement = new SettlementModel { center = UnityEngine.Vector3.up * 1000f };
            var stock = new HumanResourcePool { wood = 100f };
            string reason;

            Assert.IsTrue(settlement.QueueConstruction(SettlementBuildingKind.Shelter, 2, stock, out reason));
            Assert.IsTrue(settlement.AdvanceConstruction(8f, 1));
            Assert.IsTrue(settlement.QueueConstruction(SettlementBuildingKind.Farm, 4, stock, out reason));
            Assert.IsTrue(settlement.AdvanceConstruction(16f, 1));

            Assert.AreEqual(1000f, settlement.buildings[0].position.magnitude, 0.01f);
            Assert.AreEqual(1000f, settlement.buildings[1].position.magnitude, 0.01f);
            Assert.GreaterOrEqual(UnityEngine.Vector3.Distance(
                settlement.buildings[0].position, settlement.buildings[1].position), 8f);
        }

        [Test]
        public void GodModePlacementValidatesSurfaceAndPersistsRequestedPosition()
        {
            var center = UnityEngine.Vector3.up * 1000f;
            var candidate = new UnityEngine.Vector3(10f, 999.95f, 0f).normalized * 1000f;
            var settlement = new SettlementModel { center = center };
            var stock = new HumanResourcePool { wood = 50f };
            string reason;

            Assert.IsFalse(settlement.QueueConstructionAt(SettlementBuildingKind.Shelter, 2,
                stock, candidate, candidate.normalized, true, out reason));
            Assert.AreEqual(50f, stock.wood);

            Assert.IsTrue(settlement.QueueConstructionAt(SettlementBuildingKind.Shelter, 2,
                stock, candidate, candidate.normalized, false, out reason));
            Assert.IsTrue(settlement.activeProject.hasRequestedPosition);
            Assert.IsTrue(settlement.AdvanceConstruction(8f, 1));
            Assert.AreEqual(candidate, settlement.buildings[0].position);
        }

        [Test]
        public void OnlyOneProjectCanBeActive()
        {
            var settlement = new SettlementModel();
            var stock = new HumanResourcePool { wood = 100f };
            string reason;
            Assert.IsTrue(settlement.QueueConstruction(SettlementBuildingKind.Shelter, 2, stock, out reason));
            Assert.IsFalse(settlement.QueueConstruction(SettlementBuildingKind.Farm, 2, stock, out reason));
        }

        [Test]
        public void FarmsProduceFoodAndStorehousesIncreaseCapacity()
        {
            var settlement = new SettlementModel();
            settlement.buildings.Add(new SettlementBuilding { kind = SettlementBuildingKind.Farm });
            settlement.buildings.Add(new SettlementBuilding { kind = SettlementBuildingKind.Storehouse });
            var stock = new HumanResourcePool { food = 100f, foodCapacity = 100f };
            settlement.Produce(10f, stock);
            Assert.AreEqual(103.5f, stock.food, 0.001f);
            Assert.AreEqual(200f, settlement.StorageCapacityBonus);
        }

        [Test]
        public void RecommendedSettlementStartsWithShelterThenFarm()
        {
            var settlement = new SettlementModel();
            var stock = new HumanResourcePool { wood = 100f };
            string reason;
            Assert.IsTrue(settlement.TryStartRecommendedProject(2, stock, out reason));
            Assert.AreEqual(SettlementBuildingKind.Shelter, settlement.activeProject.kind);
            settlement.AdvanceConstruction(8f, 1);
            Assert.AreEqual(1, settlement.BuildingCount(SettlementBuildingKind.Shelter));
            Assert.IsTrue(settlement.TryStartRecommendedProject(4, stock, out reason));
            Assert.AreEqual(SettlementBuildingKind.Farm, settlement.activeProject.kind);
        }

        [Test]
        public void InvalidConstructionTimeIsRejected()
        {
            var settlement = new SettlementModel();
            Assert.Throws<System.ArgumentOutOfRangeException>(() => settlement.AdvanceConstruction(-1f, 1));
        }
    }
}
