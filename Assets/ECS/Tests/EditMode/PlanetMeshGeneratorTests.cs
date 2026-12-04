using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ECS.Planet;

namespace ECS.Tests
{
    public sealed class PlanetMeshGeneratorTests
    {
        [Test]
        public void GeneratedPlanetHasSurfaceGeometryAndMultipleBiomeColors()
        {
            GameObject planet = new GameObject("PlanetMeshTest");
            planet.SetActive(false);
            PlanetSettings settings = ScriptableObject.CreateInstance<PlanetSettings>();
            try
            {
                planet.AddComponent<MeshFilter>();
                planet.AddComponent<MeshRenderer>();
                planet.AddComponent<MeshCollider>();
                PlanetMeshGenerator generator = planet.AddComponent<PlanetMeshGenerator>();
                typeof(PlanetMeshGenerator).GetField("settings", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(generator, settings);
                planet.SetActive(true);
                generator.Generate();

                Mesh mesh = planet.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(mesh);
                Assert.Greater(mesh.vertexCount, 1000);
                Assert.AreEqual(mesh.vertexCount, mesh.colors32.Length);
                var uniqueColors = new HashSet<Color32>(mesh.colors32);
                Assert.Greater(uniqueColors.Count, 4, "The procedural sphere should contain several biome/ocean colors.");
            }
            finally
            {
                Object.DestroyImmediate(planet);
                Object.DestroyImmediate(settings);
            }
        }
    }
}
