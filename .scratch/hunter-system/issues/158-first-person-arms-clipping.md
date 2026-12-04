# 158: First-person arms stop clipping through walls

**What to build:** In first person, the hunter's arms and weapon (ticket 139) cut through a wall closer than about half a metre, because they ride on the main camera. Draw them with a second camera that clears depth (their own layer and URP camera stacking), so they always sit in front of the world. From the developer, 2026-12-04: make ticket 139's open box a ticket.

**Read first:** `docs/agents/working-a-ticket.md`, ticket 139, ADR 0032.

**Blocked by:** none

**Status:** ready-for-human (Press V for first person and stand nose to a wall: the arms and weapon should show whole)

- [x] The first-person arms and weapon are on their own layer, drawn by an overlay camera stacked on the main camera, which clears depth; the main camera stops drawing that layer
- [x] Standing nose to a wall in first person, the arms and weapon show whole, with no wall through them
- [x] Third person and the switch (V, Escape > Camera) are unchanged; the overlay camera is off in third person
- [x] The overlay camera follows the main camera's field of view and the graphics setting (ticket 80); the arms pick up a sensible light
- [x] Tests: a PlayMode test that the arms' layer is drawn only by the overlay camera, and only in first person (extend `GreyboxCameraTest`)

## Comments

**2026-12-04 (agent):** Built. The arms and weapon are on a new layer, `FirstPersonArms` (layer 6, named in `TagManager.asset`). `FirstPersonArms` makes an URP overlay camera (child of the main camera, a depth clear is built into overlay cameras) that draws only that layer, stacks it on the main camera, and the main camera stops drawing it. The overlay follows the main camera's field of view each frame and is off in third person. The light is the scene's own (lights reach every layer). Test in `GreyboxCameraTest`. PlayMode test project now references the URP assembly. Not checked by eye: how the arms look against a real wall.
