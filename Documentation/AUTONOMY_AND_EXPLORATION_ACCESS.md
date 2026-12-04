# Autonomy and Character Exploration Access

## Architecture invariants

- `SimulationDriver` and `SimulationClock` remain the authority for civilization time.
- Entering, leaving or exhausting Character Exploration never changes the civilization clock or simulation speed.
- The player remains a human record in `HumanSimulationSystem`; the population loop processes player work separately but does not skip or suspend the other residents.
- The default generated demo starts in Civilization Overview. Overview access is free and does not depend on exploration allowance or advertising.
- NPC knowledge diffusion belongs to the tick-driven advanced-world simulation. Direct player conversations remain initiated by the player.

## Exploration access ledger

`CharacterExplorationAccessSystem` stores two independent balances in local PlayerPrefs:

- Daily free balance: 300 seconds, refreshed no more frequently than once per 24 hours.
- Rewarded balance: persistent across daily resets and consumed only after the free balance is exhausted.
- Reward grants for completed rewarded ads: first = 180 seconds, second = 180 seconds, third = 240 seconds. The cumulative reward is 3, 6, then 10 minutes.
- At most three rewarded completions are accepted between daily resets.
- Only active first-person gameplay consumes time. The timer stops when the player leaves first-person mode, the app loses focus or is backgrounded, the game pause control is active, Unity time scale is zero, or a loading screen is marked active.
- Remaining balances are saved periodically and on pause, focus loss and application quit. Unused rewarded time is retained. Unused daily free time is replaced by the next daily allowance.

The daily reset uses a persisted UTC high-water mark and a 24-hour minimum interval. Backward clock movement cannot move the stored clock backwards. This is **best-effort local tamper resistance only**: a modified client or deliberate forward clock changes can still defeat an offline-only clock. Strong anti-tamper requires a trusted backend clock and account/device entitlement service, which would change the offline-first design.

## Rewarded-ad integration boundary

No advertising SDK or paid dependency is added. The access system exposes an opt-in begin/cancel/completion boundary for a future Google AdMob Rewarded adapter. The adapter must call `CompleteRewardedAd(true)` only after the provider verifies completed reward eligibility; unavailable, skipped, failed or unverified ads must call the failure path or cancel. The current repository does **not** yet present an actual AdMob ad, perform server-side verification, or expose a finished ad-consent UI. Until that adapter is implemented, rewarded minutes cannot be earned through a real ad; the game remains playable using the daily free allowance.

## Mobile and asset constraints

The existing URP package dependency and mobile touch controller are preserved. LOD, texture compression, streaming, pooling, adaptive quality, asset-size budgeting and per-device profiling remain production tasks; the 3–4 GB install target and 4 GB RAM minimum are not verified by source inspection. No third-party asset was added in this increment, so no new asset licence is being asserted.

## Verification status

EditMode test source covers the deterministic reward schedule and balance-consumption arithmetic. The tests have not been executed in Unity in this environment. The editor-independent GitHub validation workflow can check project structure and C# delimiter balance, but it does not compile C# or verify Unity runtime behavior. Android background/resume, persistence, memory, graphics quality, package size and device performance still require a real Unity Android build and physical-device testing.
