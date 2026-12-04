using UnityEngine;
using UnityEngine.Rendering;

namespace ECS.Planet
{
    /// <summary>Procedural spherical world with broad continental masses, ocean basins and biome vertex colours.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class PlanetMeshGenerator : MonoBehaviour
    {
        [SerializeField] private PlanetSettings settings;
        [SerializeField] private bool generateOnAwake = true;
        [SerializeField] private bool useEarthInspiredGeography = true;
        [SerializeField, Range(0f, 1f)] private float seaLevel = 0.49f;
        [SerializeField, Range(0.25f, 3.3f)] private float continentScale = 1f;
        [SerializeField, Range(0.5f, 8.3f)] private float detailScale = 3.33f;
        [SerializeField, Range(-1f, 1f)] private float worldSeaLevelOffset;
        [SerializeField, Range(-10f, 10f)] private float worldTemperatureOffset;
        [SerializeField, Range(0f, 5f)] private float worldVegetationBoost = 1f;
        private Mesh generatedMesh;

        public float PlanetRadius => settings != null ? settings.Radius : 1000f;

        public void ApplyWorldParameters(float seaLevelOffset, float temperatureOffset, float vegetationBoost)
        {
            float nextSea = Mathf.Clamp(seaLevelOffset, -1f, 1f);
            float nextTemperature = Mathf.Clamp(temperatureOffset, -10f, 10f);
            float nextVegetation = Mathf.Clamp(vegetationBoost, 0f, 5f);
            if (Mathf.Approximately(worldSeaLevelOffset, nextSea) &&
                Mathf.Approximately(worldTemperatureOffset, nextTemperature) &&
                Mathf.Approximately(worldVegetationBoost, nextVegetation)) return;
            worldSeaLevelOffset = nextSea;
            worldTemperatureOffset = nextTemperature;
            worldVegetationBoost = nextVegetation;
            if (isActiveAndEnabled && settings != null) Generate();
        }

        private void Awake() { if (generateOnAwake) Generate(); }

        public Vector3 GetSurfacePoint(Vector3 direction, float normalOffset = 0.5f)
        {
            Vector3 normal = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up;
            MeshCollider collider = GetComponent<MeshCollider>();
            float radius = PlanetRadius;
            Ray ray = new Ray(transform.position + normal * radius * 2f, -normal);
            RaycastHit hit;
            if (collider != null && collider.Raycast(ray, out hit, radius * 3f))
                return hit.point + hit.normal * normalOffset;
            return transform.position + normal * (radius + normalOffset);
        }

        [ContextMenu("Generate Planet")]
        public void Generate()
        {
            if (settings == null) { Debug.LogError("PlanetSettings is not assigned.", this); return; }
            int lon = settings.LongitudeSegments, lat = settings.LatitudeSegments;
            int count = (lon + 1) * (lat + 1);
            var vertices = new Vector3[count];
            var uv = new Vector2[count];
            var colors = new Color[count];
            var triangles = new int[lon * lat * 6];
            float seed = settings.Seed * 0.00137f;
            int v = 0;

            for (int y = 0; y <= lat; y++)
            {
                float vv = (float)y / lat;
                float latitude = Mathf.PI * (vv - 0.5f);
                float cosLat = Mathf.Cos(latitude);
                for (int x = 0; x <= lon; x++)
                {
                    float uu = (float)x / lon;
                    float longitude = uu * Mathf.PI * 2f;
                    Vector3 direction = new Vector3(cosLat * Mathf.Cos(longitude),
                        Mathf.Sin(latitude), cosLat * Mathf.Sin(longitude)).normalized;

                    float continental = SampleNoise(direction, continentScale * settings.NoiseScale, seed);
                    float detail = SampleNoise(direction, detailScale * settings.NoiseScale, seed + 17.3f);
                    float mountain = SampleNoise(direction, detailScale * 2.8f * settings.NoiseScale, seed + 71.9f);
                    float effectiveSeaLevel = Mathf.Clamp01(seaLevel + worldSeaLevelOffset * 0.08f);
                    float proceduralLand = Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(effectiveSeaLevel - 0.045f, effectiveSeaLevel + 0.045f, continental));
                    float latitudeDegrees = vv * 180f - 90f;
                    float longitudeDegrees = uu * 360f;
                    bool geographicLand = EarthGeographyData.IsLand(latitudeDegrees, longitudeDegrees);
                    float landMask = useEarthInspiredGeography ? (geographicLand ? 1f : 0f) : proceduralLand;
                    float river = useEarthInspiredGeography && geographicLand
                        ? EarthGeographyData.RiverInfluence(latitudeDegrees, longitudeDegrees) : 0f;
                    float landRelief = (continental - effectiveSeaLevel) * 2.4f + (detail - 0.5f) * 0.34f;
                    landRelief -= river * 0.11f;
                    float oceanRelief = -0.025f - (0.5f - continental) * 0.14f;
                    float mountainRelief = Mathf.Pow(Mathf.Clamp01(mountain), 3f) * 0.25f * landMask;
                    float elevation = Mathf.Lerp(oceanRelief, landRelief + mountainRelief, landMask);
                    vertices[v] = direction * Mathf.Max(1f, settings.Radius + elevation * settings.TerrainAmplitude * 3.2f);
                    uv[v] = new Vector2(uu, vv);

                    float elevation01 = Mathf.Clamp01(0.5f + elevation * 1.8f);
                    float moisture = SampleNoise(direction, detailScale * 0.72f * settings.NoiseScale, seed + 133.7f);
                    moisture = Mathf.Clamp01(moisture * Mathf.Lerp(0.55f, 1.25f, worldVegetationBoost / 5f));
                    float latitudeFactor = Mathf.Abs(direction.y);
                    float temperature = Mathf.Clamp01(1f - latitudeFactor * 0.88f -
                        Mathf.Max(0f, elevation) * 0.45f + worldTemperatureOffset * 0.02f);
                    BiomeType biome = elevation01 < 0.49f ? BiomeType.Ocean :
                        PlanetBiomeClassifier.Classify(latitudeFactor, elevation01, moisture, temperature);
                    Color color = PlanetBiomeClassifier.GetRepresentativeColor(biome);
                    if (biome == BiomeType.Ocean)
                        color = Color.Lerp(color, new Color(0.02f, 0.09f, 0.19f), Mathf.Clamp01(-elevation * 2.5f));
                    else if (landMask < 0.98f)
                        color = Color.Lerp(PlanetBiomeClassifier.GetRepresentativeColor(BiomeType.Ocean), color, landMask);
                    colors[v++] = color;
                }
            }

            int t = 0;
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + lon + 1;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                    triangles[t++] = a + 1; triangles[t++] = b; triangles[t++] = b + 1;
                }

            if (generatedMesh != null)
            {
                if (Application.isPlaying) Destroy(generatedMesh); else DestroyImmediate(generatedMesh);
            }
            generatedMesh = new Mesh
            {
                name = useEarthInspiredGeography ? "ECS Earth-Inspired Geographic Planet" : "ECS Procedural Continental Planet",
                indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            generatedMesh.vertices = vertices;
            generatedMesh.uv = uv;
            generatedMesh.colors = colors;
            generatedMesh.triangles = triangles;
            generatedMesh.RecalculateNormals();
            generatedMesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = generatedMesh;
            MeshCollider collider = GetComponent<MeshCollider>();
            collider.sharedMesh = null;
            collider.sharedMesh = generatedMesh;
            if (settings.SurfaceMaterial != null)
                GetComponent<MeshRenderer>().sharedMaterial = settings.SurfaceMaterial;
        }

        private static float SampleNoise(Vector3 p, float scale, float seed)
        {
            float x = p.x * scale + seed, y = p.y * scale + seed * 0.73f, z = p.z * scale - seed * 0.41f;
            return (Mathf.PerlinNoise(x, y) + Mathf.PerlinNoise(y + 31.7f, z - 17.1f) +
                Mathf.PerlinNoise(z + 11.3f, x - 23.9f)) / 3f;
        }

        private void OnDestroy()
        {
            if (generatedMesh == null) return;
            if (Application.isPlaying) Destroy(generatedMesh); else DestroyImmediate(generatedMesh);
        }
    }
}
