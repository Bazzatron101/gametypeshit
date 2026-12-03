# 158: First-person arms stop clipping through walls

**What to build:** In first person, the hunter's arms and weapon (ticket 139) cut through a wall closer than about half a metre, because they ride on the main camera. Draw them with a second camera that clears depth (their own layer and URP camera stacking), so they always sit in front of the world. From the developer, 2026-12-04: make ticket 139's open box a ticket.

**Read first:** `docs/agents/working-a-ticket.md`, ticket 139, ADR 0032.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] The first-person arms and weapon are on their own layer, drawn by an overlay camera stacked on the main camera, which clears depth; the main camera stops drawing that layer
- [ ] Standing nose to a wall in first person, the arms and weapon show whole, with no wall through them
- [ ] Third person and the switch (V, Escape > Camera) are unchanged; the overlay camera is off in third person
- [ ] The overlay camera follows the main camera's field of view and the graphics setting (ticket 80); the arms pick up a sensible light
- [ ] Tests: a PlayMode test that the arms' layer is drawn only by the overlay camera, and only in first person (extend `GreyboxCameraTest`)

## Comments
