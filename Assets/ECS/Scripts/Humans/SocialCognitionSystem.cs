using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    public enum HumanSocialGoalType { BuildTrust, LearnKnowledge, Cooperate, CollaborateResearch }

    [Serializable]
    public sealed class HumanSocialRelationship
    {
        public string otherAgentId;
        [Range(-1f, 1f)] public float trust;
        [Range(0f, 1f)] public float familiarity;
        [Range(0f, 1f)] public float respect;
        public int positiveInteractions;
        public int negativeInteractions;
    }

    [Serializable]
    public sealed class HumanSocialMemory
    {
        public string otherAgentId;
        public string summary;
        public float importance;
        public double simulationDay;
    }

    [Serializable]
    public sealed class HumanSocialGoal
    {
        public HumanSocialGoalType type;
        public string description;
        [Range(0f, 1f)] public float progress;
        public bool completed;
    }

    /// <summary>
    /// Lightweight, deterministic social-cognition layer. Persists relationships,
    /// autobiographical interaction memories and social goals on each HumanAgent.
    /// This is a simulation model, not a language model or human-level consciousness.
    /// </summary>
    public sealed class SocialCognitionSystem : MonoBehaviour
    {
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField, Min(1f)] private float socialRadius = 5f;
        [SerializeField, Min(2f)] private float updateInterval = 12f;
        [SerializeField, Range(4, 64)] private int memoriesPerAgent = 32;
        private float updateTimer;

        private void Start()
        {
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (population != null)
                for (int i = 0; i < population.Humans.Count; i++) EnsureState(population.Humans[i]);
        }

        private void Update()
        {
            if (population == null) return;
            updateTimer += Time.deltaTime;
            if (updateTimer < updateInterval) return;
            updateTimer = 0f;

            IReadOnlyList<HumanAgent> humans = population.Humans;
            float radiusSquared = socialRadius * socialRadius;
            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent first = humans[i];
                if (first == null || first.health <= 0f) continue;
                EnsureState(first);
                for (int j = i + 1; j < humans.Count; j++)
                {
                    HumanAgent second = humans[j];
                    if (second == null || second.health <= 0f) continue;
                    if ((first.worldPosition - second.worldPosition).sqrMagnitude > radiusSquared) continue;
                    float sociability = (first.personality.sociability + second.personality.sociability) * 0.5f;
                    if (sociability < 0.18f) continue;
                    RecordInteraction(first, second, "Spent time together and observed one another.", 0.08f, false, CurrentDay());
                }
            }
        }

        public string ComposeDialogue(HumanAgent speaker, HumanAgent listener)
        {
            if (speaker == null || listener == null) return "I cannot speak with you right now.";
            EnsureState(speaker);
            EnsureState(listener);
            HumanSocialRelationship relationship = GetRelationship(speaker, listener.id, true);

            for (int i = 0; i < speaker.knownFacts.Count; i++)
            {
                string fact = speaker.knownFacts[i];
                if (!string.IsNullOrWhiteSpace(fact) && !listener.knownFacts.Contains(fact))
                    return "I have learned something you may not know: " + fact;
            }

            if (relationship.familiarity < 0.2f)
                return "Hello, I am " + listener.displayName + ". I am " + DescribeActivity(listener.currentActivity) + ". We have not met properly yet.";
            if (relationship.trust > 0.45f)
                return "It is good to see you again. I trust you. I have been " + DescribeActivity(listener.currentActivity) + ".";
            if (listener.needs.hunger > 70f) return "I am struggling to find enough food. Have you seen a reliable food source?";
            if (listener.needs.thirst > 70f) return "I need clean water. Do you know where we can find some?";
            return "I have been " + DescribeActivity(listener.currentActivity) + ". What we learn and build together will help this community.";
        }

        public void RecordConversation(HumanAgent first, HumanAgent second, string summary)
        {
            RecordInteraction(first, second, summary, 0.12f, false, CurrentDay());
        }

        public void RecordKnowledgeExchange(HumanAgent first, HumanAgent second, int factsTransferred)
        {
            if (factsTransferred <= 0) return;
            RecordInteraction(first, second, "Shared " + factsTransferred + " piece(s) of learned knowledge.", 0.1f, true, CurrentDay());
        }

        public void RecordResearchCollaboration(IReadOnlyList<HumanAgent> researchers, string researchId)
        {
            if (researchers == null || researchers.Count < 2) return;
            for (int i = 0; i < researchers.Count; i++)
            {
                HumanAgent first = researchers[i];
                if (first == null) continue;
                for (int j = i + 1; j < researchers.Count; j++)
                {
                    HumanAgent second = researchers[j];
                    if (second == null) continue;
                    RecordInteraction(first, second, "Collaborated on research: " + researchId, 0.2f, true, CurrentDay());
                    AdvanceGoal(first, HumanSocialGoalType.CollaborateResearch, 0.35f);
                    AdvanceGoal(second, HumanSocialGoalType.CollaborateResearch, 0.35f);
                }
            }
        }

        public void RecordCooperation(HumanAgent first, HumanAgent second, string activity)
        {
            RecordInteraction(first, second, "Worked together: " + activity, 0.18f, false, CurrentDay());
            AdvanceGoal(first, HumanSocialGoalType.Cooperate, 0.25f);
            AdvanceGoal(second, HumanSocialGoalType.Cooperate, 0.25f);
        }

        public static void EnsureState(HumanAgent human)
        {
            if (human == null) return;
            if (human.relationships == null) human.relationships = new List<HumanSocialRelationship>();
            if (human.socialMemories == null) human.socialMemories = new List<HumanSocialMemory>();
            if (human.socialGoals == null) human.socialGoals = new List<HumanSocialGoal>();
            if (human.knownFacts == null) human.knownFacts = new List<string>();
            if (human.personality == null) human.personality = new HumanPersonality();
            if (human.socialGoals.Count == 0)
            {
                human.socialGoals.Add(new HumanSocialGoal { type = HumanSocialGoalType.LearnKnowledge, description = "Learn useful knowledge from other people" });
                human.socialGoals.Add(new HumanSocialGoal { type = HumanSocialGoalType.BuildTrust, description = "Build trusting relationships" });
                human.socialGoals.Add(new HumanSocialGoal { type = HumanSocialGoalType.Cooperate, description = "Cooperate with the community" });
                human.socialGoals.Add(new HumanSocialGoal { type = HumanSocialGoalType.CollaborateResearch, description = "Collaborate on shared discoveries" });
            }
        }

        private void RecordInteraction(HumanAgent first, HumanAgent second, string summary, float gain, bool knowledge, double day)
        {
            if (first == null || second == null || first.id == second.id) return;
            EnsureState(first);
            EnsureState(second);
            UpdateRelationship(first, second.id, gain);
            UpdateRelationship(second, first.id, gain);
            AddMemory(first, second.id, summary, day);
            AddMemory(second, first.id, summary, day);
            AdvanceGoal(first, HumanSocialGoalType.BuildTrust, gain);
            AdvanceGoal(second, HumanSocialGoalType.BuildTrust, gain);
            if (knowledge)
            {
                AdvanceGoal(first, HumanSocialGoalType.LearnKnowledge, 0.25f);
                AdvanceGoal(second, HumanSocialGoalType.LearnKnowledge, 0.25f);
            }
        }

        private static void UpdateRelationship(HumanAgent owner, string otherId, float gain)
        {
            HumanSocialRelationship relationship = GetRelationship(owner, otherId, true);
            relationship.familiarity = Mathf.Clamp01(relationship.familiarity + gain * 0.5f);
            relationship.trust = Mathf.Clamp(relationship.trust + gain * 0.35f, -1f, 1f);
            relationship.respect = Mathf.Clamp01(relationship.respect + gain * 0.2f);
            relationship.positiveInteractions++;
        }

        private void AddMemory(HumanAgent owner, string otherId, string summary, double day)
        {
            for (int i = 0; i < owner.socialMemories.Count; i++)
                if (owner.socialMemories[i].otherAgentId == otherId && owner.socialMemories[i].summary == summary &&
                    Math.Abs(owner.socialMemories[i].simulationDay - day) < 0.01d)
                    return;
            owner.socialMemories.Add(new HumanSocialMemory
            {
                otherAgentId = otherId,
                summary = summary,
                importance = Mathf.Clamp01(0.35f + summary.Length * 0.002f),
                simulationDay = day
            });
            while (owner.socialMemories.Count > memoriesPerAgent)
                owner.socialMemories.RemoveAt(0);
        }

        private static HumanSocialRelationship GetRelationship(HumanAgent owner, string otherId, bool create)
        {
            for (int i = 0; i < owner.relationships.Count; i++)
                if (owner.relationships[i].otherAgentId == otherId) return owner.relationships[i];
            if (!create) return null;
            var relationship = new HumanSocialRelationship { otherAgentId = otherId };
            owner.relationships.Add(relationship);
            return relationship;
        }

        private static void AdvanceGoal(HumanAgent human, HumanSocialGoalType type, float amount)
        {
            if (human == null || human.socialGoals == null) return;
            for (int i = 0; i < human.socialGoals.Count; i++)
            {
                HumanSocialGoal goal = human.socialGoals[i];
                if (goal.type != type || goal.completed) continue;
                goal.progress = Mathf.Clamp01(goal.progress + amount);
                if (goal.progress >= 1f) goal.completed = true;
                return;
            }
        }

        private double CurrentDay()
        {
            return population != null ? population.SimulationDay : 0d;
        }

        private static string DescribeActivity(HumanActivity activity)
        {
            switch (activity)
            {
                case HumanActivity.Gather: return "gathering resources";
                case HumanActivity.Research: return "researching";
                case HumanActivity.BuildShelter: return "building shelter";
                case HumanActivity.SeekFood: return "looking for food";
                case HumanActivity.SeekWater: return "looking for water";
                case HumanActivity.Explore: return "exploring";
                case HumanActivity.Rest: case HumanActivity.Sleep: return "resting";
                default: return "working and surviving";
            }
        }
    }
}