# Phase 10 — Settlement construction and basic production

## Delivered in source

- Added a serializable settlement model with a unique identity, display name and world-space centre.
- Added Shelter, Storehouse, Farm and Workshop building definitions with material and labour recipes.
- Construction requires at least two settlers, sufficient wood and no other active construction project.
- The live human tick automatically prioritizes the first Shelter, then a Farm once population reaches four, then a Storehouse at six; the project is commissioned only when its wood cost is available.
- Settlers automatically gather the wood required for the next recommended building, using the starter woodland node when stock is insufficient.
- The live human tick assigns eligible, adequately fed/rested settlers to the active construction project; labour is accumulated from simulation time.
- Settlement state is persisted in save format version 3, while versions 1 and 2 remain loadable.
- Wood is deducted when construction is commissioned; worker-hours advance the project.
- Completed shelters increase housing capacity; farms generate food; storehouses increase the food storage ceiling.
- Added EditMode tests for prerequisites, material costs, construction progress, project exclusivity and production.

## Scope and limits

This is a deterministic settlement rules layer. Buildings are data records, not rendered 3D structures; no placement validation, terrain foundation, worker animation, tool system, logistics, repair, ownership, jobs or building upgrades exist yet. Production is a first-pass constant-rate model without seasons, soil, irrigation, crop failure or labour allocation. The model is integrated into the live human tick and versioned save, but still lacks placement UI, visual buildings and a complete settlement economy.

## Validation

Unity compilation and EditMode execution are required in the Unity 6 editor.
