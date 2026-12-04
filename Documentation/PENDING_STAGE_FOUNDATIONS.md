# Pending-stage foundations — December 2026

This increment adds reusable source foundations for several previously unchecked README items. It does **not** mark those delivery gates complete.

## Added

- `EarthGeographyData`: offline, approximate continent silhouettes and major river centre-lines; `PlanetMeshGenerator` can use this mask by default.
- `SphericalPathfinder`: A* over caller-supplied traversable spherical surface samples, with great-circle edge costs. The active resource-seeking movement prototype also now uses a great-circle arc between surface points, but this is not yet integrated with terrain-aware A*. A production terrain sampler, streamed navigation graph and agent integration are still required.
- `BuildingPlacementValidator`: rejects water, excessive slope, spacing conflicts and positions outside a settlement build radius. Settlement construction now selects validated, spaced spherical surface positions and the visual presenter uses each building's saved position. Player-directed placement UI, terrain-sampled slope/water checks, production prefabs and logistics remain outstanding.
- `ProductionInventory` and `ProductionRecipe`: input/output batch conversion, worker-hour limits, wages and a basic treasury tax return. Recipe validation now rejects invalid/negative inputs, aggregates duplicate ingredients, and preflights inventory/treasury mutations before committing. Regression tests cover negative and duplicate ingredients. Merchant agents, market routing, transport and multi-settlement balancing remain outstanding.
- `GovernanceState`, `NationState` and `DiplomaticRecord`: persistent model primitives for nations and relations. `GovernanceSimulation` now forms a single-settlement nation only after a population threshold and shelter/storehouse institutions are present, updates population/treasury/legitimacy and initializes neutral records between multiple nations. Autonomous political decisions, diplomacy AI, military simulation and warfare remain unimplemented.
- `PlanetMeshGenerator.ApplyWorldParameters`: connects bounded God Mode sea-level, temperature and vegetation parameters to planet regeneration. This is a global procedural adjustment, not local terrain sculpting.
- `EcosystemState` and `WildlifeSpecies`: bounded population growth using carrying capacity, habitat, food, pollution, temperature anomaly and harvest pressure. New worlds receive deer, rabbit and fox population records; the model advances on simulation ticks. Food webs, migration, disease, full climate simulation and spatial wildlife agents remain outstanding.
- `KnowledgeDiffusion`: tick-scheduled proximity-based transfer of explicit known facts. Distances use spherical surface arcs for placed residents and Euclidean distance for unplaced agents. This is not a semantic knowledge graph and does not establish truth or provenance.
- `GodModeWorldEdits`: bounded parameters for sea level, climate, vegetation and resource multipliers. The demo HUD exposes touch-friendly controls; sea-level/climate/vegetation edits regenerate the planet mesh, and the resource multiplier affects renewable resource regeneration. Per-region terrain sculpting and production UI remain outstanding.
- `ExtendedWorldState`: versioned JSON model for nations, diplomacy, wildlife and world-edit parameters. It is persisted by `HumanSaveSystem` in save format 7, with null-list/default normalization and finite-value bounds; complete-world persistence remains pending because detailed terrain, weather, transport, military units and other world systems are not yet represented.
- `AdvancedWorldSimulationSystem`: subscribes to the deterministic simulation clock, advances the bounded wildlife model, performs periodic proximity knowledge exchange, advances institution-gated nation formation/legitimacy, respects the advanced-systems pause flag and shares state with local saves. The demo-scene bootstrapper wires it to the population, save system and planet generator.
- Heritable stature, strength, resilience and fertility traits with bounded mutation and generation tracking for newborns; ancestry references already persist through the human save object.
- EditMode test source for the new foundations, including inheritance and generation progression.

## Important limitations

The geographic rings are coarse hand-authored approximations, not authoritative GIS data, satellite imagery, surveyed coastlines or elevation models. River lines currently influence terrain relief only as a shallow valley mask; they are not hydrological networks. The spherical pathfinder requires a caller-provided waypoint graph and is not yet connected to NPC movement. Terrain-aware A* is not yet connected to NPC movement. Settlement construction now uses the placement validator to choose spaced surface positions, but player-directed placement UI, terrain-sampled slope/water checks, production prefabs and logistics are still missing. Production recipes are reusable models but are not yet scheduled as autonomous jobs. Governance now has a basic institution-gated nation/legitimacy prototype but no autonomous political decision-making or diplomacy AI. Wildlife population updates, basic governance progression and proximity knowledge diffusion are now scheduled by `AdvancedWorldSimulationSystem`; global God Mode environment controls are wired to the planet generator, but no regional terrain sculpting, climate/weather simulation or wildlife agents exist yet.

## Acceptance still required

1. Open the project in Unity 6.0.23f1 and resolve all package imports and C# compilation errors.
2. Run the complete EditMode suite, including `AdvancedWorldSystemsTests`.
3. Integrate terrain-aware navigation, player-directed building placement UI/logistics, autonomous production jobs, multi-nation diplomacy/warfare and full spatial ecology agents into the demo scene and simulation tick. Wildlife population updates, basic single-settlement governance, proximity knowledge exchange and global God Mode environment controls are now integrated.
4. Extend the versioned save/migration pipeline to cover detailed terrain, weather, transport, military units, full economy and all future simulation subsystems; the current nations/diplomacy/wildlife/world-edit slice is already stored in save format 7.
5. Replace approximate geographic silhouettes with a properly licensed, resolution-appropriate Earth dataset and streamed terrain tiles.
6. Build and profile on supported Android devices; verify touch input, memory, thermal behaviour and release signing.

Do not change the corresponding README checkboxes until these acceptance requirements are met.
