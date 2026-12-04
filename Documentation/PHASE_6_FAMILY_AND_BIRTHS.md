# Phase 6 — Basic family formation and births

## Delivered in source

- Added partner, parent, courtship, pregnancy and birth-cooldown fields to each human record.
- Added a clock-driven family simulation.
- Adult male/female agents at the same starter camp can form a persistent pair bond after 30 in-game days.
- Eligible paired adults can conceive using a low per-game-day gameplay probability.
- Pregnancy advances in simulation time; a child is added after 270 in-game days with mother/father IDs and inherited starting personality variation.
- Birth cooldown and basic health/nutrition gates prevent immediate repeated pregnancies.

## Deliberate limits

This is an abstract population-growth prototype, not a realistic reproductive biology model. It has no menstrual cycle, genetics, inherited traits, fertility variation, consent/social relationship model, pregnancy complications, infant mortality, childcare workload, family household, surnames, adoption, or multi-generation demographic balancing. Pair formation is based on co-location and elapsed time at the starter camp, not on rendered interaction or a rich relationship system. Names are temporary generated labels.

## Scene integration

1. Keep HumanSimulationSystem on the simulation root.
2. Add HumanFamilySystem to the same root. It will find the active HumanSimulationSystem and SimulationDriver automatically; you may also assign them explicitly in the Inspector.
3. Add HumanSaveSystem to the same root if local persistence is required.
4. Run in Play Mode and inspect the Humans collection at runtime.

The system intentionally uses the same simulation clock as the human needs/action loop. Unity compilation and runtime tests remain required.
