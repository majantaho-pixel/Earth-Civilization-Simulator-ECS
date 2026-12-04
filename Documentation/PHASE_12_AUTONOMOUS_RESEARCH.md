# Phase 12 — Autonomous technology research

## Delivered in source

- Technology progression is now serializable and can be included in Unity JSON saves.
- The simulation automatically selects the next technology whose population and prerequisite requirements are met.
- One healthy, adequately rested settler is assigned to research while a technology is active.
- Research points are accumulated from the assigned settler's simulation work-hours and unlock the technology at its defined threshold.
- Settlers are directed to gather wood when the next eligible technology requires materials that are not currently stored.
- Save format advanced to version 5; versions 1 through 4 remain accepted by the loader. A migration shifts legacy local coordinates onto the generated planet surface.
- Added EditMode coverage for automatic technology selection and material gates.

## Scope and limitations

This is a small rules-driven research loop, not a full scientific institution model. Research does not yet require schools, laboratories, writing, specialist professions, knowledge diffusion, experimentation, resource-specific industrial inputs or technology-dependent production. The current catalog reaches early Iron Working only. Era unlocks do not yet transform building recipes, equipment, governance or world appearance.

## Validation

Code and tests are committed to the repository. Unity 6 compilation, EditMode execution and long-duration simulation testing are still required.
