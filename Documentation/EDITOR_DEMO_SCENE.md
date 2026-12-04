# Editor demo-scene bootstrapper

## Purpose

The Unity Editor menu item Tools → ECS → Create Demo Scene creates a starter scene and the required ScriptableObject assets. It reduces manual Inspector wiring for the implemented foundation systems.

## Creates

- Simulation Settings and Planet Settings assets
- A simple URP Lit planet material (with Standard shader fallback)
- A procedural spherical planet object with mesh filter, renderer, collider and generator
- A main camera with PlanetaryCameraController
- A simulation root with SimulationDriver, HumanSimulationSystem, HumanFamilySystem and HumanSaveSystem
- The scene at Assets/ECS/Scenes/ECS_Demo.unity

## Important boundary

This is a starter integration scene, not the finished game. The planet remains a noisy UV sphere without Earth-authentic continents, ocean masks, rivers, cities, vegetation or detailed terrain. Human activity is still an abstract camp simulation rather than visible animated people. The menu command must be run inside the Unity Editor after the Assets/ECS folder has been imported into a Unity 6 LTS URP project.
