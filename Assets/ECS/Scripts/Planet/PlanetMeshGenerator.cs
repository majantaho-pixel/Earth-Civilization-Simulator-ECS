using UnityEngine;
using UnityEngine.Rendering;

namespace ECS.Planet
{
    /// <summary>Builds a deterministic Earth-like UV sphere mesh with finite procedural elevation.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class PlanetMeshGenerator : MonoBehaviour
    {
        [SerializeField] private PlanetSettings settings;
        [SerializeField] private bool generateOnAwake = true;

        private Mesh generatedMesh;

        private void Awake()
        {
            if (generateOnAwake)
                Generate();
        }

        [ContextMenu("Generate Planet")]
        public void Generate()
        {
            if (settings == null)
            {
                Debug.LogError("PlanetSettings is not assigned.", this);
                return;
            }

            int lon = settings.LongitudeSegments;
            int lat = settings.LatitudeSegments;
            int vertexCount = (lon + 1) * (lat + 1);
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uv = new Vector2[vertexCount];
            var triangles = new int[lon * lat * 6];

            float seedOffset = settings.Seed * 0.00137f;
            int v = 0;
            for (int y = 0; y <= lat; y++)
            {
                float vv = (float)y / lat;
                float latitude = Mathf.PI * (vv - 0.5f);
                float cosLat = Mathf.Cos(latitude);
                float sinLat = Mathf.Sin(latitude);

                for (int x = 0; x <= lon; x++)
                {
                    float uu = (float)x / lon;
                    float longitude = uu * Mathf.PI * 2f;
                    Vector3 direction = new Vector3(
                        cosLat * Mathf.Cos(longitude),
                        sinLat,
                        cosLat * Mathf.Sin(longitude)).normalized;

                    float elevation = SampleElevation(direction, seedOffset);
                    float radialDistance = Mathf.Max(1f, settings.Radius + elevation);
                    vertices[v] = direction * radialDistance;
                    normals[v] = direction;
                    uv[v] = new Vector2(uu, vv);
                    v++;
                }
            }

            int t = 0;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x;
                    int b = a + lon + 1;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b + 1;
                }
            }

            if (generatedMesh != null)
            {
                if (Application.isPlaying) Destroy(generatedMesh);
                else DestroyImmediate(generatedMesh);
            }

            generatedMesh = new Mesh
            {
                name = "ECS Procedural Planet",
                indexFormat = vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            generatedMesh.vertices = vertices;
            generatedMesh.normals = normals;
            generatedMesh.uv = uv;
            generatedMesh.triangles = triangles;
            generatedMesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = generatedMesh;
            GetComponent<MeshCollider>().sharedMesh = null;
            GetComponent<MeshCollider>().sharedMesh = generatedMesh;

            var renderer = GetComponent<MeshRenderer>();
            if (settings.SurfaceMaterial != null)
                renderer.sharedMaterial = settings.SurfaceMaterial;
        }

        private float SampleElevation(Vector3 p, float seedOffset)
        {
            float scale = settings.NoiseScale;
            float n1 = Mathf.PerlinNoise(p.x * scale + seedOffset, p.y * scale + seedOffset) * 2f - 1f;
            float n2 = Mathf.PerlinNoise(p.y * scale * 2.03f - seedOffset, p.z * scale * 2.03f) * 2f - 1f;
            float n3 = Mathf.PerlinNoise(p.z * scale * 4.07f, p.x * scale * 4.07f + seedOffset) * 2f - 1f;
            float elevation = (n1 * 0.62f + n2 * 0.26f + n3 * 0.12f) * settings.TerrainAmplitude;
            return float.IsNaN(elevation) || float.IsInfinity(elevation) ? 0f : elevation;
        }

        private void OnDestroy()
        {
            if (generatedMesh == null) return;
            if (Application.isPlaying) Destroy(generatedMesh);
            else DestroyImmediate(generatedMesh);
        }
    }
}