# Delivery roadmap — implementation sequence

The repository now contains source foundations for all 17 planned phases. This is not equivalent to a validated or release-ready game: Unity compilation, tests, runtime integration and Android profiling remain mandatory acceptance gates.

1. Unity project foundation, assemblies, deterministic clock and test setup.
2. Planet mesh, planetary camera and cursor-directed focus.
3. Elevation, sea level, biome, climate and first-pass terrain materials.
4. Human identity, needs, utility-AI scoring and action execution.
5. Family graph, births, aging and migration foundations.
6. Autonomous settlement priorities, construction and buildings.
7. Spatial resources, production, inventories and resource actions.
8. Technology, knowledge diffusion and evidence-gated era progression.
9. Government, nations, diplomacy, military and conflict foundations/roadmap.
10. God Mode editing and world intervention controls.
11. Human Mode movement, interaction and profession/work foundations.
12. Wildlife, food webs, weather, seasons, pollution and natural-disaster roadmap.
13. Versioned offline save/load, backups, corruption recovery and migration.
14. Android profiling, graphics presets, thermal/battery tests and release packaging plan.
15. Settlement market, treasury, scarcity pricing and atomic trade transactions.
16. First-person player embodiment, spherical movement, touch controls, surface teleport, direct conversation, work participation and NPC knowledge exchange foundation.
17. Social cognition foundation: persistent per-agent relationships, bounded social memories, social goals, state-grounded dialogue, social familiarity updates and recorded cooperation/knowledge exchange.

## Phase 17 integration
The editor demo-scene bootstrapper creates `SocialCognitionSystem` on the ECS Simulation Root and connects it to `HumanConversationSystem`. Social data is stored on `HumanAgent`, so it is included in the existing JSON save object. Missing collections from older saves are initialized during population restore.

## Validation status
- Source and tests authored: yes.
- Demo-scene integration code: yes (scene must be regenerated in Unity using Tools → ECS → Create Demo Scene).
- Unity compilation: not run.
- EditMode tests: authored, not run.
- Play Mode/runtime behaviour: not run.
- Android build, device profiling and APK/AAB validation: not run.

A phase is not accepted as complete merely because files exist. It must compile in Unity, pass its tests, be integrated into a sample scene and have documented limitations. Android-specific claims require device builds and profiling.

## December 2026 pending-stage increment

New source foundations are recorded in [PENDING_STAGE_FOUNDATIONS.md](PENDING_STAGE_FOUNDATIONS.md): approximate Earth-inspired continent/river masks; spherical A* over supplied surface waypoints; building placement checks; recipe-based production, wages and basic tax accounting; nation/diplomacy models; a bounded wildlife population model; proximity knowledge diffusion; God Mode world-edit parameters; and an extended-world JSON schema. EditMode test source has also been added.

These additions reduce the amount of unimplemented foundation work, but they do not satisfy the corresponding full delivery gates. In particular, the systems are not yet integrated into the main simulation tick or NPC navigation, the extended state is not connected to the primary save pipeline, and the geography is approximate rather than authoritative Earth GIS data. Unity compilation and tests have not been run in this environment. The README checkboxes remain unchecked until the acceptance gates are met.
