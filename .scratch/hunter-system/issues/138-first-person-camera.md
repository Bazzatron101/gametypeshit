# 138: A first-person camera and the switch

**What to build:** A first-person camera beside the third-person one, with a key and a setting to switch. From the developer, 2026-11-20: "can we make a first person mode"; a toggle for now ("ill decide which one I was to go for"), usable everywhere. ADR 0032.

**Read first:** ADR 0032, ADR 0013. `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] A first-person camera at the hunter's eye height, set per species (ADR 0024), turning with mouse or right stick like the third-person one
- [ ] V switches between the two at any time outside menus; a setting picks the starting camera; the choice is saved in the player's settings
- [ ] In first person the local hunter's head and body are hidden from their own camera; everyone else still sees them
- [ ] Works everywhere: towns, the overworld, mounted, and in gates, combat included
- [ ] Movement stays camera-relative; menus free the cursor as today
- [ ] Dodges, knock-backs and mounts move the first-person camera smoothly (no jarring snaps)
- [ ] Soft lock-on for light and heavy attacks works the same in both modes
- [ ] Tests: the switch keeps aim and movement working in both modes (PlayMode)

## Where to work

- Camera: `Game/ThirdPersonCamera.cs` (keep it; add a first-person mode or a sibling component sharing its menu and cursor handling), `Game/CameraMath.cs`
- Hiding the local body: `Game/PlayerView.cs`, `Game/CharacterLooks.cs`
- Input and aim: `Game/LocalInputCommandSource.cs` (reads the camera's yaw)
- Settings: there is no settings screen yet; keep the choice in `PlayerPrefs` and add a toggle to the Escape menu (`Game/EscapeMenu.cs`)
- Tests: `GreyboxCameraTest` (PlayMode), `CameraMathTest`

## Notes

**For the decision (ADR 0032):** check telegraphs, boss attacks and the perfect dodge feel fair in first person; note what needs changing if first person is kept.

**Decided (developer, 2026-11-22):** first person is allowed on a mount too; the switch works everywhere.
