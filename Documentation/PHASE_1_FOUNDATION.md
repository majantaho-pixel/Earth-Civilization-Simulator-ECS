# Phase 1 — Unity Project Foundation

## Objective
Establish a deterministic, testable simulation core before introducing planetary rendering or human behaviour.

## Architecture
SimulationClock is a plain C# service. It converts real elapsed time into simulation time and has no scene-object dependency.

SimulationDriver is the Unity adapter. It advances the clock using Time.unscaledDeltaTime, so Unity's rendering time scale cannot silently change the simulation rate.

SimulationSettings is a ScriptableObject containing tunable clock and tick settings.

The clock publishes scheduled tick events. Future systems (needs, AI, environment, economy and population) will subscribe to simulation ticks rather than running every NPC on every rendered frame.

## Time calibration
- 1 real day = 86,400 real seconds.
- 1 game year = 365 game days.
- 1 game day = 86,400 / 365 = 236.712328... real seconds at 1x.
- Simulation time advances at 365 game-seconds per real second.
- Fast-forward multiplies this baseline.

The clock stores elapsed game seconds. Calendar conversion uses 365-day years and 30-day months, with a 5-day final month. A later calendar subsystem can replace this without changing clock consumers.

## Files
- Assets/ECS/Scripts/Core/SimulationClock.cs
- Assets/ECS/Scripts/Core/SimulationSettings.cs
- Assets/ECS/Scripts/Core/SimulationDriver.cs
- Assets/ECS/Scripts/Core/ECS.Core.asmdef

## Unity setup
1. Create a Unity 6 LTS 3D (URP) project.
2. Copy Assets/ECS into the project.
3. Wait for compilation.
4. Create an asset via Create → ECS → Simulation Settings.
5. Set Starting Speed Multiplier = 1, Tick Interval In Game Seconds = 3600, and Log Calendar Every N Ticks = 24.
6. Create an empty GameObject named ECS Simulation Root.
7. Add SimulationDriver and assign the settings asset.
8. Press Play. Console output should report the simulation date approximately once per simulated day.

## Test procedures
1. Baseline: at 1x, after 24 real hours the clock advances one in-game year. For a short test, compare elapsed game seconds with elapsed real seconds multiplied by 365.
2. Frame-rate independence: 10,000 updates of 0.01 seconds should match 100 updates of 1 second within floating-point tolerance.
3. Speed change: at 10x, time should advance ten times faster than at 1x.
4. Pause: at speed 0, elapsed simulation time must not change.
5. Invalid settings: negative tick interval or negative speed must be rejected.

## Known limitations
- No planet, human rendering, or autonomous AI is implemented in this phase.
- The 365-day calendar is a simulation convention, not an astronomical calendar.
- Unity compilation and Android profiling must be performed in the Unity editor and on target devices. A repository commit is not proof of a successful Unity build.
- SQLite, Jobs/Burst, terrain streaming and save migration are deferred until their owning subsystems are designed.
