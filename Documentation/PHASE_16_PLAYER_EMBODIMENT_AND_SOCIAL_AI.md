# Phase 16 — Embodied Player, Social Interaction and Knowledge Exchange

## Player fantasy
The player is a persistent human resident of the simulation, not a detached camera. The player has a HumanAgent identity and participates in the population. The player can switch between planetary observer controls and first-person embodiment.

## Controls in the prototype
- V: enter/leave first-person mode.
- WASD: walk across the spherical surface.
- Mouse: look around.
- Space: jump.
- T: teleport to the surface point at the centre of the view.
- Android landscape controls: floating circular joystick on the left; drag/look pad on the right; dedicated TALK, WORK and JUMP buttons.
- Touch look sensitivity and movement speed have on-screen sliders and are persisted locally. Desktop mouse sensitivity remains separately configured in the component.
- Movement input uses a short SmoothDamp response to avoid abrupt starts/stops; Android targets 60 FPS as a requested frame rate (not a guaranteed device frame rate).
- First-person mode hides the observer command panel and disables its tap-to-move handler, preventing the world HUD from covering or misreading joystick input. Dialogue feedback is positioned above the movement/action controls.
- Sensitivity and speed changes are written to PlayerPrefs when the app pauses, quits or the controller is destroyed, not on every slider-drag frame.
- Placeholder human/resource/building visuals are synchronized at a configurable 0.12-second interval rather than every rendered frame to reduce mobile CPU overhead.
- E: speak with the nearest person in interaction range.
- F: join the nearby person's current work activity.

## Implemented foundations
- Persistent player-controlled HumanAgent identity in the population and save data.
- First-person camera, spherical surface movement, radial gravity/jump prototype, and visible first-person hand/forearm placeholders.
- Teleport-to-surface API and centre-screen raycast teleport input.
- Proximity conversation that reports an agent's current activity and one known fact.
- Bounded per-agent fact memory, distinct starter facts for founders, and bidirectional knowledge exchange.
- Completed research discoveries are recorded in the knowledge of participating researchers, then can spread through nearby social exchanges.
- NPCs periodically exchange known facts with nearby living agents.
- Player work participation copies a nearby worker's activity state.
- AI scheduling skips player-controlled agents so autonomous planning does not overwrite direct player control.
- First-person camera mode disables planetary orbit controls; V returns to observer camera controls.

## Important limits
- The dialogue system is deterministic and fact-grounded, not an LLM or open-ended natural-language conversation; NPC-to-NPC exchange currently transfers facts rather than generating audible or fully animated dialogue.
- Knowledge items are simple strings; no scientific evidence graph, source citations, uncertainty model or peer-review system yet.
- Work participation currently joins an activity state; detailed first-person tools, hand animations, object manipulation, crafting and shared work progress remain future phases.
- Hands are primitive placeholders, not realistic arms/hands. The player body is intentionally hidden in first person.
- Surface movement is a prototype and does not yet provide collision-aware terrain navigation, slopes, stairs, building interiors or vehicles.
- Teleport works to a visible surface point under the screen centre and through the public surface-projection API; a full world-map destination picker and teleport-to-interior system are not yet implemented.
- Teleport currently targets the visible planet collider, not arbitrary interiors or inaccessible coordinates.
- The dual-touch joystick and sliders are implemented as a functional first-pass IMGUI overlay; visual polish, accessibility remapping, safe-area adaptation and device-specific tuning still require on-device testing.
- The joystick uses a floating touch origin: press anywhere in the lower-left movement zone, then drag within the circular range. The right side uses drag-to-look, with the lower-right action-button area excluded.

## Acceptance tests and validation
Source-level tests are planned for player identity, teleport surface projection, dialogue range and knowledge exchange. Unity compilation, play-mode testing, animation validation, Android touch testing and performance profiling have not been performed.
