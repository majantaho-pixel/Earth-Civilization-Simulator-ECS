# Earth Civilization Simulator (ECS)

**Repository:** https://github.com/majantaho-pixel/Earth-Civilization-Simulator-ECS  
**Android application name:** Earth Civilization Simulator  
**Android application ID:** `com.ecs.earthcivilizationsimulator`

Offline-first planetary civilization simulation for Unity 6 LTS, C# and Android, with a URP planet shader and a Built-in render-pipeline fallback.

**The shipping target is a Unity game, not the earlier React/Three.js prototype.**

## Current implementation status

- [x] Master requirements and 17-phase roadmap documented
- [x] Phase 1 core clock, settings and Unity driver
- [x] EditMode unit tests authored for clock restoration, human actions and family/birth logic
- [x] Phase 2 procedural spherical mesh, continental-scale elevation, ocean basins, biome vertex colours and planetary orbit/pan/zoom camera
- [x] Phase 3 biome vocabulary and first-pass deterministic classifier
- [x] Phase 4 initial human identity/needs model and utility-AI scoring prototype
- [x] Phase 5 abstract survival action execution and finite starter resource pool
- [x] Phase 6 basic pair formation, pregnancy timer and child registration prototype
- [x] Phase 7 versioned local JSON save/load for clock, population, family, resource nodes, settlement and technology; backup recovery
- [x] Phase 8 evidence-gated technology progression, autonomous researcher assignment, material gathering and version 5 save integration
- [x] Phase 9 finite spatial resource nodes, direct agent movement, harvesting and version 2 save integration
- [x] Phase 10 settlement model, autonomous shelter/farm/storehouse priorities, worker-driven construction, material gathering, shelter capacity and farm food production
- [x] Phase 11 initial continent/ocean relief and biome vertex-colour rendering shader
- [x] Phase 12 autonomous technology research and version 5 civilization save integration
- [x] Phase 13 surface-aligned founder/resource placement and primitive human/resource/building visual presenters
- [x] Phase 14 Observer, God Mode and Human Mode command layer, selected-human focus, speed controls and prototype HUD
- [x] Phase 15 settlement market foundation: food/water/wood inventories, treasury, scarcity pricing, atomic buy/sell trades, bounded transaction history and save format v6
- [x] Phase 16 first-person player identity, spherical walking/jump prototype, surface teleport, proximity dialogue, player work participation and autonomous nearby knowledge exchange foundation
- [x] Android dual virtual controls: floating left movement joystick, right-side drag-to-look, circular touch indicators, persistent sensitivity/speed sliders, smoothed movement input, mobile OBSERVE/TELEPORT actions and landscape orientation
- [x] Phase 17 social-cognition foundation: persistent trust/familiarity/respect relationships, bounded social memories, social goals, state-grounded dialogue, cooperation/knowledge-exchange updates and shared research-collaboration memories
- [x] Civilization Overview is the default free mode; player entry/exit does not alter the independent civilization clock
- [x] First-person exploration access ledger foundation: 5-minute daily allowance, separate persistent rewarded balance, 3/3/4-minute reward schedule, active-play-only timer and pause/background persistence hooks
- [ ] Google AdMob Rewarded adapter, provider-verified callbacks, opt-in ad UI and robust server-backed anti-tamper
- [ ] Complete menu/loading-screen timer integration, Android lifecycle tests and device validation
- [x] Unity Editor demo-scene bootstrapper for the implemented systems, including scheduled wildlife/knowledge systems, God Mode environment controls and manual save/load HUD
- [x] Throttled placeholder visual synchronization to reduce per-frame CPU work
- [ ] Unity editor compilation and test execution (including newly authored technology, settlement, biome, planet-mesh, resource-origin and control-mode tests)
- [ ] Earth-authentic geographic data, recognizable continent outlines, rivers, terrain streaming and advanced materials
- [x] Caller-driven spherical A* pathfinder foundation and great-circle resource-seeking movement
- [ ] Terrain-sampled pathfinding integration, spatial perception, production character/vegetation/building assets and animations
- [ ] Multi-generation family systems, genetics, learning, population aggregation and advanced civilization systems
- [x] God Mode touch building placement prototype with approximate land-mask, surface-normal, spacing and settlement-radius validation
- [ ] Production 3D building prefabs, full terrain-aware placement rules, jobs, construction tools and settlement logistics
- [x] Tick-scheduled proximity knowledge diffusion foundation with spherical-distance checks
- [ ] Complete technology tree, research UI and era-specific unlock effects
- [x] Validated recipe-based production inventory foundation with worker-hour, wage and tax accounting
- [ ] Autonomous production chains, merchant agents, transport costs and multi-settlement trade
- [x] Tick-scheduled wildlife population prototype with starter species; institution-gated single-settlement nation formation, legitimacy updates and neutral diplomatic records
- [ ] Autonomous multi-nation government/diplomacy AI, military/warfare simulation, spatial wildlife agents and food webs
- [ ] Production first-person character body, realistic animated hands/tools, collision-aware object interaction, crafting and polished accessibility/safe-area UI
- [ ] Open-ended generative dialogue, semantic/provenance-aware knowledge graphs, contradiction resolution and autonomous collaborative research planning
- [x] God Mode environmental-edit prototype for sea level, temperature, vegetation and renewable-resource multiplier, with local save persistence
- [ ] Full terrain sculpting, region editing and production-grade world-edit UI
- [x] Extended-world save format 7 foundation for nations, diplomacy, wildlife and God Mode parameters
- [ ] Complete-world save coverage for all simulation subsystems, Android profiling, APK/AAB release validation

A checked item above means source files have been added, not that a Unity build has been verified. See each phase document for its exact scope and limitations.

## New pending-stage foundations (not yet accepted as complete)

The latest increment adds approximate offline continent/river reference data, basic inherited human traits and generation tracking, caller-driven spherical A* pathfinding, validated spherical settlement-building placement, recipe-based production with basic wages/tax accounting, institution-gated single-settlement nation formation and diplomacy records, a bounded starter-wildlife population model, proximity knowledge diffusion, God Mode world-edit parameters, and a separate versioned extended-world JSON model. The demo scene now schedules wildlife, basic governance and knowledge diffusion from simulation ticks; God Mode environment controls update the generated planet and resource regeneration; extended-world data is normalized and saved in format 7. EditMode tests have been authored for these additions.

These are foundations, not finished production systems. In particular, the geographic outlines are coarse approximations; spherical A* still needs terrain-sampled waypoint generation and NPC movement integration; settlement construction uses the placement validator to choose spaced spherical surface positions, but terrain-sampled high-resolution slope/water checks, production prefabs and logistics remain outstanding; government is a basic institution-gated single-settlement prototype without autonomous political decision-making; wildlife remains a population model without spatial agents or food webs; and the God Mode editor changes broad planet-generation parameters rather than sculpting individual terrain tiles. Basic inherited traits are persisted as part of each human record, and the extended-world state is included in save format 7, but the full environment and all future simulation subsystems are not yet persisted. The corresponding unchecked delivery items below therefore remain unchecked. See [pending-stage foundations and acceptance gates](Documentation/PENDING_STAGE_FOUNDATIONS.md).

## Repository layout

- `Assets/ECS/Scripts/Core` — clock, settings and simulation driver
- `Assets/ECS/Scripts/Planet` — planet mesh, biome foundation and approximate Earth-inspired geographic masks
- `Assets/ECS/Scripts/Camera` — planetary navigation
- `Assets/ECS/Scripts/Humans` — human AI/actions, family prototype, spatial gathering, settlement construction, autonomous research, market economy, first-person player, conversation/knowledge exchange, social cognition, visual presenters, control modes, social cognition, pending-stage pathfinding/economy/governance/ecology models and local persistence
- `Assets/ECS/Tests/EditMode` — clock, human action, family, technology, resource, settlement, biome, planet-mesh, player-control, knowledge-exchange, social-cognition, advanced-world-system and demo-scene integration tests
- `Documentation` — requirements, phase setup and acceptance criteria

## Unity setup

1. Install **Unity 6.0.23f1** through Unity Hub (the repository pins this editor version in `ProjectSettings/ProjectVersion.txt`).
2. Clone or download this repository as a complete Unity project; do not create a separate template project or copy only the Assets folder.
3. Open the repository root in Unity Hub. Unity will resolve URP 17.0.3 and Unity Test Framework 1.4.5 from `Packages/manifest.json`.
4. In Project Settings → Player → Other Settings, set Active Input Handling to **Both** or **Input Manager (Old)**, then reopen Unity if prompted. Android gameplay is configured for landscape orientation.
5. Wait for package import and script compilation. Resolve any compiler errors before proceeding.
6. Run **Tools → ECS → Create Demo Scene** in the Unity Editor.
7. Open `Assets/ECS/Scenes/ECS_Demo.unity` and press Play.
8. Run EditMode tests through **Window → General → Test Runner**.

### Automated validation

- Every push and pull request runs the editor-independent project validator: [Project validation workflow](.github/workflows/project-validation.yml). It checks package/editor configuration, JSON and assembly-definition references, Android/EditMode workflow wiring, and C# delimiter balance (not semantic compilation).
- The Unity EditMode workflow is configured for Unity 6.0.23f1: [Unity EditMode workflow](.github/workflows/unity-editmode-tests.yml).
- A manual ARM64 APK pipeline is provided: [Android APK workflow](.github/workflows/android-apk.yml). It generates the demo scene, configures Android player settings and builds `Builds/EarthCivilizationSimulator.apk`.
- The project does not yet commit a URP Pipeline Asset/GraphicsSettings configuration. The planet shader therefore includes a Built-in fallback, and runtime placeholder visuals select a shader compatible with the active pipeline. A fully configured URP quality/render-pipeline profile remains an integration task.
- Unity's current GameCI Personal-license instructions require a `.ulf` license file created by activating Unity Hub on a computer. The old cloud `.alf` activation action used in an earlier workflow has been discontinued; it has been removed. A Unity account email and password alone do not replace the Personal license file.
- Once a valid Personal `Unity_lic.ulf` file is available, add its contents as `UNITY_LICENSE`, plus `UNITY_EMAIL` and `UNITY_PASSWORD`, under repository Settings → Secrets and variables → Actions. Never commit license data or credentials. The Android APK workflow now checks these three secrets before launching Unity and reports a direct setup error if any are missing; the unsupported `modules: android` input has been removed. Without a valid license file, the Unity EditMode and Android APK workflows cannot run.
- After adding secrets, run **Actions → Unity EditMode tests → Run workflow** to compile and execute EditMode tests, or **Actions → Android APK build → Run workflow** to build the APK. Download the generated APK from the workflow's Artifacts section.
- Android build success still does not replace physical-device testing, thermal/battery profiling, graphics-performance validation or release signing with your own secure keystore.

Exact Unity editor patch and package versions must be recorded from the installed editor rather than guessed.

## Time calibration

At 1×, one real-world day advances exactly one in-game year of 365 days. The clock uses a fixed simulation-step accumulator; render frame rate does not define simulation time. The current calendar is a gameplay calendar (365-day year, 12 months with a 5-day final month).

## Engineering rules

- Simulation logic stays separate from rendering and UI.
- Core gameplay must not require network access.
- Do not update every NPC on every rendered frame.
- Population conversions must conserve identities and population totals.
- Never describe unimplemented systems as complete.
- Each phase requires integration instructions and reproducible tests.
- Unity compilation, test execution and Android profiling must be performed in the actual Unity editor/device environment.

## Project documents

- [Master requirements and roadmap](Documentation/MASTER_REQUIREMENTS_AND_ROADMAP.md)
- [Phase 1 — Foundation](Documentation/PHASE_1_FOUNDATION.md)
- [Phase 2 — Planet and camera](Documentation/PHASE_2_PLANET_AND_CAMERA.md)
- [Phase 3 — Biomes](Documentation/PHASE_3_BIOMES.md)
- [Phase 4 — Human AI foundation](Documentation/PHASE_4_HUMAN_AI_FOUNDATION.md)
- [Phase 5 — Human action execution](Documentation/PHASE_5_HUMAN_ACTION_EXECUTION.md)
- [Phase 6 — Family and births](Documentation/PHASE_6_FAMILY_AND_BIRTHS.md)
- [Phase 7 — Local save/load](Documentation/PHASE_7_LOCAL_SAVE_LOAD.md)
- [Phase 8 — Technology progression](Documentation/PHASE_8_TECHNOLOGY_PROGRESSION.md)
- [Phase 9 — World resources](Documentation/PHASE_9_WORLD_RESOURCES.md)
- [Phase 10 — Settlements](Documentation/PHASE_10_SETTLEMENTS.md)
- [Phase 11 — Planet surface rendering](Documentation/PHASE_11_PLANET_SURFACE.md)
- [Phase 12 — Autonomous research](Documentation/PHASE_12_AUTONOMOUS_RESEARCH.md)
- [Phase 13 — Surface presentation](Documentation/PHASE_13_SURFACE_PRESENTATION.md)
- [Phase 14 — Player control modes](Documentation/PHASE_14_PLAYER_CONTROL_MODES.md)
- [Phase 15 — Settlement market and trade](Documentation/PHASE_15_MARKET_ECONOMY.md)
- [Phase 16 — Player embodiment and social AI](Documentation/PHASE_16_PLAYER_EMBODIMENT_AND_SOCIAL_AI.md)
- [Phase 17 — Deeper social cognition](Documentation/PHASE_17_DEEPER_SOCIAL_COGNITION.md)
- [Autonomy and exploration access](Documentation/AUTONOMY_AND_EXPLORATION_ACCESS.md)
- [Delivery roadmap](Documentation/DELIVERY_ROADMAP.md)
- [Pending-stage foundations and acceptance gates](Documentation/PENDING_STAGE_FOUNDATIONS.md)
- [Editor demo-scene bootstrapper](Documentation/EDITOR_DEMO_SCENE.md)
