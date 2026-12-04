using NUnit.Framework;
using UnityEngine;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class HumanKnowledgeExchangeTests
    {
        [Test]
        public void KnowledgeExchangeIsBidirectionalAndAvoidsDuplicates()
        {
            var first = new HumanAgent { knownFacts = new System.Collections.Generic.List<string> { "Fire can cook food." } };
            var second = new HumanAgent { knownFacts = new System.Collections.Generic.List<string> { "Stone can be shaped into tools." } };
            var host = new GameObject("Knowledge Exchange Test");
            try
            {
                var system = host.AddComponent<HumanConversationSystem>();
                int transferred = system.ExchangeKnowledge(first, second);
                Assert.AreEqual(2, transferred);
                Assert.Contains("Stone can be shaped into tools.", first.knownFacts);
                Assert.Contains("Fire can cook food.", second.knownFacts);
                Assert.AreEqual(0, system.ExchangeKnowledge(first, second));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void PlayerControlledIdentityAndKnowledgeAreSerializableFields()
        {
            var player = new HumanAgent { isPlayerControlled = true };
            player.knownFacts.Add("The player joined the civilization.");
            string json = JsonUtility.ToJson(player);
            HumanAgent restored = JsonUtility.FromJson<HumanAgent>(json);
            Assert.IsTrue(restored.isPlayerControlled);
            Assert.Contains("The player joined the civilization.", restored.knownFacts);
        }
    }
}