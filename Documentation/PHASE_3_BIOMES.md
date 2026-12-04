# Phase 3 — Biome Classification Foundation

## Objective
Introduce a deterministic biome vocabulary and a climate-driven classification function that later terrain, vegetation, wildlife and resource systems can share.

## Files
- Assets/ECS/Scripts/Planet/BiomeType.cs
- Assets/ECS/Scripts/Planet/PlanetBiomeClassifier.cs

## Inputs
Classifier inputs are normalized values in [0,1]:
- latitude01: absolute normalized latitude (0 equator, 1 pole)
- elevation01: normalized height relative to the configured sea-level convention
- moisture01: normalized soil/precipitation moisture
- temperature01: normalized mean temperature

## Integration
Call PlanetBiomeClassifier.Classify from a future climate/terrain sampling layer. Use GetRepresentativeColor for debug visualization only; production terrain materials should use a proper URP shader and biome texture/vertex data.

## Test cases
- elevation below 0.46 returns Ocean.
- high elevation returns Mountain or Ice depending on temperature.
- hot and dry input returns Desert.
- hot and wet input returns TropicalForest.
- temperate moderate moisture returns TemperateForest.

## Limitations
This is a first-pass ruleset, not a coupled global circulation model. It does not calculate precipitation, ocean currents, axial tilt, seasonal weather or realistic Earth landmasses. Do not use these classifications as validated climate science.
