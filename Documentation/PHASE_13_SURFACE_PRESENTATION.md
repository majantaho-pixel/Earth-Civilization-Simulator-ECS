# Phase 13 — Surface-aligned world presentation

## Delivered in source

- Exposed the configured planet radius from the procedural planet generator.
- Founder and settlement spawn positions now raycast against the generated planet mesh and use the actual surface point rather than the planet centre or an assumed base radius.
- Starter food, water and woodland nodes are generated relative to the same surface origin.
- The settlement centre is initialized at the surface origin.
- Added a runtime visual presenter that creates lightweight capsule placeholders for humans, coloured sphere markers for finite resource nodes and cube placeholders for completed settlement buildings.
- The Editor demo-scene bootstrapper now wires the visual presenter to the human simulation and planet.

## Scope and limitations

These are debug-quality primitive placeholders, not final character art, skeletal animation, vegetation, building models, selection UI, nameplates, or a production rendering pipeline. Movement is still local straight-line movement and does not conform to spherical terrain over long distances. The starter camp is a small local surface patch, not a globally distributed settlement system. The visual presenter creates objects at runtime and has not been profiled on Android.

## Validation

Source changes and a resource-origin test are committed. Visual inspection, shader/material verification, Unity compilation, EditMode tests and Android performance checks remain outstanding.
