using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class WorldControlSystemTests
    {
        private GameObject root;
        private HumanSimulationSystem population;
        private WorldControlSystem controls;
        private HumanAgent founder;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("WorldControlTest");
            population = root.AddComponent<HumanSimulationSystem>();
            founder = HumanAgent.CreateFounder("Test", BiologicalSex.Female, Vector3.up * 1000f, 77);
            population.AddHuman(founder);
            controls = root.AddComponent<WorldControlSystem>();
            typeof(WorldControlSystem).GetField("population", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(controls, population);
            controls.SelectHuman(founder.id);
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        [Test]
        public void GodModeCommandsAreBlockedInObserverMode()
        {
            Assert.IsFalse(controls.GrantResources(10f, 10f, 10f));
            Assert.IsFalse(controls.RenameSelected("New Name"));
            Assert.AreEqual("Test", founder.displayName);
        }

        [Test]
        public void GodModeCanRenameAndGrantResources()
        {
            controls.SetMode(WorldControlMode.GodMode);
            Assert.IsTrue(controls.RenameSelected("Founder One"));
            Assert.IsTrue(controls.GrantResources(10f, 12f, 5f));
            Assert.AreEqual("Founder One", founder.displayName);
            Assert.AreEqual(45f, population.Resources.food);
            Assert.AreEqual(62f, population.Resources.water);
            Assert.AreEqual(5f, population.Resources.wood);
        }

        [Test]
        public void ManualMovementIsAvailableOnlyInHumanMode()
        {
            Vector3 destination = new Vector3(10f, 1000f, 10f);
            Assert.IsFalse(controls.MoveSelectedHuman(destination));
            controls.SetMode(WorldControlMode.HumanMode);
            Assert.IsTrue(controls.MoveSelectedHuman(destination));
            Assert.IsTrue(founder.hasManualDestination);
            Assert.AreEqual(destination, founder.manualDestination);
        }
    }
}
