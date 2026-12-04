using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class WorldResourceFieldTests
    {
        [Test]
        public void FindsNearestMatchingNonEmptyNode()
        {
            var field = WorldResourceField.CreateStarterField();
            WorldResourceNode node = field.FindNearest(WorldResourceKind.Food, Vector3.zero, 50f);
            Assert.IsNotNull(node);
            Assert.AreEqual("starter_food_patch", node.id);
        }

        [Test]
        public void HarvestNeverMakesNodeNegative()
        {
            var node = new WorldResourceNode { amount = 3f };
            Assert.AreEqual(3f, node.Harvest(20f));
            Assert.AreEqual(0f, node.amount);
            Assert.AreEqual(0f, node.Harvest(1f));
        }

        [Test]
        public void RegenerationRespectsCapacity()
        {
            var node = new WorldResourceNode { amount = 9f, capacity = 10f, regenerationPerGameHour = 5f };
            node.Regenerate(10f);
            Assert.AreEqual(10f, node.amount);
        }

        [Test]
        public void AgentTravelsToResourceBeforeHarvesting()
        {
            var field = new WorldResourceField(new List<WorldResourceNode>
            {
                new WorldResourceNode { id = "wood", kind = WorldResourceKind.Wood,
                    position = new Vector3(10f, 0f, 0f), amount = 50f, harvestPerGameHour = 10f,
                    interactionRadius = 1f }
            });
            var human = HumanAgent.CreateFounder("Test", BiologicalSex.Male, Vector3.zero, 42);
            human.currentActivity = HumanActivity.Gather;
            var camp = new HumanResourcePool { wood = 0f };
            var executor = new HumanWorldActionExecutor { MovementUnitsPerGameHour = 5f };
            executor.Execute(human, field, camp, 1f);
            Assert.AreEqual(5f, human.worldPosition.x, 0.001f);
            Assert.AreEqual(0f, camp.wood);
            executor.Execute(human, field, camp, 1f);
            Assert.Greater(camp.wood, 0f);
            Assert.Less(50f, field.Nodes[0].amount);
        }

        [Test]
        public void AgentFollowsSphericalArcInsteadOfCuttingThroughPlanet()
        {
            var field = new WorldResourceField(new List<WorldResourceNode>
            {
                new WorldResourceNode { id = "wood", kind = WorldResourceKind.Wood,
                    position = new Vector3(100f, 0f, 0f), amount = 50f, interactionRadius = 1f }
            });
            var human = HumanAgent.CreateFounder("Surface walker", BiologicalSex.Male,
                new Vector3(0f, 0f, 100f), 43);
            human.currentActivity = HumanActivity.Gather;
            var executor = new HumanWorldActionExecutor { MovementUnitsPerGameHour = 10f };
            executor.Execute(human, field, new HumanResourcePool(), 1f);

            Assert.AreEqual(100f, human.worldPosition.magnitude, 0.01f);
            Assert.Greater(human.worldPosition.x, 0f);
            Assert.Greater(human.worldPosition.z, 0f);
        }

        [Test]
        public void StarterResourcesArePlacedRelativeToSurfaceOrigin()
        {
            Vector3 origin = new Vector3(0f, 1000f, 0f);
            var field = WorldResourceField.CreateStarterField(origin);
            Assert.AreEqual(origin + new Vector3(8f, 0f, 3f), field.Nodes[0].position);
            Assert.AreEqual(origin + new Vector3(-7f, 0f, 4f), field.Nodes[1].position);
        }

        [Test]
        public void RejectsInvalidHarvestAndTime()
        {
            var node = new WorldResourceNode();
            Assert.Throws<ArgumentOutOfRangeException>(() => node.Harvest(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => node.Regenerate(float.NaN));
        }
    }
}
