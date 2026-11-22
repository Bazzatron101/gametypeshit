# 0032: A first-person camera, on trial beside third person

**Status:** Accepted as a trial (2026-11-20). Which camera the game keeps is still the developer's to decide.

_The spec says combat is "third-person" with a free camera and soft lock-on (stories 21 and 25, the combat
rules). This adds first person beside it for now; if first person is chosen in the end, the spec changes then._

## Context

The camera is presentation only (`ThirdPersonCamera`): the simulation never reads it. Each command carries
the camera's yaw, and skills fire that way (ADR 0013). The aim has no pitch, so projectiles fly level.

The developer (2026-11-20): "can we make a first person mode". The developer chose:
- **a toggle for now,** keeping both, and will decide later which one the game goes with;
- **first person everywhere,** combat in gates included;
- **arms and the weapon in view;**
- **aim that goes up and down** in both modes.

## Decision

- **Two cameras, one switch.** A key (V, suggested) and a setting switch between third and first person at
  any time out of menus. The choice is the player's own, saved with their settings, not the character.
- **First person** sits at the hunter's eye height (by species, ADR 0024), turns with the mouse, and hides the
  hunter's own head and body from that player. Other players still see the full hunter.
- **Arms and weapon** are a separate first-person view of the equipped weapon (ADR 0018) in the hunter's
  hands, playing swings timed to the simulation's attacks, dodges and skill casts.
- **Aim gains pitch.** Each command carries the camera's pitch as well as its yaw. Projectiles and aimed
  skills fly along it, so a shot can hit a target above or below. Melee and ground-area skills stay on the
  ground as today.
- **Soft lock-on** keeps working for light and heavy attacks in both modes (ADR 0013).

## Consequences

- Nothing in the rules depends on which camera a player uses, so host and guests can mix them in co-op.
- Pitch on the wire adds two bytes per command; the host replays exactly what the guest predicted, as with yaw.
- First-person arms are new art for each species and weapon kind: placeholders labelled "AI" first.
- A first-person view hides worn gear from its wearer; the gear screen (ticket 48) still shows it.
- Parts of the game were tuned for a camera 7 m behind (telegraphs, boss reach, the dodge's readability).
  The trial should check those in first person before the decision.
