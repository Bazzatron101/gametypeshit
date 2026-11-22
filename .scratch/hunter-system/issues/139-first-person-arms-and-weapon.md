# 139: First-person arms and weapon

**What to build:** In first person, the hunter's arms holding their equipped weapon, swinging with every attack. From the developer, 2026-11-20: arms and weapon in view. ADR 0032.

**Read first:** ADR 0032, ADR 0013. `docs/agents/working-a-ticket.md`.

**Blocked by:** 138: A first-person camera and the switch

**Status:** ready-for-agent

- [ ] A first-person view of the hunter's arms, in their species' look and colours (ADR 0024)
- [ ] The equipped weapon (ADR 0018) in hand, built from its gear look; changing weapon changes it
- [ ] Swings for light and heavy attacks, a cast for skills (charging shown while held), and a dip for the dodge, all timed to the simulation's events
- [ ] Bows draw and loose; staves and sceptres point and cast; fists and wraps punch
- [ ] The view draws over the world without clipping into walls
- [ ] Placeholder arms and swings labelled "AI"

## Where to work

- Weapon looks: `Game/GearLooks.cs`, `Assets/Editor/GearLookSetup.cs`
- Species colours: `Game/SpeciesLooks.cs`
- Attack timing: simulation events in `Simulation/SimulationEvents.cs` (how `Game/PlayerView.cs` animates swings today)
- Placeholder art made in code, labelled "AI" (see `docs/agents/working-a-ticket.md`)

## Notes

**Decided (developer, 2026-11-22):** for the trial, one shared arm shape tinted with each species' colours. Per-species arms only if first person is kept.
