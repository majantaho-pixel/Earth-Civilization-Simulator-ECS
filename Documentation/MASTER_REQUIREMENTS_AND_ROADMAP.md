# ECS Master Requirements and Delivery Roadmap

This document consolidates the supplied requirements. It is the source of truth when later implementation prompts are incomplete.

## Product definition
Earth Civilization Simulator is an offline-first, persistent, autonomous Earth-like planetary civilization simulation for Android, built in Unity 6 LTS, C#, and URP. The earlier React/Three.js prototype is not the target shipping architecture.

## Fixed design decisions
- English UI is the default language.
- Local-only saves and JSON backup/restore; no account, server or mandatory network.
- Single-player only for initial release.
- Observer, God Mode, Human Mode and First-Person Player Mode share one persistent world state.
- The player is a persistent human resident, can walk and work in the world, interact with residents, and teleport to selected surface locations.
- Planetary, regional and local camera scales.
- Two founders: one male and one female, with initially primitive knowledge.
- At 1×, one real-world day equals one 365-day in-game year.
- Simulation is tick-driven; NPCs must not run decision logic every render frame.
- Individual simulation is used near the player and for important people; distant population can be aggregated only after safe identity-preserving conversion is designed.
- English names and terminology are used in source code and UI.

## Finalized autonomy and access rules

- Civilization Overview is permanently free and is the default generated demo mode.
- Character Exploration is voluntary and optional. It never pauses, slows or changes the civilization clock.
- The player is an ordinary resident/participant, not an automatic authority over the civilization.
- Exploration access starts with 5 minutes of free time per 24-hour daily reset. Verified optional rewarded completions add 3, 3 and 4 minutes respectively, capped at three completions per reset.
- Only active first-person play consumes exploration time. Pause, background/focus loss, time-scale pause and loading-screen state suspend the timer. Daily free and rewarded balances are separate; unused rewarded time persists.
- Advertising is optional. The overview and all core simulation systems remain usable without ads. A provider-verified AdMob adapter is a later integration, not a prerequisite for simulation.
- Offline clock tamper resistance is best-effort only. Strong enforcement would require a trusted backend and must not be claimed from local device-clock checks.

## Civilization eras
Primitive, Stone, Agricultural, Bronze, Iron, Medieval, Industrial, Modern, Advanced and Future.

Progression is evidence-driven: knowledge, population capability, resources, infrastructure, institutions and research must gate technologies. Era changes must not be arbitrary timers.

## World requirements
Earth-inspired continents, oceans, islands, mountains, rivers, lakes, forests, deserts, grasslands, climate zones, natural resources and wildlife ecosystems. The player can edit terrain and world parameters in God Mode. World simulation continues when the player observes another region.

## Human requirements
Unique identity, name, sex, age, health, needs, personality, skills, occupation, inventory, family and social relationships, memory, knowledge and location. Residents should communicate, exchange discoveries, learn from one another and collaborate; dialogue must be grounded in agent memory, current goals and evidence. Include birth, childhood, adulthood, aging, reproduction, illness, migration and death. AI must use needs, utility scoring, hierarchical action states and world perception. Actions must have preconditions, progress, costs and outcomes.

## Economy and governance
Regional production, consumption, storage, demand, employment, currency, trade and markets. Later phases add governments, nations, diplomacy, military systems and warfare. These systems must emerge from settlement scale and institutions rather than appearing automatically without prerequisites.

## Visual and performance target
Realistic, scalable 3D presentation. Low/Medium/High/Ultra presets. Target 30 FPS on supported devices and 60 FPS on capable devices; no guarantee is made before device profiling. Use LOD, object pooling, asynchronous streaming and scheduled simulation. Planet-scale detail must stream by region rather than keeping all high-detail assets active.

## Delivery roadmap
1. Unity project foundation, assemblies, deterministic clock and test setup.
2. Planet mesh, planetary camera and cursor-directed focus.
3. Elevation, sea level, biome, climate, terrain materials and streaming.
4. Human data, needs, utility AI and action execution.
5. Population aggregation, family graph, births and migration.
6. Autonomous settlements, construction and buildings.
7. Resources, production, inventories, markets and regional economy.
8. Technology, knowledge diffusion and era progression.
9. Governments, nations, diplomacy, military and conflict.
10. God Mode editing and world intervention tools.
11. Human Mode movement, interaction, crafting and profession development.
12. Wildlife, food webs, weather, seasons, pollution and natural disasters.
13. Versioned offline save/load, backups, corruption recovery and migration.
14. Android profiling, graphics presets, thermal/battery tests and release packaging.
15. Settlement market, treasury, price formation and trade transactions.
16. First-person player embodiment, touch controls, teleportation, direct conversation, work participation and NPC knowledge exchange.
17. Deeper social cognition: persistent trust/familiarity/respect relationships, bounded autobiographical memories, social goals, state-grounded dialogue, recorded cooperation/knowledge exchange and shared research-collaboration memories. Advanced generative dialogue and semantic knowledge graphs remain future work.

## Acceptance gates
A phase is not complete merely because files exist. It must compile in the specified Unity editor, pass its tests, be integrated in a sample scene, and have documented limitations. Android-specific claims require device builds and profiling. Features that are only data models or scoring prototypes must be labelled as such.

## Known technical boundary
A GitHub repository can hold source code and project configuration, but the Unity editor is required to resolve packages, import assets, generate scenes, compile assemblies, build APK/AAB and profile devices. Without an available Unity editor/device execution environment, those validations remain pending.
