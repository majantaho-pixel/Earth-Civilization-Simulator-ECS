using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    public enum WorldResourceKind { Food, Water, Wood }

    [Serializable]
    public sealed class WorldResourceNode
    {
        public string id;
        public WorldResourceKind kind;
        public Vector3 position;
        [Min(0f)] public float amount = 100f;
        [Min(0f)] public float capacity = 100f;
        [Min(0f)] public float regenerationPerGameHour;
        [Min(0.01f)] public float harvestPerGameHour = 10f;
        [Min(0.01f)] public float interactionRadius = 2f;

        public float Regenerate(float gameHours)
        {
            if (!ValidDuration(gameHours)) throw new ArgumentOutOfRangeException(nameof(gameHours));
            float before = amount;
            amount = Mathf.Clamp(amount + regenerationPerGameHour * gameHours, 0f, capacity);
            return amount - before;
        }

        public float Harvest(float requested)
        {
            if (float.IsNaN(requested) || float.IsInfinity(requested) || requested < 0f)
                throw new ArgumentOutOfRangeException(nameof(requested));
            float taken = Mathf.Min(amount, requested);
            amount -= taken;
            return taken;
        }

        private static bool ValidDuration(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }

    [Serializable]
    public sealed class WorldResourceField
    {
        [SerializeField] private List<WorldResourceNode> nodes = new List<WorldResourceNode>();
        public IReadOnlyList<WorldResourceNode> Nodes { get { EnsureNodes(); return nodes; } }

        public WorldResourceField() { }

        public WorldResourceField(List<WorldResourceNode> initialNodes)
        {
            nodes = initialNodes ?? new List<WorldResourceNode>();
        }

        public void Add(WorldResourceNode node)
        {
            EnsureNodes();
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (string.IsNullOrWhiteSpace(node.id)) throw new ArgumentException("Resource node ID is required.");
            if (nodes.Exists(existing => existing.id == node.id))
                throw new InvalidOperationException("Duplicate resource node ID: " + node.id);
            nodes.Add(node);
        }

        public WorldResourceNode FindNearest(WorldResourceKind kind, Vector3 position, float maxDistance)
        {
            EnsureNodes();
            if (float.IsNaN(maxDistance) || float.IsInfinity(maxDistance) || maxDistance < 0f)
                throw new ArgumentOutOfRangeException(nameof(maxDistance));
            WorldResourceNode best = null;
            float bestDistance = maxDistance;
            for (int i = 0; i < nodes.Count; i++)
            {
                WorldResourceNode node = nodes[i];
                if (node == null || node.kind != kind || node.amount <= 0f) continue;
                float distance = Vector3.Distance(position, node.position);
                if (distance <= bestDistance)
                {
                    best = node;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public void Regenerate(float gameHours)
        {
            EnsureNodes();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null) nodes[i].Regenerate(gameHours);
        }

        private void EnsureNodes()
        {
            if (nodes == null) nodes = new List<WorldResourceNode>();
        }

        public static WorldResourceField CreateStarterField()
        {
            return CreateStarterField(new Vector3(0f, 1000f, 0f));
        }

        public static WorldResourceField CreateStarterField(Vector3 surfaceOrigin)
        {
            return new WorldResourceField(new List<WorldResourceNode>
            {
                new WorldResourceNode { id = "starter_food_patch", kind = WorldResourceKind.Food,
                    position = surfaceOrigin + new Vector3(8f, 0f, 3f), amount = 80f, capacity = 120f,
                    regenerationPerGameHour = 0.08f, harvestPerGameHour = 12f },
                new WorldResourceNode { id = "starter_water_source", kind = WorldResourceKind.Water,
                    position = surfaceOrigin + new Vector3(-7f, 0f, 4f), amount = 100f, capacity = 150f,
                    regenerationPerGameHour = 0.12f, harvestPerGameHour = 18f },
                new WorldResourceNode { id = "starter_woodland", kind = WorldResourceKind.Wood,
                    position = surfaceOrigin + new Vector3(3f, 0f, -10f), amount = 160f, capacity = 220f,
                    regenerationPerGameHour = 0.025f, harvestPerGameHour = 8f }
            });
        }
    }

    /// <summary>Moves agents towards nearby finite resource nodes and transfers harvested stock to camp storage.</summary>
    public sealed class HumanWorldActionExecutor
    {
        public float MovementUnitsPerGameHour { get; set; } = 6f;
        public float SearchRadius { get; set; } = 250f;

        public void Execute(HumanAgent human, WorldResourceField field,
            HumanResourcePool camp, float gameHours)
        {
            if (human == null) throw new ArgumentNullException(nameof(human));
            if (field == null) throw new ArgumentNullException(nameof(field));
            if (camp == null) throw new ArgumentNullException(nameof(camp));
            if (float.IsNaN(gameHours) || float.IsInfinity(gameHours) || gameHours < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameHours));

            WorldResourceKind kind;
            switch (human.currentActivity)
            {
                case HumanActivity.SeekFood: kind = WorldResourceKind.Food; break;
                case HumanActivity.SeekWater: kind = WorldResourceKind.Water; break;
                case HumanActivity.Gather: kind = WorldResourceKind.Wood; break;
                default: return;
            }

            WorldResourceNode node = field.FindNearest(kind, human.worldPosition, SearchRadius);
            if (node == null) return;

            float distance = Vector3.Distance(human.worldPosition, node.position);
            if (distance > node.interactionRadius)
            {
                float travel = Mathf.Max(0f, MovementUnitsPerGameHour) * gameHours;
                Vector3 from = human.worldPosition;
                Vector3 to = node.position;
                if (from.sqrMagnitude > 0.001f && to.sqrMagnitude > 0.001f)
                {
                    float radius = Mathf.Max(1f, (from.magnitude + to.magnitude) * 0.5f);
                    float arcDistance = Vector3.Angle(from, to) * Mathf.Deg2Rad * radius;
                    float fraction = arcDistance <= 0.001f ? 1f : Mathf.Clamp01(travel / arcDistance);
                    human.worldPosition = Vector3.Slerp(from, to, fraction);
                }
                else
                {
                    // Keep deterministic behaviour for test/editor agents not yet placed on a sphere.
                    human.worldPosition = Vector3.MoveTowards(from, to, travel);
                }
                return;
            }

            float requested = node.harvestPerGameHour * gameHours *
                (0.5f + Mathf.Clamp01(human.personality.industriousness));
            float harvested = node.Harvest(requested);
            switch (kind)
            {
                case WorldResourceKind.Food:
                    float foodRoom = Mathf.Max(0f, camp.foodCapacity - camp.food);
                    camp.food += Mathf.Min(foodRoom, harvested);
                    break;
                case WorldResourceKind.Water:
                    float waterRoom = Mathf.Max(0f, camp.waterCapacity - camp.water);
                    camp.water += Mathf.Min(waterRoom, harvested);
                    break;
                case WorldResourceKind.Wood:
                    camp.wood += harvested;
                    break;
            }
        }
    }
}
