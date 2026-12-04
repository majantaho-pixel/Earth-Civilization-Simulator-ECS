# Earth Civilization Simulator (ECS)

Modular, offline-first planetary civilization simulation for Unity 6 LTS, C#, URP and Android.

**This repository is intended to become the Unity game source project, not the earlier React/Three.js web prototype.**

## Status
- [x] Master design requirements captured
- [x] Phase 1 foundation architecture and simulation clock
- [ ] Unity editor project generation and URP scene validation
- [ ] Phase 2 planetary world and camera
- [ ] Phase 3 terrain and biome systems
- [ ] Phase 4 human entities and autonomous AI
- [ ] Phases 5–14: population, settlements, economy, civilization, modes, nature, saves and Android optimization

## Layout
Assets/ECS/Scripts contains Core, Planet, Environment, Humans, Population, Civilization, Economy, GameModes, Camera, UI and SaveSystem modules. Documentation contains phase design and setup instructions.

## Phase 1 setup
1. Install a Unity 6 LTS editor through Unity Hub.
2. Create a 3D (URP) project named EarthCivilizationSimulator.
3. Close Unity and copy this repository's Assets/ECS folder into that project.
4. Reopen Unity and allow scripts to compile.
5. Create an ECS Simulation Settings asset using Create → ECS → Simulation Settings.
6. Create an empty GameObject named ECS Simulation Root, attach SimulationDriver and assign the settings asset.
7. Enter Play Mode and check the Console for simulation calendar ticks.

The exact Unity editor patch version should be selected and recorded when the project is created; this repository does not guess a patch version.

## Time rule
At 1x, one real-world day advances exactly one in-game year (365 in-game days). The clock uses a fixed simulation-step accumulator; render frame rate does not define simulation time.

## Engineering rules
- Simulation logic stays separate from rendering and UI.
- Core gameplay must not require network access.
- Do not update every NPC on every rendered frame.
- Population conversions must conserve identities and population totals.
- Never describe unimplemented systems as complete.
- Each phase requires integration instructions and reproducible tests.

See Documentation/PHASE_1_FOUNDATION.md.
