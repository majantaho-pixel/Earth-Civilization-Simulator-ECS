# Phase 5 — Human action execution and starter resources

## Delivered in source

- Added a shared, finite starter camp resource pool for food, water and wood.
- Added a deterministic action executor for eating/foraging from shared food stock, drinking from shared water stock, resting, social recovery and wood gathering.
- Connected the utility-AI decision to action execution on each simulation tick.
- Need accumulation now scales with elapsed in-game hours; it no longer adds a fixed amount regardless of tick duration.
- Food and water stocks have small abstract regeneration rates and configurable capacities.
- Severe hunger or thirst causes health loss; stable basic needs permit slow recovery.

## Deliberate limits

This is a simulation prototype, not yet a physically embodied world. Resources are shared camp values: there are no resource nodes, inventories, distance checks, pathfinding, harvesting animations, tool requirements, spoilage, weather effects or settlement storage. The action executor does not yet implement construction, reproduction, family care, disease, combat or death events. The starter ecosystem regeneration values are gameplay placeholders, not ecological measurements.

## Integration

The existing HumanSimulationSystem automatically creates the two founders and now exposes its Resources pool for inspection. No additional scene component is required. Keep the HumanSimulationSystem connected to the active SimulationDriver.

## Acceptance checks for the next Unity test pass

1. At 1x, need values change according to elapsed game hours, not number of rendered frames.
2. Selecting SeekFood or SeekWater consumes the corresponding finite stock and reduces the matching need.
3. Sleep/Rest lowers fatigue; Socialize lowers social pressure; Gather increases wood.
4. Empty stocks cannot become negative.
5. Health declines under sustained severe hunger/thirst and remains bounded between 0 and 100.

Unity compilation and runtime verification are still required in the actual Unity 6 editor.
