using System.Collections.Generic;
using UnityEngine;
using ECS.Planet;

namespace ECS.Humans
{
    /// <summary>
    /// Lightweight runtime presenter for simulation records. It creates simple placeholder
    /// meshes only; production-quality character, vegetation and building assets are not included.
    /// </summary>
    public sealed class HumanVisualSystem : MonoBehaviour
    {
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private PlanetMeshGenerator planet;
        [SerializeField] private float humanHeight = 2.2f;
        [SerializeField] private float resourceMarkerScale = 3.5f;
        [SerializeField, Min(0.05f)] private float visualSyncIntervalSeconds = 0.12f;

        private float visualSyncElapsed;
        private readonly Dictionary<string, GameObject> humanObjects = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> resourceObjects = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> buildingObjects = new Dictionary<string, GameObject>();
        private Material sharedMaterial;
        private MaterialPropertyBlock propertyBlock;

        private void Start()
        {
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (planet == null) planet = FindFirstObjectByType<PlanetMeshGenerator>();
            bool usingScriptablePipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            Shader shader = usingScriptablePipeline
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            if (shader == null)
                shader = usingScriptablePipeline ? Shader.Find("Standard") : Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null) sharedMaterial = new Material(shader);
            propertyBlock = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (population == null || sharedMaterial == null) return;
            visualSyncElapsed += Time.unscaledDeltaTime;
            if (visualSyncElapsed < Mathf.Max(0.05f, visualSyncIntervalSeconds)) return;
            visualSyncElapsed = 0f;
            SyncHumans();
            SyncResources();
            SyncBuildings();
        }

        private void SyncHumans()
        {
            IReadOnlyList<HumanAgent> humans = population.Humans;
            var aliveIds = new HashSet<string>();
            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent human = humans[i];
                if (human == null || string.IsNullOrEmpty(human.id)) continue;
                if (human.isPlayerControlled) continue;
                aliveIds.Add(human.id);
                GameObject visual;
                if (!humanObjects.TryGetValue(human.id, out visual))
                {
                    visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    visual.name = "Human — " + human.displayName;
                    RemoveCollider(visual);
                    visual.GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
                    humanObjects.Add(human.id, visual);
                }

                visual.name = "Human — " + human.displayName;
                Vector3 normal = human.worldPosition.sqrMagnitude > 0.001f
                    ? human.worldPosition.normalized : Vector3.up;
                visual.transform.position = human.worldPosition + normal * (humanHeight * 0.5f);
                visual.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
                visual.transform.localScale = new Vector3(0.72f, humanHeight * 0.5f, 0.72f);
                propertyBlock.SetColor("_BaseColor", human.sex == BiologicalSex.Female
                    ? new Color(0.72f, 0.38f, 0.55f) : new Color(0.32f, 0.55f, 0.82f));
                propertyBlock.SetColor("_Color", human.sex == BiologicalSex.Female
                    ? new Color(0.72f, 0.38f, 0.55f) : new Color(0.32f, 0.55f, 0.82f));
                visual.GetComponent<MeshRenderer>().SetPropertyBlock(propertyBlock);
            }
            RemoveMissing(humanObjects, aliveIds);
        }

        private void SyncResources()
        {
            WorldResourceField field = population.WorldResources;
            if (field == null) return;
            IReadOnlyList<WorldResourceNode> nodes = field.Nodes;
            var activeIds = new HashSet<string>();
            for (int i = 0; i < nodes.Count; i++)
            {
                WorldResourceNode node = nodes[i];
                if (node == null || string.IsNullOrEmpty(node.id) || node.amount <= 0f) continue;
                activeIds.Add(node.id);
                GameObject visual;
                if (!resourceObjects.TryGetValue(node.id, out visual))
                {
                    visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    visual.name = "Resource — " + node.kind;
                    RemoveCollider(visual);
                    visual.GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
                    resourceObjects.Add(node.id, visual);
                }
                Vector3 surfaceNormal = node.position.sqrMagnitude > 0.001f ? node.position.normalized : Vector3.up;
                visual.transform.position = node.position + surfaceNormal * (resourceMarkerScale * 0.5f);
                visual.transform.localScale = Vector3.one * resourceMarkerScale;
                Color color = node.kind == WorldResourceKind.Food ? new Color(0.25f, 0.72f, 0.28f) :
                    node.kind == WorldResourceKind.Water ? new Color(0.18f, 0.55f, 0.92f) :
                    new Color(0.48f, 0.27f, 0.12f);
                propertyBlock.SetColor("_BaseColor", color);
                propertyBlock.SetColor("_Color", color);
                visual.GetComponent<MeshRenderer>().SetPropertyBlock(propertyBlock);
            }
            RemoveMissing(resourceObjects, activeIds);
        }

        private void SyncBuildings()
        {
            IReadOnlyList<SettlementBuilding> buildings = population.Settlement.Buildings;
            var activeIds = new HashSet<string>();
            for (int i = 0; i < buildings.Count; i++)
            {
                SettlementBuilding building = buildings[i];
                if (building == null || string.IsNullOrEmpty(building.id)) continue;
                activeIds.Add(building.id);
                GameObject visual;
                if (!buildingObjects.TryGetValue(building.id, out visual))
                {
                    visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    visual.name = "Building — " + building.kind;
                    RemoveCollider(visual);
                    visual.GetComponent<MeshRenderer>().sharedMaterial = sharedMaterial;
                    buildingObjects.Add(building.id, visual);
                }
                Vector3 fallbackNormal = population.Settlement.center.sqrMagnitude > 0.001f
                    ? population.Settlement.center.normalized : Vector3.up;
                Vector3 normal = building.position.sqrMagnitude > 0.001f
                    ? building.position.normalized : fallbackNormal;
                Vector3 legacyTangent = Vector3.Cross(fallbackNormal, Vector3.right).normalized;
                if (legacyTangent.sqrMagnitude < 0.01f)
                    legacyTangent = Vector3.Cross(fallbackNormal, Vector3.forward).normalized;
                Vector3 basePosition = building.position.sqrMagnitude > 0.001f
                    ? building.position : population.Settlement.center + legacyTangent * (i * 5f);
                visual.transform.position = basePosition + normal * 1.5f;
                visual.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
                visual.transform.localScale = building.kind == SettlementBuildingKind.Shelter
                    ? new Vector3(4f, 3f, 4f) : new Vector3(3f, 2f, 3f);
                Color color = building.kind == SettlementBuildingKind.Farm ? new Color(0.42f, 0.62f, 0.22f) :
                    building.kind == SettlementBuildingKind.Storehouse ? new Color(0.55f, 0.42f, 0.27f) :
                    new Color(0.58f, 0.48f, 0.36f);
                propertyBlock.SetColor("_BaseColor", color);
                propertyBlock.SetColor("_Color", color);
                visual.GetComponent<MeshRenderer>().SetPropertyBlock(propertyBlock);
            }
            RemoveMissing(buildingObjects, activeIds);
        }

        private static void RemoveCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private static void RemoveMissing(Dictionary<string, GameObject> objects, HashSet<string> activeIds)
        {
            var remove = new List<string>();
            foreach (KeyValuePair<string, GameObject> pair in objects)
                if (!activeIds.Contains(pair.Key)) remove.Add(pair.Key);
            for (int i = 0; i < remove.Count; i++)
            {
                Destroy(objects[remove[i]]);
                objects.Remove(remove[i]);
            }
        }

        private void OnDestroy()
        {
            DestroyVisuals(humanObjects);
            DestroyVisuals(resourceObjects);
            DestroyVisuals(buildingObjects);
            if (sharedMaterial != null) Destroy(sharedMaterial);
        }

        private static void DestroyVisuals(Dictionary<string, GameObject> objects)
        {
            foreach (KeyValuePair<string, GameObject> pair in objects)
                if (pair.Value != null) Destroy(pair.Value);
            objects.Clear();
        }
    }
}
