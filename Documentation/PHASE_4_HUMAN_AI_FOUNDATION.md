# Phase 4 — Human AI Foundation (Initial Slice)

## Objective
Create persistent individual human data and a deterministic utility-scoring decision layer, driven by simulation ticks rather than rendered frames.

## Implemented in this slice
- Human identity, name, biological sex, age and world position.
- Life-stage classification from age.
- Needs: hunger, thirst, fatigue, safety and social connection.
- Personality parameters: curiosity, sociability, caution and industriousness.
- Utility scores for seeking food/water, sleep, fleeing, socializing, exploring and gathering.
- Optional two-founder bootstrap with one male and one female agent.
- Tick-driven needs and age progression.

## Files
- Assets/ECS/Scripts/Humans/ECS.Humans.asmdef
- Assets/ECS/Scripts/Humans/HumanAgent.cs
- Assets/ECS/Scripts/Humans/UtilityAiPlanner.cs
- Assets/ECS/Scripts/Humans/HumanSimulationSystem.cs

## Unity setup
1. Ensure ECS.Core and ECS.Humans assemblies compile.
2. Add HumanSimulationSystem to the ECS Simulation Root object.
3. Assign the SimulationDriver reference, or leave it empty to auto-find one.
4. Keep Create Two Founders enabled for the origin scenario.
5. Enter Play Mode and inspect the Humans property in the component debugger.

## Honest scope boundary
This is an AI/data foundation, not yet complete human behaviour. Agents do not yet navigate, animate, perceive objects, consume real world food/water, chop trees, craft, build shelters, form relationships, reproduce, raise children, die, or learn persistent knowledge. The current needs update is intentionally a simulation prototype until resource/action execution exists. Do not present these as implemented.

## Next required implementation
1. World query interfaces for food, water, shelter, danger and nearby agents.
2. Goal/action planner with action preconditions, progress, interruption and outcomes.
3. Navigation/pathfinding over streamed terrain.
4. Character presentation, animation controller and interaction/inspection API.
5. Family graph, pregnancy, birth, child dependency and mortality.
6. Memory, knowledge transfer and skill progression.
7. Individual-to-aggregate population conversion with identity and count conservation.
