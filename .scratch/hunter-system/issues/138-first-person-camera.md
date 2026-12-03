# 138: A first-person camera and the switch

**What to build:** A first-person camera beside the third-person one, with a key and a setting to switch. From the developer, 2026-11-20: "can we make a first person mode"; a toggle for now ("ill decide which one I was to go for"), usable everywhere. ADR 0032.

**Read first:** ADR 0032, ADR 0013. `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 169)

- [x] A first-person camera at the hunter's eye height, set per species (ADR 0024), turning with mouse or right stick like the third-person one
- [x] V switches between the two at any time outside menus; a setting picks the starting camera; the choice is saved in the player's settings
- [x] In first person the local hunter's head and body are hidden from their own camera; everyone else still sees them
- [x] Works everywhere: towns, the overworld, mounted, and in gates, combat included
- [x] Movement stays camera-relative; menus free the cursor as today
- [x] Dodges, knock-backs and mounts move the first-person camera smoothly (no jarring snaps)
- [x] Soft lock-on for light and heavy attacks works the same in both modes
- [x] Tests: the switch keeps aim and movement working in both modes (PlayMode)

## Where to work

- Camera: `Game/ThirdPersonCamera.cs` (keep it; add a first-person mode or a sibling component sharing its menu and cursor handling), `Game/CameraMath.cs`
- Hiding the local body: `Game/PlayerView.cs`, `Game/CharacterLooks.cs`
- Input and aim: `Game/LocalInputCommandSource.cs` (reads the camera's yaw)
- Settings: there is no settings screen yet; keep the choice in `PlayerPrefs` and add a toggle to the Escape menu (`Game/EscapeMenu.cs`)
- Tests: `GreyboxCameraTest` (PlayMode), `CameraMathTest`

## Notes

**For the decision (ADR 0032):** check telegraphs, boss attacks and the perfect dodge feel fair in first person; note what needs changing if first person is kept.

**Decided (developer, 2026-11-22):** first person is allowed on a mount too; the switch works everywhere.

## Comments

**2026-11-22 (agent):** Built into `ThirdPersonCamera` (same cursor and menu handling): V or the Escape menu's Camera button switches; the choice is saved in `PlayerPrefs` and starts the next game. In first person the camera sits at `EyeHeight` above the hunter's feet, rotation is the same yaw and pitch (pitch to 80 degrees either way), and the local hunter's renderers are set to cast shadows only, so they are not drawn from their own eyes while everyone else still sees them. Eye height is per species (`SpeciesDefinition.EyeHeight`: kangaroo 1.9 down to 1.0 for the sugar glider and platypus, my guesses to tune). Aim, soft lock-on and camera-relative movement read the camera's yaw, so they need no change. Test: `GreyboxCameraTest` (PlayMode).
- Not checked by eye: the feel in towns, mounted, and in gates; the vertical follow reuses the third-person camera's gentle height follow, so a jump is smoothed rather than jarring. Dodge and knock-back snaps depend on the views moving smoothly; not seen. The notes for ADR 0032's decision (telegraphs, boss attacks, perfect dodge in first person) need playing.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 169.
