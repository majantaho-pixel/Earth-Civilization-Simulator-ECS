# Phase 7 — Local world persistence

## Delivered in source

- Added versioned JSON save data for simulation time, speed, human records, family links and shared camp resources.
- Added restore support to the simulation clock, including its tick accumulator and tick count.
- Added population restoration and time-baseline reset so the first post-load tick does not age humans by the entire saved session.
- Added a local save system using Unity's persistent data directory.
- The save system loads an existing save on startup, auto-saves at a configurable real-time interval (default 120 seconds), and saves when the application pauses or quits.
- Manual SaveNow and LoadNow methods are exposed for later UI integration.

## File location

The save file is stored as:

earth_civilization_save.json

inside Application.persistentDataPath. On Android this is the app's private persistent storage area; the exact absolute path is assigned by Unity at runtime.

## Deliberate limits

This milestone persists only the systems currently implemented: clock, human records, partner/parent/pregnancy state, and the starter resource pool. It does not yet save planet generation settings, camera state, terrain edits, settlements, buildings, technology, diplomacy, military, wildlife, or player settings. There is no multi-slot manager, cloud backup, encryption, migration beyond version rejection, or in-game save UI. A malformed/unsupported save is reported and the running session is retained.

## Scene integration

Add HumanSaveSystem to the simulation root. It automatically finds SimulationDriver, HumanSimulationSystem and HumanFamilySystem if not assigned. The component loads an existing save after scene Start methods have run, then auto-saves periodically and on application pause/quit.

Unity editor compilation, Android filesystem verification and runtime save/load tests remain required.
