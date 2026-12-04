# Phase 9 — Spatial resource nodes and human world actions

## Delivered in source

- Added finite world resource nodes for food, water and wood.
- Nodes have unique IDs, positions, finite stocks, capacities, regeneration rates, harvest rates and interaction radii.
- Added nearest-node lookup by resource kind and search radius.
- Added deterministic agent movement towards a selected node using elapsed simulation hours; agents already placed on the planet now follow a great-circle surface arc rather than cutting directly through the planet.
- Harvesting occurs only within the node's interaction radius and transfers resources into finite camp food/water stores or wood stock.
- Added EditMode tests for nearest-node selection, stock bounds, regeneration caps, movement-before-harvest and invalid inputs.

## Scope and limits

The starter nodes currently use local prototype coordinates around the founders. They are not yet projected onto the spherical planet, generated from biome/resource maps, visible as 3D objects, or affected by seasons and ecology. Movement uses an approximate great-circle surface arc, not a terrain-sampled route, NavMesh or the currently separate spherical A* waypoint graph. Camp storage is not yet a building or inventory system. The system is a deterministic gameplay foundation, not a complete ecosystem.

## Integration

The field and executor are connected to `HumanSimulationSystem`: agents select a resource type through the utility planner, travel towards the nearest matching node, harvest only within interaction range, and transfer stock into camp storage. Resource-node stock is included in save format version 2. Version 1 saves remain accepted; when loading an older save, the default starter field is retained. Unity compilation and EditMode execution remain required.
