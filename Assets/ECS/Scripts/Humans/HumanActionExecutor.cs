using System;
using UnityEngine;

namespace ECS.Humans
{
    /// <summary>
    /// Abstract shared camp stock for the first action-execution milestone.
    /// Values are gameplay units, not kilograms or litres, and are not spatially located.
    /// </summary>
    [Serializable]
    public sealed class HumanResourcePool
    {
        [Min(0f)] public float food = 35f;
        [Min(0f)] public float water = 50f;
        [Min(0f)] public float wood = 0f;
        [Min(0f)] public float foodCapacity = 100f;
        [Min(0f)] public float waterCapacity = 100f;
    }

    /// <summary>Executes a deliberately small, deterministic set of survival actions.</summary>
    public sealed class HumanActionExecutor
    {
        private const float FoodUsePerHour = 18f;
        private const float WaterUsePerHour = 24f;
        private const float SleepRecoveryPerHour = 32f;
        private const float SocialRecoveryPerHour = 14f;
        private const float WoodGatherPerHour = 2f;

        public void RegenerateResources(HumanResourcePool resources, float gameHours)
        {
            if (resources == null) throw new ArgumentNullException(nameof(resources));
            if (float.IsNaN(gameHours) || float.IsInfinity(gameHours) || gameHours < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameHours));

            resources.food = Mathf.Clamp(resources.food + 0.03f * gameHours, 0f, resources.foodCapacity);
            resources.water = Mathf.Clamp(resources.water + 0.05f * gameHours, 0f, resources.waterCapacity);
        }

        public void Execute(HumanAgent human, HumanResourcePool resources, float gameHours, bool allowAbstractGather = true)
        {
            if (human == null) throw new ArgumentNullException(nameof(human));
            if (resources == null) throw new ArgumentNullException(nameof(resources));
            if (float.IsNaN(gameHours) || float.IsInfinity(gameHours) || gameHours < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameHours));

            HumanNeeds needs = human.needs;
            switch (human.currentActivity)
            {
                case HumanActivity.SeekFood:
                    float foodUsed = Mathf.Min(resources.food, FoodUsePerHour * gameHours);
                    resources.food -= foodUsed;
                    needs.hunger = Mathf.Max(0f, needs.hunger - foodUsed * 2.5f);
                    break;
                case HumanActivity.SeekWater:
                    float waterUsed = Mathf.Min(resources.water, WaterUsePerHour * gameHours);
                    resources.water -= waterUsed;
                    needs.thirst = Mathf.Max(0f, needs.thirst - waterUsed * 2.5f);
                    break;
                case HumanActivity.Sleep:
                case HumanActivity.Rest:
                    needs.fatigue = Mathf.Max(0f, needs.fatigue - SleepRecoveryPerHour * gameHours);
                    break;
                case HumanActivity.Socialize:
                    needs.social = Mathf.Max(0f, needs.social - SocialRecoveryPerHour * gameHours);
                    break;
                case HumanActivity.Gather:
                    if (allowAbstractGather)
                        resources.wood += WoodGatherPerHour * gameHours * (0.5f + human.personality.industriousness);
                    break;
            }

            if (needs.hunger > 85f || needs.thirst > 85f)
                human.health = Mathf.Max(0f, human.health - 2f * gameHours);
            else if (needs.hunger < 45f && needs.thirst < 45f)
                human.health = Mathf.Min(100f, human.health + 0.1f * gameHours);
        }
    }
}