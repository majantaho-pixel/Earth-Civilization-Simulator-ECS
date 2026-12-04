# Phase 2 — Planet and Camera Foundation

## Objective
Provide a deterministic spherical terrain mesh and a camera that can orbit, pan, zoom toward the pointer, and focus on clicked world objects.

## Components
- PlanetSettings: ScriptableObject controlling radius, mesh resolution, terrain amplitude, noise scale and seed.
- PlanetMeshGenerator: creates a finite UV sphere mesh and matching collider.
- PlanetaryCameraController: mouse and touch navigation, cursor-directed zoom, and double-click/tap focus.

## Setup
1. Ensure the ECS.Core and ECS.Planet assembly definitions compile.
2. Create a Planet Settings asset using Create → ECS → Planet Settings.
3. Create an empty GameObject named Planet; add MeshFilter, MeshRenderer, MeshCollider and PlanetMeshGenerator.
4. Assign the Planet Settings asset. Assign a URP-compatible material to Surface Material.
5. Create a Camera outside the Planet hierarchy. Add PlanetaryCameraController.
6. Set the camera initial position approximately (0, 0, -1300) for the default radius and ensure its near clip plane is small enough for local zoom.
7. Ensure the Planet layer is included in the camera controller's Focus Mask.
8. Enter Play Mode. Drag with left mouse to orbit, right/middle drag to pan, wheel to zoom toward the cursor, and double-click terrain to focus. On touch devices, drag to orbit and pinch to zoom/pan.

## Limitations — not yet a finished Earth
The current mesh is a procedural spherical elevation prototype, not real Earth geography. It does not yet contain authored continents, hydrology, biome maps, terrain chunk streaming, vegetation, collision LOD, or atmospheric rendering. Those are subsequent Planet and Environment tasks. Unity editor compilation and device profiling remain mandatory.
