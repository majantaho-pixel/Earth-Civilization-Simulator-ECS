# Phase 14 — Player control modes and simulation HUD

## Delivered in source

- Added three explicit control modes: Observer, God Mode and Human Mode.
- Added selected-human identity and next-human selection.
- Added camera focus on the selected human.
- Added simulation pause/resume and speed multipliers.
- God Mode can rename or spawn settlers, grant stored resources, reset the selected human's basic needs, adjust global sea level/climate/vegetation/resource regeneration and queue Shelter/Farm/Storehouse/Workshop construction by tapping the planet surface.
- God Mode placement uses the approximate offline land mask, generated mesh surface normal, minimum spacing and settlement build radius; the resulting construction stores a spherical surface position and the visual presenter uses it.
- Autonomous recommended construction pauses while God Mode is active so manual placement can be queued.
- Human Mode accepts a tap/click on the planet surface as a movement destination for the selected human; manual movement follows a spherical interpolation path and is interrupted when hunger or thirst becomes critical.
- Added a compact runtime HUD exposing mode, population, civilization era, selected human, pause/speed, selection and focus controls, plus God Mode actions.
- Wired the control system and HUD into the Editor demo-scene bootstrapper.

## Scope and limitations

This is an initial control layer, not a finished game interface. Human Mode movement currently uses a direct world-space destination and straight-line movement; it does not use terrain-aware pathfinding, collision avoidance, animation or a full third-person controller. The HUD uses Unity IMGUI as a temporary touch/mouse-friendly prototype, not a polished responsive UI Toolkit/UGUI layout. God Mode remains a prototype: environmental edits are global procedural parameters, building water checks use approximate continent silhouettes, and it does not include local terrain sculpting, full weather simulation, diplomacy editing, production-grade building prefabs or complete entity management.

## Validation

Code is committed. Unity scene generation, input testing, UI interaction, compilation and Android touch testing remain to be performed in Unity 6.
