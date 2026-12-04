# Phase 7 — Local world persistence

## Delivered in source

- Added versioned JSON save data for simulation time, speed, human records, family links, shared camp resources, spatial resource nodes, settlement/buildings, technology, market transactions and the current extended-world slice (nations, diplomacy, wildlife and God Mode parameters).
- Added restore support to the simulation clock, including its tick accumulator and tick count.
- Added population restoration and time-baseline reset so the first post-load tick does not age humans by the entire saved session.
- Added a local save system using Unity's persistent data directory.
- The save system loads an existing save on startup, auto-saves at a configurable real-time interval (default 120 seconds), and saves when the application pauses or quits.
- Save format 7 accepts versions 1–7, preserves a previous save as `.bak`, recovers from a damaged primary save, and normalizes missing extended-world lists and invalid environment values.
- The demo HUD exposes manual SAVE WORLD and LOAD WORLD actions; after restoring population data, the first-person controller rebinds to the restored player record.
- Manual SaveNow and LoadNow methods are exposed to the in-game HUD.

## File location

The save file is stored as:

earth_civilization_save.json

inside Application.persistentDataPath. On Android this is the app's private persistent storage area; the exact absolute path is assigned by Unity at runtime.

## Deliberate limits

This milestone persists the implemented simulation slice, not the entire future game. Planet/camera presentation state, detailed terrain tiles, weather, transport, military units, complete production chains and all future world systems are not yet represented. There is no multi-slot manager, cloud backup or encryption. A malformed/unsupported save is reported and the running session is retained; a previous valid save is used when available.

## Scene integration

Add HumanSaveSystem to the simulation root. It automatically finds SimulationDriver, HumanSimulationSystem and HumanFamilySystem if not assigned. The component loads an existing save after scene Start methods have run, then auto-saves periodically and on application pause/quit.

Unity editor compilation, Android filesystem verification and runtime save/load tests remain required.
