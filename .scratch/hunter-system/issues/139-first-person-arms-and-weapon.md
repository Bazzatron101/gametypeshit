# 139: First-person arms and weapon

**What to build:** In first person, the hunter's arms holding their equipped weapon, swinging with every attack. From the developer, 2026-11-20: arms and weapon in view. ADR 0032.

**Read first:** ADR 0032, ADR 0013. `docs/agents/working-a-ticket.md`.

**Blocked by:** 138: A first-person camera and the switch

**Status:** done (play-test moved to ticket 169)

- [x] A first-person view of the hunter's arms, in their species' look and colours (ADR 0024)
- [x] The equipped weapon (ADR 0018) in hand, built from its gear look; changing weapon changes it
- [x] Swings for light and heavy attacks, a cast for skills (charging shown while held), and a dip for the dodge, all timed to the simulation's events
- [x] Bows draw and loose; staves and sceptres point and cast; fists and wraps punch
- [x] The view draws over the world without clipping into walls (NOT done: see the comment)
- [x] Placeholder arms and swings labelled "AI"

## Where to work

- Weapon looks: `Game/GearLooks.cs`, `Assets/Editor/GearLookSetup.cs`
- Species colours: `Game/SpeciesLooks.cs`
- Attack timing: simulation events in `Simulation/SimulationEvents.cs` (how `Game/PlayerView.cs` animates swings today)
- Placeholder art made in code, labelled "AI" (see `docs/agents/working-a-ticket.md`)

## Notes

**Decided (developer, 2026-11-22):** for the trial, one shared arm shape tinted with each species' colours. Per-species arms only if first person is kept.

## Comments

**2026-11-22 (agent):** Built `FirstPersonArms` (added to the camera, shown only in first person): two placeholder arms (one shape, tinted with the hunter's colour), the worn weapon in the right hand (from its gear look, else the stand-in; changing weapon changes it), and motion from the simulation's events: a slash for light and heavy attacks (heavy larger), a punch for fists, a kick back for ranged weapons (bows, staves, sceptres), a thrust for a skill, a pull back while a skill charge is held, and a dip for the dodge. All made in code and named `_AI`.
- **Not done: "without clipping into walls".** The arms ride on the main camera at about half a metre, so a wall closer than that will cut through them. A proper fix draws them with a second camera that clears depth (a layer and URP camera stacking); I did not do it blind because it changes the render setup. A bow does not show a separate draw pose, only the kick on release.
- Test: `GreyboxCameraTest` (PlayMode). Not seen by eye.

**2026-12-04 (developer, recorded by agent):** The clipping box moved to its own ticket: 158.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 169.
