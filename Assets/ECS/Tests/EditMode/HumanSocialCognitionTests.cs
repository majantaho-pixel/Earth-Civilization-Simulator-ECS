using NUnit.Framework;
using UnityEngine;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class HumanSocialCognitionTests
    {
        [Test]
        public void EnsureStateCreatesSocialCollectionsAndInitialGoals()
        {
            var human = HumanAgent.CreateFounder("A", BiologicalSex.Male, Vector3.zero, 11);
            human.relationships = null;
            human.socialMemories = null;
            human.socialGoals = null;

            SocialCognitionSystem.EnsureState(human);

            Assert.NotNull(human.relationships);
            Assert.NotNull(human.socialMemories);
            Assert.NotNull(human.socialGoals);
            Assert.AreEqual(4, human.socialGoals.Count);
        }

        [Test]
        public void ConversationCreatesReciprocalRelationshipAndMemory()
        {
            var first = HumanAgent.CreateFounder("A", BiologicalSex.Male, Vector3.zero, 11);
            var second = HumanAgent.CreateFounder("B", BiologicalSex.Female, Vector3.one, 12);
            var host = new GameObject("Social Cognition Test");
            try
            {
                var social = host.AddComponent<SocialCognitionSystem>();
                social.RecordConversation(first, second, "Discussed food and shelter.");

                Assert.AreEqual(1, first.relationships.Count);
                Assert.AreEqual(second.id, first.relationships[0].otherAgentId);
                Assert.Greater(first.relationships[0].trust, 0f);
                Assert.AreEqual(1, first.socialMemories.Count);
                Assert.AreEqual(1, second.socialMemories.Count);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }


        [Test]
        public void SharedResearchCreatesCollaborationMemoryAndAdvancesGoal()
        {
            var first = HumanAgent.CreateFounder("A", BiologicalSex.Male, Vector3.zero, 11);
            var second = HumanAgent.CreateFounder("B", BiologicalSex.Female, Vector3.one, 12);
            var host = new GameObject("Research Collaboration Test");
            try
            {
                host.AddComponent<SocialCognitionSystem>().RecordResearchCollaboration(
                    new System.Collections.Generic.List<HumanAgent> { first, second }, "fire-making");

                Assert.AreEqual(1, first.socialMemories.Count);
                Assert.AreEqual(1, second.socialMemories.Count);
                Assert.AreEqual(HumanSocialGoalType.CollaborateResearch, first.socialGoals[3].type);
                Assert.Greater(first.socialGoals[3].progress, 0f);
                Assert.Greater(second.socialGoals[3].progress, 0f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void SocialStateSurvivesJsonSerialization()
        {
            var first = HumanAgent.CreateFounder("A", BiologicalSex.Male, Vector3.zero, 11);
            var second = HumanAgent.CreateFounder("B", BiologicalSex.Female, Vector3.one, 12);
            var host = new GameObject("Social Cognition Persistence Test");
            try
            {
                host.AddComponent<SocialCognitionSystem>().RecordConversation(first, second, "Shared a plan.");
                string json = JsonUtility.ToJson(first);
                HumanAgent restored = JsonUtility.FromJson<HumanAgent>(json);

                Assert.AreEqual(first.relationships.Count, restored.relationships.Count);
                Assert.AreEqual(first.socialMemories.Count, restored.socialMemories.Count);
                Assert.AreEqual(first.socialGoals.Count, restored.socialGoals.Count);
                Assert.AreEqual(first.relationships[0].otherAgentId, restored.relationships[0].otherAgentId);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}