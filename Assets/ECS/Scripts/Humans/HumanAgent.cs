using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    public enum BiologicalSex { Male, Female }
    public enum HumanLifeStage { Infant, Child, Adolescent, Adult, Elder }
    public enum HumanActivity
    {
        Idle, SeekFood, SeekWater, Rest, Sleep, Explore, Gather, BuildShelter,
        Socialize, Flee, CareForChild, Research
    }

    [Serializable]
    public sealed class HumanGenetics
    {
        [Range(0f, 1f)] public float stature = 0.5f;
        [Range(0f, 1f)] public float strength = 0.5f;
        [Range(0f, 1f)] public float resilience = 0.5f;
        [Range(0f, 1f)] public float fertility = 0.5f;
        [Min(0)] public int generation;
    }

    [Serializable]
    public sealed class HumanNeeds
    {
        [Range(0f, 100f)] public float hunger = 15f;
        [Range(0f, 100f)] public float thirst = 10f;
        [Range(0f, 100f)] public float fatigue = 10f;
        [Range(0f, 100f)] public float safety = 90f;
        [Range(0f, 100f)] public float social = 45f;
    }

    [Serializable]
    public sealed class HumanPersonality
    {
        [Range(0f, 1f)] public float curiosity = 0.5f;
        [Range(0f, 1f)] public float sociability = 0.5f;
        [Range(0f, 1f)] public float caution = 0.5f;
        [Range(0f, 1f)] public float industriousness = 0.5f;
    }

    [Serializable]
    public sealed class HumanAgent
    {
        public string id;
        public string displayName;
        public bool isPlayerControlled;
        public List<string> knownFacts = new List<string>();
        public List<HumanSocialRelationship> relationships = new List<HumanSocialRelationship>();
        public List<HumanSocialMemory> socialMemories = new List<HumanSocialMemory>();
        public List<HumanSocialGoal> socialGoals = new List<HumanSocialGoal>();
        public BiologicalSex sex;
        public float ageYears;
        public float health = 100f;
        public Vector3 worldPosition;
        public HumanActivity currentActivity;
        public bool hasManualDestination;
        public Vector3 manualDestination;
        public string partnerId;
        public string motherId;
        public string fatherId;
        public float courtshipProgressDays;
        public float pregnancyDaysRemaining;
        public float daysSinceLastBirth = 365f;
        public HumanNeeds needs = new HumanNeeds();
        public HumanPersonality personality = new HumanPersonality();
        public HumanGenetics genetics = new HumanGenetics();

        public HumanLifeStage LifeStage
        {
            get
            {
                if (ageYears < 3f) return HumanLifeStage.Infant;
                if (ageYears < 12f) return HumanLifeStage.Child;
                if (ageYears < 18f) return HumanLifeStage.Adolescent;
                if (ageYears < 65f) return HumanLifeStage.Adult;
                return HumanLifeStage.Elder;
            }
        }

        public static HumanAgent CreateFounder(string name, BiologicalSex sex, Vector3 position, int seed)
        {
            var random = new System.Random(seed);
            return new HumanAgent
            {
                id = Guid.NewGuid().ToString("N"),
                displayName = name,
                sex = sex,
                ageYears = 20f + (float)random.NextDouble() * 10f,
                worldPosition = position,
                currentActivity = HumanActivity.Idle,
                knownFacts = new List<string> { "Clean water is essential for survival.", seed % 2 == 0 ? "Dry wood can be used to make fire." : "Some plants provide edible food." },
                needs = new HumanNeeds(),
                genetics = new HumanGenetics
                {
                    stature = (float)random.NextDouble(), strength = (float)random.NextDouble(),
                    resilience = (float)random.NextDouble(), fertility = (float)random.NextDouble(), generation = 0
                },
                personality = new HumanPersonality
                {
                    curiosity = (float)random.NextDouble(),
                    sociability = (float)random.NextDouble(),
                    caution = (float)random.NextDouble(),
                    industriousness = (float)random.NextDouble()
                }
            };
        }
    }
}