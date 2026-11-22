# 140: Aim up and down

**What to build:** The aim carries the camera's pitch as well as its yaw, so projectiles and aimed skills fly up or down. From the developer, 2026-11-20: aim pitch "in both modes". ADR 0032 (adds to ADR 0013's yaw-only aim).

**Read first:** ADR 0032, ADR 0013. `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] `PlayerCommand` carries the aim's pitch in steps like the yaw (two bytes on the wire); the host replays exactly what the guest predicted
- [ ] Projectiles (bolts, arrows, aimed skills) fly along the aim in 3D and hit by height: a shot passes over a low enemy and can hit one on a ledge
- [ ] Melee, cones and ground-area skills ignore pitch and stay on the ground, as today
- [ ] The third-person camera's look-up and look-down range allows aiming high and low; a crosshair shows the aim in both modes
- [ ] Bots send no pitch and aim level, as now
- [ ] Enemy projectiles aim at the target player's height
- [ ] Tests: a pitched projectile hits a target above; a level one misses it; a cone ignores pitch

## Where to work

- Aim: `Simulation/PlayerCommand.cs` (`AimYaw`, `AimSteps`), `Netcode/Wire.cs`, `Game/LocalInputCommandSource.cs`
- Projectiles: `Simulation/SimulationWorld.Skills.cs`, `SimulationWorld.Archers.cs`, `SimulationWorld.Support.cs`
- Tests: `SimulationAimAndHeavyTest`, `ArcherTest`, `NetSessionTest` (prediction matches the host)

## Notes

**Decided (developer, 2026-11-22):** enemy projectiles (archers, spitters, the shaman's bolts) also aim at the player's height, so jumping or a ledge matters for both sides.
