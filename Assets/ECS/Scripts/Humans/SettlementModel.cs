using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    public enum SettlementBuildingKind { Shelter, Storehouse, Farm, Workshop }

    [Serializable]
    public sealed class SettlementBuilding
    {
        public string id;
        public SettlementBuildingKind kind;
        public int level = 1;
        public float durability = 100f;
        public Vector3 position;
    }

    [Serializable]
    public sealed class SettlementConstructionProject
    {
        public SettlementBuildingKind kind;
        public float workRemaining;
        public float totalWork;
        public Vector3 requestedPosition;
        public bool hasRequestedPosition;
    }

    /// <summary>
    /// Deterministic settlement construction and basic production model.
    /// Material costs are paid when a project is commissioned; labour advances it over simulation time.
    /// </summary>
    [Serializable]
    public sealed class SettlementModel
    {
        public string settlementId = Guid.NewGuid().ToString("N");
        public string displayName = "First Settlement";
        public Vector3 center;
        public List<SettlementBuilding> buildings = new List<SettlementBuilding>();
        public SettlementConstructionProject activeProject;
        public IReadOnlyList<SettlementBuilding> Buildings { get { EnsureBuildings(); return buildings; } }

        public int BuildingCount(SettlementBuildingKind kind)
        {
            EnsureBuildings();
            int count = 0;
            for (int i = 0; i < buildings.Count; i++)
                if (buildings[i] != null && buildings[i].kind == kind) count++;
            return count;
        }

        public int HousingCapacity => 2 + BuildingCount(SettlementBuildingKind.Shelter) * 4;
        public float FoodProductionPerGameHour => BuildingCount(SettlementBuildingKind.Farm) * 0.35f;
        public float StorageCapacityBonus => BuildingCount(SettlementBuildingKind.Storehouse) * 100f;

        public bool QueueConstruction(SettlementBuildingKind kind, int population,
            HumanResourcePool resources, out string reason)
        {
            reason = string.Empty;
            if (resources == null)
            {
                reason = "Resource storage is unavailable.";
                return false;
            }
            if (activeProject != null)
            {
                reason = "Another construction project is already active.";
                return false;
            }
            if (population < 2)
            {
                reason = "At least two settlers are required.";
                return false;
            }

            float woodCost;
            float workRequired;
            GetRecipe(kind, out woodCost, out workRequired);
            if (resources.wood < woodCost)
            {
                reason = "Insufficient wood for this building.";
                return false;
            }

            resources.wood -= woodCost;
            activeProject = new SettlementConstructionProject
            {
                kind = kind,
                totalWork = workRequired,
                workRemaining = workRequired
            };
            return true;
        }

        public bool QueueConstructionAt(SettlementBuildingKind kind, int population,
            HumanResourcePool resources, Vector3 candidate, Vector3 surfaceNormal, bool isWater,
            out string reason)
        {
            reason = string.Empty;
            if (resources == null) { reason = "Resource storage is unavailable."; return false; }
            if (activeProject != null) { reason = "Another construction project is already active."; return false; }
            if (population < 2) { reason = "At least two settlers are required."; return false; }
            if (!IsFinite(candidate) || !IsFinite(surfaceNormal))
            {
                reason = "The selected placement point is invalid.";
                return false;
            }
            if (center.sqrMagnitude <= 0.001f) center = Vector3.up * 1000f;
            EnsureBuildings();

            var occupied = new List<Vector3>();
            for (int i = 0; i < buildings.Count; i++)
                if (buildings[i] != null && buildings[i].position.sqrMagnitude > 0.001f)
                    occupied.Add(buildings[i].position);
            PlacementFailure failure = BuildingPlacementValidator.Validate(
                candidate, surfaceNormal, occupied, 8f, 30f, 60f, center, isWater);
            if (failure != PlacementFailure.None)
            {
                reason = "Building placement rejected: " + failure + ".";
                return false;
            }

            float woodCost;
            float workRequired;
            GetRecipe(kind, out woodCost, out workRequired);
            if (resources.wood < woodCost)
            {
                reason = "Insufficient wood for this building.";
                return false;
            }

            resources.wood -= woodCost;
            activeProject = new SettlementConstructionProject
            {
                kind = kind,
                totalWork = workRequired,
                workRemaining = workRequired,
                requestedPosition = candidate,
                hasRequestedPosition = true
            };
            return true;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public float GetRecommendedWoodRequirement(int population)
        {
            if (BuildingCount(SettlementBuildingKind.Shelter) == 0) return 12f;
            if (population >= 4 && BuildingCount(SettlementBuildingKind.Farm) == 0) return 15f;
            if (population >= 6 && BuildingCount(SettlementBuildingKind.Storehouse) == 0) return 20f;
            return -1f;
        }
        public bool TryStartRecommendedProject(int population, HumanResourcePool resources, out string reason)
        {
            if (BuildingCount(SettlementBuildingKind.Shelter) == 0)
                return QueueConstruction(SettlementBuildingKind.Shelter, population, resources, out reason);
            if (population >= 4 && BuildingCount(SettlementBuildingKind.Farm) == 0)
                return QueueConstruction(SettlementBuildingKind.Farm, population, resources, out reason);
            if (population >= 6 && BuildingCount(SettlementBuildingKind.Storehouse) == 0)
                return QueueConstruction(SettlementBuildingKind.Storehouse, population, resources, out reason);
            reason = "No recommended building is currently unlocked.";
            return false;
        }
        public bool AdvanceConstruction(float gameHours, int workers)
        {
            if (float.IsNaN(gameHours) || float.IsInfinity(gameHours) || gameHours < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameHours));
            if (workers < 0) throw new ArgumentOutOfRangeException(nameof(workers));
            if (activeProject == null || workers == 0 || gameHours == 0f) return false;

            activeProject.workRemaining = Mathf.Max(0f,
                activeProject.workRemaining - workers * gameHours);
            if (activeProject.workRemaining > 0f) return false;

            EnsureBuildings();
            Vector3 buildingPosition;
            if (activeProject.hasRequestedPosition)
                buildingPosition = activeProject.requestedPosition;
            else if (!TryFindBuildingPosition(out buildingPosition))
                return false;

            buildings.Add(new SettlementBuilding
            {
                id = Guid.NewGuid().ToString("N"),
                kind = activeProject.kind,
                level = 1,
                durability = 100f,
                position = buildingPosition
            });
            activeProject = null;
            return true;
        }

        public void Produce(float gameHours, HumanResourcePool resources)
        {
            if (float.IsNaN(gameHours) || float.IsInfinity(gameHours) || gameHours < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameHours));
            if (resources == null) throw new ArgumentNullException(nameof(resources));

            resources.foodCapacity = 100f + StorageCapacityBonus;
            resources.food = Mathf.Clamp(resources.food + FoodProductionPerGameHour * gameHours, 0f, resources.foodCapacity);
        }

        private bool TryFindBuildingPosition(out Vector3 position)
        {
            EnsureBuildings();
            if (center.sqrMagnitude <= 0.001f) center = Vector3.up * 1000f;
            Vector3 normal = center.normalized;
            float radius = Mathf.Max(10f, center.magnitude);
            Vector3 tangent = Vector3.Cross(normal, Vector3.right).normalized;
            if (tangent.sqrMagnitude < 0.01f)
                tangent = Vector3.Cross(normal, Vector3.forward).normalized;

            var occupied = new List<Vector3>();
            for (int i = 0; i < buildings.Count; i++)
            {
                SettlementBuilding existing = buildings[i];
                if (existing == null) continue;
                if (existing.position.sqrMagnitude <= 0.001f)
                {
                    // Migrate legacy buildings that predate persisted surface positions.
                    Vector3 legacyTangent = Quaternion.AngleAxis(i * 8f, normal) * tangent;
                    existing.position = (normal + legacyTangent * (i * 5f / radius)).normalized * radius;
                }
                occupied.Add(existing.position);
            }

            for (int attempt = 0; attempt < 64; attempt++)
            {
                int ring = attempt / 8 + 1;
                int sector = attempt % 8;
                float offset = ring * 14f;
                Vector3 direction = Quaternion.AngleAxis(sector * 45f + ring * 22.5f, normal) * tangent;
                Vector3 candidate = (normal + direction * (offset / radius)).normalized * radius;
                PlacementFailure failure = BuildingPlacementValidator.Validate(
                    candidate, candidate.normalized, occupied, 8f, 30f, 60f, center, false);
                if (failure == PlacementFailure.None)
                {
                    position = candidate;
                    return true;
                }
            }

            position = Vector3.zero;
            return false;
        }

        private void EnsureBuildings()
        {
            if (buildings == null) buildings = new List<SettlementBuilding>();
        }

        private static void GetRecipe(SettlementBuildingKind kind, out float wood, out float work)
        {
            switch (kind)
            {
                case SettlementBuildingKind.Shelter: wood = 12f; work = 8f; return;
                case SettlementBuildingKind.Storehouse: wood = 20f; work = 14f; return;
                case SettlementBuildingKind.Farm: wood = 15f; work = 16f; return;
                case SettlementBuildingKind.Workshop: wood = 25f; work = 22f; return;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
