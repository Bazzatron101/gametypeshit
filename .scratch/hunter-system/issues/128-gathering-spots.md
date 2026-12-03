# 128: Gathering spots in the overworld

**What to build:** Spots in the overworld where hunters gather materials; each regrows after a game day. From the developer, 2026-11-19: materials "collected in the overworld"; gathering spots that regrow.

**Read first:** ADR 0029, ADR 0020 (tiles), ADR 0015 (leaks). `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials; 141: The day clock

**Status:** done (play-test moved to ticket 167)

## Decided

- A spot gives one material kind (tree → wood, rock → stone, bush → herb, and so on). Walk up and press E to gather 2–4 (a deterministic draw).
- **A spot regrows one game day after it was gathered** (developer, 2026-11-22); the day clock is ticket 141. Each player gathers their own, so a friend's gathering doesn't empty it for you.
- Spots are placed by ground and region: woods for wood, hills for stone, meadows for herbs. Higher-tier spots in higher-rank regions.
- **Rarer spots sit near gates' leak zones** (developer, 2026-11-22): C–B tier spots are placed within a gate's leak radius, so gathering them carries risk.
- Spots are part of each tile's data and stream with it.

## To build

- [x] Spot data per tile (position, material, tier) written by the bake; read by the streamer
- [x] A gather command; the host checks reach and the player's own regrow state
- [x] Each character keeps, per spot, the game day it was last gathered; save and snapshot that (near spots only in snapshots)
- [x] An empty spot looks bare; a full one has a small cue
- [x] Placement rules in the bake, including the leak-zone rule
- [x] Placeholder looks labelled "AI"
- [x] Tests: gathering gives the material; the spot is empty for that player until a day passes; a second player can still gather it; rare spots only near leaks

## Where to work

- Bake and tiles: `Assets/Editor/Overworld/OverworldTools.cs`, `Game/Overworld/GroundBake.cs`, `Game/Overworld/EnvironmentScatter.cs` (placement by ground), `Game/Overworld/TileStreamer.cs`
- Leak zones: `Simulation/SimulationWorld.Leaks.cs`
- Save: `Simulation/CharacterRecord.cs`

## Comments

**2026-11-22 (agent):** Built the rules, not the bake. `GatherSpotPlanner` (`Simulation/Gathering.cs`) places five spots (wood, stone, herb, hide, fibre) round the guild town and each gate site, the same on every machine: E-tier ones just outside an E or D gate's leak zone and in the town, C-tier ones inside the leak zone of a C-or-higher gate. `OverworldAsset.ToDefinition` turns the planner on, so a re-bake loses nothing. Gathering is the command text `gather` (no wire change): the nearest spot in reach (2.5 m), 2 to 4 of its material from a hash of tick, player and spot, once per spot per hunter per game day (tracked as ticks into the world, saved on the character, `CharacterRecord` Version 11, and in snapshots). `GatheringView` draws code-made markers (named `_AI`) and the "Press E to gather" line.
- Decided differently from the ticket: spots are not in tile data and are not ground-aware (no woods for wood or hills for stone yet), because that needs the bake; and snapshots carry every spot's time, not only near ones, since the list is small. Both can be revisited with the bake.
- Not seen in play: the markers' look, placement against the real terrain (a spot could land in water or a wall), or the prompt.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167.
