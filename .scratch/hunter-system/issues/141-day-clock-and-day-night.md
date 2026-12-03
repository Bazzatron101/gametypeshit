# 141: The day clock, with day and night

**What to build:** A game day clock in the host's world (one day = 60 minutes of play), with the sky and lighting following it. Gathering spots and ore veins regrow by it. From the developer, 2026-11-22: gathering spots regrow after "a game day"; a game day is 60 minutes; "day and night too".

**Read first:** ADR 0029, ticket 80 (lighting). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 167)

## Decided

- One game day = 60 minutes of play (a configuration value). The clock belongs to the host's world and runs only while the host's world is being played; guests see the host's time.
- The world starts at morning (07:00) on day 1.
- The day is a whole number of days plus ticks into the day, in the simulation, so regrowth rules can compare days.
- Day and night: the sun moves across the sky and the light colour and strength follow the hour; nights are darker but always playable (a moon light, never black).
- Inside gates the clock keeps running, but gates keep their own lighting.

## To build

- [x] `Day` and `TickOfDay` in the simulation; advance each tick; `WorldRecord` saves them (bump its `Version`); snapshots carry them
- [x] A helper `GameDay` other tickets use (128, 129)
- [x] A day-night light rig in overworld scenes driven by the clock: sun direction, colour, intensity, ambient; configuration on an asset
- [x] HUD: the time of day as a small clock or sun/moon icon
- [x] Tests: the day rolls over after 60 minutes of ticks; save and load keep the time; a guest's clock matches the host's

## Where to work

- Simulation: a new `Simulation/SimulationWorld.Time.cs`
- World save: `Game/Saves.cs` (`WorldRecord`)
- Lighting: the overworld scene setup in `Game/Overworld/OverworldScene.cs` and the continent builder `Assets/Editor/Overworld/GreyboxSceneBuilder.Continent.cs`; coordinate with ticket 80

## Comments

**2026-11-22 (agent):** Built. `SimulationWorld.Time.cs`: `Day`, `TickOfDay`, `HourOfDay`, `GameDay`, `SetWorldTime`; config `DayLengthMinutes` (60) and `StartHour` (7). Snapshots and `WorldRecord` (Version 6) carry it; the runner saves the clock whenever the world saves and on exit. `DayNightLight` is added to the overworld scene at runtime (no scene rebuild) and drives the first directional light and the ambient light; its colours are Inspector fields on the component, not a separate asset, and it leaves gates alone. The HUD status box shows day, time and sun or moon as text.
- Not checked: how the lighting looks in the overworld (no scene was opened).

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167.
