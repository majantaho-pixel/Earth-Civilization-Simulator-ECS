using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECS.Humans
{
    /// <summary>
    /// Proximity-based conversation, knowledge exchange and work participation prototype.
    /// Dialogue is grounded in agent state and known facts; it is not generative language AI.
    /// </summary>
    public sealed class HumanConversationSystem : MonoBehaviour
    {
        [SerializeField] private HumanSimulationSystem population;
        [SerializeField] private FirstPersonPlayerController player;
        [SerializeField] private SocialCognitionSystem socialCognition;
        [SerializeField, Min(1f)] private float interactionRadius = 4f;
        [SerializeField, Min(0f)] private float knowledgeExchangeRadius = 12f;
        [SerializeField] private int maxKnownFacts = 64;
        [SerializeField, Min(0.5f)] private float autonomousExchangeInterval = 8f;
        private float exchangeTimer;
        private string lastConversation = "Approach a person and press E to talk.";
        private string lastSpeaker = "";
        private GUIStyle dialogueStyle;
        public string LastConversation { get { return lastConversation; } }
        public string LastSpeaker { get { return lastSpeaker; } }

        private void Start()
        {
            if (population == null) population = FindFirstObjectByType<HumanSimulationSystem>();
            if (player == null) player = FindFirstObjectByType<FirstPersonPlayerController>();
            if (socialCognition == null) socialCognition = FindFirstObjectByType<SocialCognitionSystem>();
        }

        private void Update()
        {
            exchangeTimer += Time.deltaTime;
            if (exchangeTimer < autonomousExchangeInterval || population == null) return;
            exchangeTimer = 0f;
            IReadOnlyList<HumanAgent> humans = population.Humans;
            for (int i = 0; i < humans.Count; i++)
            {
                HumanAgent first = humans[i];
                if (first == null || first.health <= 0f) continue;
                for (int j = i + 1; j < humans.Count; j++)
                {
                    HumanAgent second = humans[j];
                    if (second == null || second.health <= 0f) continue;
                    if ((first.worldPosition - second.worldPosition).sqrMagnitude <= knowledgeExchangeRadius * knowledgeExchangeRadius)
                        ExchangeKnowledge(first, second);
                }
            }
        }

        public bool InteractWithNearest()
        {
            HumanAgent actor = player != null ? player.PlayerAgent : null;
            HumanAgent target = FindNearest(actor, interactionRadius);
            if (actor == null || target == null)
            {
                lastConversation = "No one is close enough to talk. Move closer to a person.";
                lastSpeaker = "";
                return false;
            }

            lastSpeaker = target.displayName;
            lastConversation = socialCognition != null
                ? target.displayName + ": " + socialCognition.ComposeDialogue(target, actor)
                : target.displayName + ": Hello. I am " + DescribeActivity(target.currentActivity) + ". I am still learning about this world.";
            if (socialCognition != null) socialCognition.RecordConversation(actor, target, "Had a direct conversation.");
            ExchangeKnowledge(actor, target);
            actor.needs.social = Mathf.Max(0f, actor.needs.social - 8f);
            target.needs.social = Mathf.Max(0f, target.needs.social - 5f);
            return true;
        }

        public int ExchangeKnowledge(HumanAgent first, HumanAgent second)
        {
            if (first == null || second == null) return 0;
            EnsureFacts(first); EnsureFacts(second);
            int transferred = 0;
            transferred += CopyUniqueFacts(first, second);
            transferred += CopyUniqueFacts(second, first);
            if (socialCognition != null) socialCognition.RecordKnowledgeExchange(first, second, transferred);
            return transferred;
        }

        public bool JoinNearbyWork()
        {
            HumanAgent actor = player != null ? player.PlayerAgent : null;
            HumanAgent target = FindNearest(actor, interactionRadius * 1.5f);
            if (actor == null || target == null)
            {
                lastConversation = "No nearby worker to join. Approach a person first.";
                return false;
            }
            actor.currentActivity = target.currentActivity;
            lastSpeaker = target.displayName;
            lastConversation = "You joined " + target.displayName + " in this activity: " +
                DescribeActivity(target.currentActivity) + ". Your participation is recorded as cooperative work.";
            if (socialCognition != null) socialCognition.RecordCooperation(actor, target, DescribeActivity(target.currentActivity));
            return true;
        }

        private HumanAgent FindNearest(HumanAgent actor, float radius)
        {
            if (population == null || actor == null) return null;
            HumanAgent nearest = null;
            float best = radius * radius;
            for (int i = 0; i < population.Humans.Count; i++)
            {
                HumanAgent candidate = population.Humans[i];
                if (candidate == null || candidate == actor || candidate.health <= 0f) continue;
                float distance = (candidate.worldPosition - actor.worldPosition).sqrMagnitude;
                if (distance < best) { best = distance; nearest = candidate; }
            }
            return nearest;
        }

        private int CopyUniqueFacts(HumanAgent source, HumanAgent destination)
        {
            int count = 0;
            for (int i = 0; i < source.knownFacts.Count; i++)
            {
                string fact = source.knownFacts[i];
                if (string.IsNullOrWhiteSpace(fact) || destination.knownFacts.Contains(fact)) continue;
                if (destination.knownFacts.Count >= maxKnownFacts) break;
                destination.knownFacts.Add(fact);
                count++;
            }
            return count;
        }

        private static void EnsureFacts(HumanAgent human)
        {
            if (human.knownFacts == null) human.knownFacts = new List<string>();
        }

        private static string DescribeActivity(HumanActivity activity)
        {
            switch (activity)
            {
                case HumanActivity.Gather: return "gathering resources";
                case HumanActivity.Research: return "researching";
                case HumanActivity.BuildShelter: return "constructing a building";
                case HumanActivity.SeekFood: return "finding food";
                case HumanActivity.SeekWater: return "finding water";
                case HumanActivity.Socialize: return "socializing";
                case HumanActivity.Explore: return "exploring";
                default: return "working and surviving";
            }
        }

        private void OnGUI()
        {
            if (player == null || !player.IsFirstPerson) return;
            // Keep dialogue feedback at the top so it never covers the virtual joystick or action buttons.
            if (dialogueStyle == null)
            {
                dialogueStyle = new GUIStyle(GUI.skin.box);
                dialogueStyle.alignment = TextAnchor.MiddleCenter;
                dialogueStyle.wordWrap = true;
            }
            dialogueStyle.fontSize = Mathf.Clamp(Screen.width / 70, 11, 16);
            GUI.Box(new Rect(Screen.width * 0.30f, 12f, Screen.width * 0.68f, 54f),
                lastConversation, dialogueStyle);
            if (Application.isEditor)
                GUI.Label(new Rect(Screen.width * 0.5f - 65f, Screen.height * 0.5f + 25f, 170f, 24f),
                    "E Talk  |  F Join work");
        }
    }
}