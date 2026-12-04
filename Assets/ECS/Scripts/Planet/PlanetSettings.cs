using UnityEngine;

namespace ECS.Planet
{
    [CreateAssetMenu(fileName = "ECS_PlanetSettings", menuName = "ECS/Planet Settings", order = 1)]
    public sealed class PlanetSettings : ScriptableObject
    {
        [SerializeField, Min(10f)] private float radius = 1000f;
        [SerializeField, Range(16, 256)] private int longitudeSegments = 128;
        [SerializeField, Range(8, 128)] private int latitudeSegments = 64;
        [SerializeField, Min(0f)] private float terrainAmplitude = 18f;
        [SerializeField, Min(0.0001f)] private float noiseScale = 2.4f;
        [SerializeField] private int seed = 18273;
        [SerializeField] private Material surfaceMaterial;

        public float Radius => radius;
        public int LongitudeSegments => longitudeSegments;
        public int LatitudeSegments => latitudeSegments;
        public float TerrainAmplitude => terrainAmplitude;
        public float NoiseScale => noiseScale;
        public int Seed => seed;
        public Material SurfaceMaterial => surfaceMaterial;

        private void OnValidate()
        {
            radius = Mathf.Max(10f, radius);
            longitudeSegments = Mathf.Clamp(longitudeSegments, 16, 256);
            latitudeSegments = Mathf.Clamp(latitudeSegments, 8, 128);
            terrainAmplitude = Mathf.Max(0f, terrainAmplitude);
            noiseScale = Mathf.Max(0.0001f, noiseScale);
        }
    }
}