using System;

namespace ECS.Humans
{
    /// <summary>Small deterministic utility scorer. World actions are executed by later action systems.</summary>
    public sealed class UtilityAiPlanner
    {
        public HumanActivity ChooseActivity(HumanAgent human)
        {
            if (human == null) throw new ArgumentNullException(nameof(human));
            HumanNeeds n = human.needs;
            HumanPersonality p = human.personality;

            HumanActivity best = HumanActivity.Idle;
            float bestScore = 0.05f;

            Consider(HumanActivity.SeekWater, n.thirst / 100f * 1.35f, ref best, ref bestScore);
            Consider(HumanActivity.SeekFood, n.hunger / 100f * 1.15f, ref best, ref bestScore);
            Consider(HumanActivity.Sleep, n.fatigue / 100f * (0.75f + p.caution * 0.25f), ref best, ref bestScore);
            Consider(HumanActivity.Flee, (100f - n.safety) / 100f * (0.8f + p.caution * 0.5f), ref best, ref bestScore);
            Consider(HumanActivity.Socialize, n.social / 100f * p.sociability * 0.8f, ref best, ref bestScore);
            Consider(HumanActivity.Explore, p.curiosity * (1f - n.hunger / 130f) * (1f - n.thirst / 130f), ref best, ref bestScore);
            Consider(HumanActivity.Gather, p.industriousness * 0.35f, ref best, ref bestScore);

            return best;
        }

        private static void Consider(HumanActivity candidate, float score, ref HumanActivity best, ref float bestScore)
        {
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
    }
}