using System;
using System.Collections.Generic;

namespace ECS.Humans
{
    public enum CivilizationEra
    {
        Primitive, Stone, Agricultural, Bronze, Iron, Medieval,
        Industrial, Modern, Advanced, Future
    }

    [Serializable]
    public sealed class TechnologyProgressRecord
    {
        public string technologyId;
        public float researchPoints;
        public bool completed;
    }

    public sealed class TechnologyDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly CivilizationEra Era;
        public readonly int MinimumPopulation;
        public readonly float ResearchCost;
        public readonly float WoodCost;
        public readonly string[] Prerequisites;

        public TechnologyDefinition(string id, string displayName, CivilizationEra era,
            int minimumPopulation, float researchCost, float woodCost, params string[] prerequisites)
        {
            Id = id; DisplayName = displayName; Era = era;
            MinimumPopulation = minimumPopulation; ResearchCost = researchCost; WoodCost = woodCost;
            Prerequisites = prerequisites ?? Array.Empty<string>();
        }
    }

    /// <summary>
    /// Serializable, evidence-gated technology progression. Research is advanced by assigned
    /// settlers in the simulation loop; elapsed time alone never unlocks an era.
    /// </summary>
    [Serializable]
    public sealed class TechnologyProgression
    {
        private static readonly TechnologyDefinition[] Catalog = BuildCatalog();
        public string activeResearchId;
        public CivilizationEra currentEra = CivilizationEra.Primitive;
        public List<TechnologyProgressRecord> progressRecords = new List<TechnologyProgressRecord>();

        public string ActiveResearchId => activeResearchId;
        public CivilizationEra CurrentEra => currentEra;
        public IReadOnlyList<TechnologyProgressRecord> Records { get { EnsureRecords(); return progressRecords; } }

        public bool IsCompleted(string id)
        {
            TechnologyProgressRecord record = FindRecord(id);
            return record != null && record.completed;
        }

        public bool TryBeginResearch(string id, int population, HumanResourcePool resources, out string reason)
        {
            reason = string.Empty;
            if (!string.IsNullOrEmpty(activeResearchId))
            {
                reason = "Another technology is already being researched.";
                return false;
            }

            TechnologyDefinition definition = FindDefinition(id);
            if (definition == null) { reason = "Unknown technology."; return false; }
            if (IsCompleted(id)) { reason = "Technology is already completed."; return false; }
            if (population < definition.MinimumPopulation)
            {
                reason = "Population requirement has not been met.";
                return false;
            }
            for (int i = 0; i < definition.Prerequisites.Length; i++)
            {
                if (!IsCompleted(definition.Prerequisites[i]))
                {
                    reason = "A prerequisite technology is missing: " + definition.Prerequisites[i];
                    return false;
                }
            }
            if (resources == null || resources.wood < definition.WoodCost)
            {
                reason = "Insufficient stored wood.";
                return false;
            }

            resources.wood -= definition.WoodCost;
            EnsureRecords();
            progressRecords.Add(new TechnologyProgressRecord { technologyId = id });
            activeResearchId = id;
            return true;
        }

        public bool TryBeginNextAvailable(int population, HumanResourcePool resources, out string reason)
        {
            reason = "No technology currently meets its population, prerequisite and material requirements.";
            if (!string.IsNullOrEmpty(activeResearchId)) return false;
            for (int i = 0; i < Catalog.Length; i++)
            {
                TechnologyDefinition definition = Catalog[i];
                if (IsCompleted(definition.Id)) continue;
                if (TryBeginResearch(definition.Id, population, resources, out reason)) return true;
            }
            return false;
        }

        public float GetNextResearchWoodRequirement(int population)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                TechnologyDefinition definition = Catalog[i];
                if (IsCompleted(definition.Id) || population < definition.MinimumPopulation) continue;
                bool prerequisitesMet = true;
                for (int p = 0; p < definition.Prerequisites.Length; p++)
                    if (!IsCompleted(definition.Prerequisites[p])) { prerequisitesMet = false; break; }
                if (prerequisitesMet) return definition.WoodCost;
            }
            return -1f;
        }
        public bool AddResearchPoints(float points)
        {
            if (string.IsNullOrEmpty(activeResearchId) || float.IsNaN(points) ||
                float.IsInfinity(points) || points <= 0f) return false;

            TechnologyProgressRecord record = FindRecord(activeResearchId);
            TechnologyDefinition definition = FindDefinition(activeResearchId);
            if (record == null || definition == null) return false;
            record.researchPoints = Math.Min(definition.ResearchCost, record.researchPoints + points);
            if (record.researchPoints >= definition.ResearchCost)
            {
                record.completed = true;
                if ((int)definition.Era > (int)currentEra) currentEra = definition.Era;
                activeResearchId = null;
            }
            return true;
        }

        public float GetResearchProgress(string id)
        {
            TechnologyProgressRecord record = FindRecord(id);
            TechnologyDefinition definition = FindDefinition(id);
            if (record == null || definition == null) return 0f;
            return definition.ResearchCost <= 0f ? 1f :
                Math.Max(0f, Math.Min(1f, record.researchPoints / definition.ResearchCost));
        }

        public static TechnologyDefinition FindDefinition(string id)
        {
            for (int i = 0; i < Catalog.Length; i++)
                if (Catalog[i].Id == id) return Catalog[i];
            return null;
        }

        private TechnologyProgressRecord FindRecord(string id)
        {
            EnsureRecords();
            for (int i = 0; i < progressRecords.Count; i++)
                if (progressRecords[i] != null && progressRecords[i].technologyId == id)
                    return progressRecords[i];
            return null;
        }

        private void EnsureRecords()
        {
            if (progressRecords == null) progressRecords = new List<TechnologyProgressRecord>();
        }

        private static TechnologyDefinition[] BuildCatalog()
        {
            return new[]
            {
                new TechnologyDefinition("stone_tools", "Stone tools", CivilizationEra.Stone, 2, 10f, 0f),
                new TechnologyDefinition("controlled_fire", "Controlled fire", CivilizationEra.Stone, 2, 18f, 2f, "stone_tools"),
                new TechnologyDefinition("basic_shelter", "Basic shelter", CivilizationEra.Stone, 2, 14f, 8f, "stone_tools"),
                new TechnologyDefinition("cultivation", "Plant cultivation", CivilizationEra.Agricultural, 8, 45f, 12f, "controlled_fire", "basic_shelter"),
                new TechnologyDefinition("pottery", "Pottery", CivilizationEra.Agricultural, 6, 32f, 6f, "controlled_fire"),
                new TechnologyDefinition("bronze_working", "Bronze working", CivilizationEra.Bronze, 20, 90f, 25f, "cultivation", "pottery"),
                new TechnologyDefinition("iron_working", "Iron working", CivilizationEra.Iron, 35, 150f, 40f, "bronze_working")
            };
        }
    }
}
