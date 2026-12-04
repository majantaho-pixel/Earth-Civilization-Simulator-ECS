# Phase 8 — Evidence-gated technology progression

## Delivered in source

- Added a technology catalog spanning the first Stone Age and early settled eras: stone tools, controlled fire, basic shelter, cultivation, pottery, bronze working and iron working.
- Each technology declares a minimum population, research-point cost, wood cost and prerequisite technologies.
- Research cannot begin until population, prerequisites and stored-material requirements are satisfied.
- Material cost is deducted when research begins; progress is bounded by the defined research cost.
- Civilization era is derived from completed technologies. Elapsed time alone never advances an era.
- Added EditMode tests for era gating, population/prerequisite checks, completion and invalid research input.

## Important integration boundary

This is a progression rules layer, not yet a complete research gameplay loop. Research points are supplied through the public AddResearchPoints API; no researcher profession, knowledge-sharing network, discovery event, school, laboratory, UI or save/load integration exists yet. The wood cost is a prototype material gate, not a balanced economic model. The current catalog deliberately stops at iron working until settlement production and material systems are implemented.

## Unity validation

Run the EditMode suite in Unity 6. Source files and tests have been authored, but compilation and test execution have not been performed in this environment.
