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
            Id = id;
            DisplayName = displayName;
            Era = era;
            MinimumPopulation = minimumPopulation;
            ResearchCost = researchCost;
            WoodCost = woodCost;
            Prerequisites = prerequisites ?? Array.Empty<string>();
        }
    }

    /// <summary>
    /// Evidence-gated technology progression. It never advances an era merely because
    /// time passed: prerequisites, population, material costs and research points are required.
    /// Research points must be supplied by actual gameplay systems or explicit test input.
    /// </summary>
    public sealed class TechnologyProgression
    {
        private readonly Dictionary<string, TechnologyDefinition> definitions;
        private readonly Dictionary<string, TechnologyProgressRecord> progress =
            new Dictionary<string, TechnologyProgressRecord>(StringComparer.Ordinal);

        public string ActiveResearchId { get; private set; }
        public CivilizationEra CurrentEra { get; private set; } = CivilizationEra.Primitive;
        public IReadOnlyCollection<TechnologyProgressRecord> Records => progress.Values;

        public TechnologyProgression()
        {
            definitions = BuildCatalog();
        }

        public bool IsCompleted(string id)
        {
            TechnologyProgressRecord record;
            return progress.TryGetValue(id, out record) && record.completed;
        }

        public bool TryBeginResearch(string id, int population, HumanResourcePool resources, out string reason)
        {
            reason = string.Empty;
            if (!string.IsNullOrEmpty(ActiveResearchId))
            {
                reason = "Another technology is already being researched.";
                return false;
            }
            TechnologyDefinition definition;
            if (!definitions.TryGetValue(id, out definition))
            {
                reason = "Unknown technology.";
                return false;
            }
            if (IsCompleted(id))
            {
                reason = "Technology is already completed.";
                return false;
            }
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
            progress[id] = new TechnologyProgressRecord { technologyId = id };
            ActiveResearchId = id;
            return true;
        }

        public bool AddResearchPoints(float points)
        {
            if (string.IsNullOrEmpty(ActiveResearchId) || float.IsNaN(points) ||
                float.IsInfinity(points) || points <= 0f)
                return false;

            TechnologyProgressRecord record = progress[ActiveResearchId];
            TechnologyDefinition definition = definitions[ActiveResearchId];
            record.researchPoints = Math.Min(definition.ResearchCost, record.researchPoints + points);
            if (record.researchPoints >= definition.ResearchCost)
            {
                record.completed = true;
                if ((int)definition.Era > (int)CurrentEra) CurrentEra = definition.Era;
                ActiveResearchId = null;
            }
            return true;
        }

        public float GetResearchProgress(string id)
        {
            TechnologyProgressRecord record;
            TechnologyDefinition definition;
            if (!progress.TryGetValue(id, out record) || !definitions.TryGetValue(id, out definition))
                return 0f;
            return definition.ResearchCost <= 0f ? 1f :
                Math.Max(0f, Math.Min(1f, record.researchPoints / definition.ResearchCost));
        }

        private static Dictionary<string, TechnologyDefinition> BuildCatalog()
        {
            var catalog = new Dictionary<string, TechnologyDefinition>(StringComparer.Ordinal);
            Add(catalog, new TechnologyDefinition("stone_tools", "Stone tools", CivilizationEra.Stone, 2, 10f, 0f));
            Add(catalog, new TechnologyDefinition("controlled_fire", "Controlled fire", CivilizationEra.Stone, 2, 18f, 2f, "stone_tools"));
            Add(catalog, new TechnologyDefinition("basic_shelter", "Basic shelter", CivilizationEra.Stone, 2, 14f, 8f, "stone_tools"));
            Add(catalog, new TechnologyDefinition("cultivation", "Plant cultivation", CivilizationEra.Agricultural, 8, 45f, 12f, "controlled_fire", "basic_shelter"));
            Add(catalog, new TechnologyDefinition("pottery", "Pottery", CivilizationEra.Agricultural, 6, 32f, 6f, "controlled_fire"));
            Add(catalog, new TechnologyDefinition("bronze_working", "Bronze working", CivilizationEra.Bronze, 20, 90f, 25f, "cultivation", "pottery"));
            Add(catalog, new TechnologyDefinition("iron_working", "Iron working", CivilizationEra.Iron, 35, 150f, 40f, "bronze_working"));
            return catalog;
        }

        private static void Add(Dictionary<string, TechnologyDefinition> catalog, TechnologyDefinition definition)
        {
            catalog.Add(definition.Id, definition);
        }
    }
}
