# Phase 17 — Deeper Social Cognition

## Status
Source implementation added and integrated into the generated Unity demo scene. Unity compilation, EditMode test execution and runtime behaviour remain unverified because this environment does not contain the Unity Editor.

## Implemented
- Persistent per-agent social relationship records keyed by the other agent's stable ID.
- Trust, familiarity and respect values, plus positive/negative interaction counters.
- Bounded autobiographical social memories with a simulation-day timestamp and importance value.
- Initial social goals: learn useful knowledge, build trusting relationships, cooperate with the community and collaborate on shared research.
- Deterministic dialogue selection grounded in the listener's known facts, current activity, needs and relationship state.
- Direct conversations, knowledge exchange and player work participation update social records and goal progress.
- When a research discovery completes, participating researchers record a shared collaboration memory and advance their collaborative-research goal.
- Nearby NPCs periodically form weak social familiarity when both are alive and sufficiently sociable.
- Social state is stored directly on HumanAgent and therefore participates in the existing JSON save/load flow without a save-format bump.
- Older saves are initialized safely when missing the new social collections.
- Added EditMode tests for initialization, reciprocal relationship/memory creation and JSON persistence.

## Integration
The editor demo-scene bootstrapper adds SocialCognitionSystem to the ECS Simulation Root and injects it into HumanConversationSystem. No new player controls are required:
- E — talk to the nearest resident; dialogue is selected from state and memories.
- F — join nearby work; cooperation is recorded.

## Model and limitations
This is a deterministic, rule-based social simulation foundation. It is not consciousness, a large language model, unrestricted natural-language conversation or a complete evidence-provenance knowledge graph. Facts remain bounded strings; there is no semantic contradiction resolution, source reliability model, deception, culture, language learning, friendship/family conflict, group politics or fully autonomous collaborative research planning. NPC proximity updates currently provide a lightweight relationship signal rather than a full perception-and-conversation animation system.

The relationship/memory collections are serialized with each human, but full world-state completeness and migration still require broader save-system validation. Memory capacity is bounded per agent to prevent unbounded save growth.

## Tests authored
- EnsureStateCreatesSocialCollectionsAndInitialGoals
- ConversationCreatesReciprocalRelationshipAndMemory
- SharedResearchCreatesCollaborationMemoryAndAdvancesGoal
- SocialStateSurvivesJsonSerialization
- BootstrapperCreatesSceneAndWiresPhase16And17Systems (demo-scene integration smoke test)

Run these with Unity Test Runner → EditMode after importing the repository into a Unity 6 LTS project. A phase cannot pass its acceptance gate until Unity compilation, test execution and scene runtime checks succeed.
