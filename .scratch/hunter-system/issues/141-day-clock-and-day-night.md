# 141: The day clock, with day and night

**What to build:** A game day clock in the host's world (one day = 60 minutes of play), with the sky and lighting following it. Gathering spots and ore veins regrow by it. From the developer, 2026-11-22: gathering spots regrow after "a game day"; a game day is 60 minutes; "day and night too".

**Read first:** ADR 0029, ticket 80 (lighting). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

## Decided

- One game day = 60 minutes of play (a configuration value). The clock belongs to the host's world and runs only while the host's world is being played; guests see the host's time.
- The world starts at morning (07:00) on day 1.
- The day is a whole number of days plus ticks into the day, in the simulation, so regrowth rules can compare days.
- Day and night: the sun moves across the sky and the light colour and strength follow the hour; nights are darker but always playable (a moon light, never black).
- Inside gates the clock keeps running, but gates keep their own lighting.

## To build

- [ ] `Day` and `TickOfDay` in the simulation; advance each tick; `WorldRecord` saves them (bump its `Version`); snapshots carry them
- [ ] A helper `GameDay` other tickets use (128, 129)
- [ ] A day-night light rig in overworld scenes driven by the clock: sun direction, colour, intensity, ambient; configuration on an asset
- [ ] HUD: the time of day as a small clock or sun/moon icon
- [ ] Tests: the day rolls over after 60 minutes of ticks; save and load keep the time; a guest's clock matches the host's

## Where to work

- Simulation: a new `Simulation/SimulationWorld.Time.cs`
- World save: `Game/Saves.cs` (`WorldRecord`)
- Lighting: the overworld scene setup in `Game/Overworld/OverworldScene.cs` and the continent builder `Assets/Editor/Overworld/GreyboxSceneBuilder.Continent.cs`; coordinate with ticket 80
