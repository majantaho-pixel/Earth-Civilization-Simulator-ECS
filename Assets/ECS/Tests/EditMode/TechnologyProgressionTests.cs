using NUnit.Framework;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class TechnologyProgressionTests
    {
        [Test]
        public void EraDoesNotAdvanceWithoutResearch()
        {
            var tech = new TechnologyProgression();
            Assert.AreEqual(CivilizationEra.Primitive, tech.CurrentEra);
            Assert.IsFalse(tech.IsCompleted("stone_tools"));
        }

        [Test]
        public void PopulationAndPrerequisitesGateResearch()
        {
            var tech = new TechnologyProgression();
            var resources = new HumanResourcePool { wood = 100f };
            string reason;
            Assert.IsFalse(tech.TryBeginResearch("cultivation", 20, resources, out reason));
            Assert.IsFalse(string.IsNullOrEmpty(reason));
            Assert.IsFalse(tech.TryBeginResearch("stone_tools", 1, resources, out reason));
            Assert.IsTrue(tech.TryBeginResearch("stone_tools", 2, resources, out reason));
            Assert.IsFalse(tech.TryBeginResearch("basic_shelter", 2, resources, out reason));
        }

        [Test]
        public void CompletedResearchUnlocksNextTechnologyAndEra()
        {
            var tech = new TechnologyProgression();
            var resources = new HumanResourcePool { wood = 100f };
            string reason;
            Assert.IsTrue(tech.TryBeginResearch("stone_tools", 2, resources, out reason));
            Assert.IsTrue(tech.AddResearchPoints(10f));
            Assert.IsTrue(tech.IsCompleted("stone_tools"));
            Assert.AreEqual(CivilizationEra.Stone, tech.CurrentEra);
            Assert.IsTrue(tech.TryBeginResearch("controlled_fire", 2, resources, out reason));
        }

        [Test]
        public void ResearchProgressIsClampedAndInvalidPointsAreRejected()
        {
            var tech = new TechnologyProgression();
            var resources = new HumanResourcePool { wood = 100f };
            string reason;
            Assert.IsTrue(tech.TryBeginResearch("stone_tools", 2, resources, out reason));
            Assert.IsFalse(tech.AddResearchPoints(float.NaN));
            Assert.IsTrue(tech.AddResearchPoints(1000f));
            Assert.AreEqual(1f, tech.GetResearchProgress("stone_tools"));
        }
    }
}
