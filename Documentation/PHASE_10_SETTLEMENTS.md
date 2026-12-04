# Phase 10 — Settlement construction and basic production

## Delivered in source

- Added a serializable settlement model with a unique identity, display name and world-space centre.
- Added Shelter, Storehouse, Farm and Workshop building definitions with material and labour recipes.
- Construction requires at least two settlers, sufficient wood and no other active construction project.
- Wood is deducted when construction is commissioned; worker-hours advance the project.
- Completed shelters increase housing capacity; farms generate food; storehouses increase the food storage ceiling.
- Added EditMode tests for prerequisites, material costs, construction progress, project exclusivity and production.

## Scope and limits

This is a deterministic settlement rules layer. Buildings are data records, not rendered 3D structures; no placement validation, terrain foundation, worker animation, tool system, logistics, repair, ownership, jobs or building upgrades exist yet. Production is a first-pass constant-rate model without seasons, soil, irrigation, crop failure or labour allocation. The model must be integrated into the live human tick and complete-world save before it can be considered a playable settlement system.

## Validation

Unity compilation and EditMode execution are required in the Unity 6 editor.
