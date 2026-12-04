# Phase 9 — Spatial resource nodes and human world actions

## Delivered in source

- Added finite world resource nodes for food, water and wood.
- Nodes have unique IDs, positions, finite stocks, capacities, regeneration rates, harvest rates and interaction radii.
- Added nearest-node lookup by resource kind and search radius.
- Added deterministic agent movement towards a selected node using elapsed simulation hours.
- Harvesting occurs only within the node's interaction radius and transfers resources into finite camp food/water stores or wood stock.
- Added EditMode tests for nearest-node selection, stock bounds, regeneration caps, movement-before-harvest and invalid inputs.

## Scope and limits

The starter nodes currently use local prototype coordinates around the founders. They are not yet projected onto the spherical planet, generated from biome/resource maps, visible as 3D objects, or affected by seasons and ecology. Movement is direct linear movement, not NavMesh/pathfinding or terrain-aware navigation. Camp storage is not yet a building or inventory system. The system is a deterministic gameplay foundation, not a complete ecosystem.

## Integration

The field and executor are standalone components at this stage. The next integration step is to connect them to HumanSimulationSystem, save/load, settlement storage and biome placement in a Unity scene. Unity compilation and EditMode execution remain required.
