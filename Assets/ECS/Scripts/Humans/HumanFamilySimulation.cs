using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    /// <summary>
    /// Abstract first-generation family model. Pairing and conception are gameplay rules,
    /// not a biological or sociological prediction.
    /// </summary>
    public sealed class HumanFamilySimulation
    {
        private const float PairBondDaysRequired = 30f;
        private const float PregnancyDurationDays = 270f;
        private const float BirthCooldownDays = 365f;
        private const float DailyConceptionChance = 0.0008f;
        private const float CampRadius = 12f;

        public int Advance(IList<HumanAgent> humans, float gameDays, long tick)
        {
            if (humans == null) throw new ArgumentNullException(nameof(humans));
            if (float.IsNaN(gameDays) || float.IsInfinity(gameDays) || gameDays < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameDays));

            var births = new List<HumanAgent>();

            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent female = humans[i];
                if (female.sex != BiologicalSex.Female || female.ageYears < 18f) continue;

                female.daysSinceLastBirth += gameDays;
                if (female.pregnancyDaysRemaining > 0f)
                {
                    female.pregnancyDaysRemaining = Mathf.Max(0f, female.pregnancyDaysRemaining - gameDays);
                    if (female.pregnancyDaysRemaining <= 0f)
                    {
                        HumanAgent newborn = CreateNewborn(female, FindById(humans, female.partnerId), tick, humans.Count + births.Count);
                        births.Add(newborn);
                        female.daysSinceLastBirth = 0f;
                    }
                }
            }

            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent first = humans[i];
                if (first.health <= 0f || !IsAdult(first) || !string.IsNullOrEmpty(first.partnerId)) continue;

                for (int j = i + 1; j < humans.Count; j++)
                {
                    HumanAgent second = humans[j];
                    if (second.health <= 0f || !IsAdult(second) || !string.IsNullOrEmpty(second.partnerId)) continue;
                    if (first.sex == second.sex || Vector3.Distance(first.worldPosition, second.worldPosition) > CampRadius) continue;

                    HumanAgent female = first.sex == BiologicalSex.Female ? first : second;
                    HumanAgent male = first.sex == BiologicalSex.Male ? first : second;
                    if (female.ageYears > 45f || male.ageYears > 65f) continue;
                    female.courtshipProgressDays += gameDays;

                    if (female.courtshipProgressDays >= PairBondDaysRequired)
                    {
                        female.partnerId = male.id;
                        male.partnerId = female.id;
                        female.courtshipProgressDays = 0f;
                    }
                    break;
                }
            }

            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent female = humans[i];
                if (female.sex != BiologicalSex.Female || female.ageYears < 18f || female.ageYears > 45f) continue;
                if (female.health < 60f || female.pregnancyDaysRemaining > 0f || female.daysSinceLastBirth < BirthCooldownDays) continue;

                HumanAgent partner = FindById(humans, female.partnerId);
                if (partner == null || partner.sex != BiologicalSex.Male || partner.health < 60f || partner.ageYears > 65f) continue;
                if (female.needs.hunger > 60f || female.needs.thirst > 60f || partner.needs.hunger > 60f || partner.needs.thirst > 60f) continue;

                var random = new System.Random(unchecked((int)(tick * 397L + StableHash(female.id))));
                if (random.NextDouble() < DailyConceptionChance * gameDays)
                    female.pregnancyDaysRemaining = PregnancyDurationDays;
            }

            for (int i = 0; i < births.Count; i++)
                humans.Add(births[i]);

            return births.Count;
        }

        private static bool IsAdult(HumanAgent human)
        {
            return human.ageYears >= 18f && human.ageYears < 66f;
        }

        private static HumanAgent FindById(IList<HumanAgent> humans, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < humans.Count; i++)
                if (humans[i].id == id) return humans[i];
            return null;
        }

        private static HumanAgent CreateNewborn(HumanAgent mother, HumanAgent father, long tick, int birthIndex)
        {
            int seed = unchecked((int)(tick * 31L + StableHash(mother.id) + birthIndex));
            var random = new System.Random(seed);
            HumanGenetics motherGenes = mother.genetics ?? new HumanGenetics();
            HumanGenetics fatherGenes = father != null ? (father.genetics ?? new HumanGenetics()) : motherGenes;
            return new HumanAgent
            {
                id = Guid.NewGuid().ToString("N"),
                displayName = "Child " + (birthIndex + 1).ToString("000"),
                sex = random.Next(0, 2) == 0 ? BiologicalSex.Female : BiologicalSex.Male,
                ageYears = 0f,
                health = 100f,
                worldPosition = mother.worldPosition,
                currentActivity = HumanActivity.CareForChild,
                motherId = mother.id,
                fatherId = father != null ? father.id : string.Empty,
                needs = new HumanNeeds(),
                genetics = new HumanGenetics
                {
                    stature = Inherit(motherGenes.stature, fatherGenes.stature, random),
                    strength = Inherit(motherGenes.strength, fatherGenes.strength, random),
                    resilience = Inherit(motherGenes.resilience, fatherGenes.resilience, random),
                    fertility = Inherit(motherGenes.fertility, fatherGenes.fertility, random),
                    generation = Mathf.Max(motherGenes.generation, fatherGenes.generation) + 1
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

        private static float Inherit(float mother, float father, System.Random random)
        {
            float midpoint = (mother + father) * 0.5f;
            float mutation = ((float)random.NextDouble() - 0.5f) * 0.08f;
            return Mathf.Clamp01(midpoint + mutation);
        }

        private static float Inherit(float mother, float father, System.Random random)
        {
            float midpoint = (mother + father) * 0.5f;
            float mutation = ((float)random.NextDouble() - 0.5f) * 0.08f;
            return Mathf.Clamp01(midpoint + mutation);
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                if (value == null) return hash;
                for (int i = 0; i < value.Length; i++)
                    hash = hash * 31 + value[i];
                return hash;
            }
        }
    }

}
