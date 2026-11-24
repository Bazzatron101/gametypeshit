# 140: Aim up and down

**What to build:** The aim carries the camera's pitch as well as its yaw, so projectiles and aimed skills fly up or down. From the developer, 2026-11-20: aim pitch "in both modes". ADR 0032 (adds to ADR 0013's yaw-only aim).

**Read first:** ADR 0032, ADR 0013. `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-human (in a gate or the overworld, look up and fire a bolt at something on a ledge, then look down; the cross in the middle of the screen is the aim)

- [x] `PlayerCommand` carries the aim's pitch in steps like the yaw (two bytes on the wire); the host replays exactly what the guest predicted
- [x] Projectiles (bolts, arrows, aimed skills) fly along the aim in 3D and hit by height: a shot passes over a low enemy and can hit one on a ledge
- [x] Melee, cones and ground-area skills ignore pitch and stay on the ground, as today
- [x] The third-person camera's look-up and look-down range allows aiming high and low; a crosshair shows the aim in both modes
- [x] Bots send no pitch and aim level, as now
- [x] Enemy projectiles aim at the target player's height
- [x] Tests: a pitched projectile hits a target above; a level one misses it; a cone ignores pitch

## Where to work

- Aim: `Simulation/PlayerCommand.cs` (`AimYaw`, `AimSteps`), `Netcode/Wire.cs`, `Game/LocalInputCommandSource.cs`
- Projectiles: `Simulation/SimulationWorld.Skills.cs`, `SimulationWorld.Archers.cs`, `SimulationWorld.Support.cs`
- Tests: `SimulationAimAndHeavyTest`, `ArcherTest`, `NetSessionTest` (prediction matches the host)

## Notes

**Decided (developer, 2026-11-22):** enemy projectiles (archers, spitters, the shaman's bolts) also aim at the player's height, so jumping or a ledge matters for both sides.

## Comments

**2026-11-24 (agent):** Built. `PlayerCommand.AimPitch` (signed steps like the yaw, clamped to 80 degrees, two bytes on the wire, kept by the `With...` copies); the camera sends its pitch. A projectile's direction now carries a rise (metres up per metre along the floor) in its Y, so snapshots needed no new field; the floor maths ignores it and positions follow it. A bolt leaves 1 m above the feet and a hit checks its height against the target's span (an enemy's own height, a player's 1.8 m) plus the hit radius: it passes over a low target and hits one on a ledge. Cones, areas and melee do not read the pitch. Enemy shots take a rise toward the target's ground height when fired, and check height against the player with a 3 m allowance (a jump is still the shot's own clearance rule). Bots send no pitch, so they aim level. The third-person camera can look up 35 degrees (a scene saved with the old -5 still gets it, by a constant); a cross at the screen's middle shows the aim.
- Decided: a level shot now misses a target more than about 2 m above or below the shot's height, on slopes too; the old flat check never looked at height. Watch bot teammates on hills in play.
- Tests: `AimPitchTest` (aimed up hits a ledge, level misses it, aimed up passes over a flat target, level still hits, a cone ignores pitch, the pitch survives the wire and the limit). Not tested directly: enemy shots' rise (the existing archer and gate tests still pass). Not checked by hand: the cross and the camera's feel.
- Also fixed: the gate HUD notice showed only the last reward event, so a scroll (tickets 114 and 115) hid the usual reward and failed `GateSceneTest` by chance; a scroll is now a line added to it.
- EditMode 1140 and PlayMode 52 pass, except `SpreadOutStressTest` (average host tick 1.1 ms against a limit of 1.0), which also fails at the previous commit on this machine: it is a speed check, not rules.
