using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ECS.Humans;

namespace ECS.Tests
{
    public sealed class HumanFamilySimulationTests
    {
        private static HumanAgent Adult(string id, BiologicalSex sex)
        {
            return new HumanAgent
            {
                id = id,
                displayName = id,
                sex = sex,
                ageYears = 25f,
                health = 100f,
                worldPosition = Vector3.zero,
                needs = new HumanNeeds { hunger = 10f, thirst = 10f },
                personality = new HumanPersonality()
            };
        }

        [Test]
        public void CoLocatedEligibleAdultsFormPairAfterCourtshipPeriod()
        {
            var female = Adult("mother", BiologicalSex.Female);
            var male = Adult("father", BiologicalSex.Male);
            var humans = new List<HumanAgent> { female, male };

            int births = new HumanFamilySimulation().Advance(humans, 30f, 30);

            Assert.AreEqual(0, births);
            Assert.AreEqual(male.id, female.partnerId);
            Assert.AreEqual(female.id, male.partnerId);
        }

        [Test]
        public void CompletedPregnancyAddsChildWithParentReferences()
        {
            var female = Adult("mother", BiologicalSex.Female);
            var male = Adult("father", BiologicalSex.Male);
            female.partnerId = male.id;
            male.partnerId = female.id;
            female.pregnancyDaysRemaining = 1f;
            var humans = new List<HumanAgent> { female, male };

            int births = new HumanFamilySimulation().Advance(humans, 1f, 500);

            Assert.AreEqual(1, births);
            Assert.AreEqual(3, humans.Count);
            Assert.AreEqual(female.id, humans[2].motherId);
            Assert.AreEqual(male.id, humans[2].fatherId);
            Assert.AreEqual(0f, humans[2].ageYears);
            Assert.AreEqual(0f, female.daysSinceLastBirth);
        }
    }
}