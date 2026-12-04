using NUnit.Framework;
using UnityEngine;
using ECS.Planet;

namespace ECS.Tests
{
    public sealed class PlanetBiomeClassifierTests
    {
        [Test]
        public void RepresentativeBiomeColorsAreFinite()
        {
            foreach (BiomeType biome in System.Enum.GetValues(typeof(BiomeType)))
            {
                Color color = PlanetBiomeClassifier.GetRepresentativeColor(biome);
                Assert.IsFalse(float.IsNaN(color.r) || float.IsInfinity(color.r));
                Assert.IsFalse(float.IsNaN(color.g) || float.IsInfinity(color.g));
                Assert.IsFalse(float.IsNaN(color.b) || float.IsInfinity(color.b));
            }
        }

        [Test]
        public void LowElevationIsClassifiedAsOcean()
        {
            Assert.AreEqual(BiomeType.Ocean, PlanetBiomeClassifier.Classify(0.5f, 0.2f, 0.5f, 0.6f));
        }

        [Test]
        public void HotDryLowlandIsDesert()
        {
            Assert.AreEqual(BiomeType.Desert, PlanetBiomeClassifier.Classify(0.2f, 0.6f, 0.1f, 0.9f));
        }
    }
}
