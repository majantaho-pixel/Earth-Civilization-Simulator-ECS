# Pending-stage foundations — December 2026

This increment adds reusable source foundations for several previously unchecked README items. It does **not** mark those delivery gates complete.

## Added

- `EarthGeographyData`: offline, approximate continent silhouettes and major river centre-lines; `PlanetMeshGenerator` can use this mask by default.
- `SphericalPathfinder`: A* over caller-supplied traversable spherical surface samples, with great-circle edge costs. The active resource-seeking movement prototype also now uses a great-circle arc between surface points, but this is not yet integrated with terrain-aware A*. A production terrain sampler, streamed navigation graph and agent integration are still required.
- `BuildingPlacementValidator`: rejects water, excessive slope, spacing conflicts and positions outside a settlement build radius. Production prefabs, placement UI and logistics remain outstanding.
- `ProductionInventory` and `ProductionRecipe`: input/output batch conversion, worker-hour limits, wages and a basic treasury tax return. Recipe validation now rejects invalid/negative inputs, aggregates duplicate ingredients, and preflights inventory/treasury mutations before committing. Regression tests cover negative and duplicate ingredients. Merchant agents, market routing, transport and multi-settlement balancing remain outstanding.
- `GovernanceState`, `NationState` and `DiplomaticRecord`: persistent model primitives for nations and relations. No autonomous state formation, diplomacy AI, military simulation or warfare is implemented here.
- `EcosystemState` and `WildlifeSpecies`: bounded population growth using carrying capacity, habitat, food, pollution and harvest pressure. Food webs, migration, disease, climate simulation and actual wildlife agents remain outstanding.
- `KnowledgeDiffusion`: proximity-based transfer of explicit known facts. This is not a semantic knowledge graph and does not establish truth or provenance.
- `GodModeWorldEdits`: bounded parameters for sea level, climate, vegetation and resource multipliers. A production editor UI and terrain remeshing integration remain outstanding.
- `ExtendedWorldState`: versioned JSON model for nations, diplomacy, wildlife and world-edit parameters. It is now persisted by `HumanSaveSystem` in save format 7; complete-world persistence remains pending because environment, detailed terrain, weather, transport, military units and other world systems are not yet represented.
- Heritable stature, strength, resilience and fertility traits with bounded mutation and generation tracking for newborns; ancestry references already persist through the human save object.
- EditMode test source for the new foundations, including inheritance and generation progression.

## Important limitations

The geographic rings are coarse hand-authored approximations, not authoritative GIS data, satellite imagery, surveyed coastlines or elevation models. River lines currently influence terrain relief only as a shallow valley mask; they are not hydrological networks. The spherical pathfinder requires a caller-provided waypoint graph and is not yet connected to NPC movement. Production, governance, ecology and world-edit classes are model foundations and are not yet scheduled by the main simulation driver.

## Acceptance still required

1. Open the project in Unity 6.0.23f1 and resolve all package imports and C# compilation errors.
2. Run the complete EditMode suite, including `AdvancedWorldSystemsTests`.
3. Integrate navigation, placement, production, governance, ecology and world-edit systems into the demo scene and simulation tick.
4. Connect `ExtendedWorldState` to the primary versioned save/migration pipeline.
5. Replace approximate geographic silhouettes with a properly licensed, resolution-appropriate Earth dataset and streamed terrain tiles.
6. Build and profile on supported Android devices; verify touch input, memory, thermal behaviour and release signing.

Do not change the corresponding README checkboxes until these acceptance requirements are met.
