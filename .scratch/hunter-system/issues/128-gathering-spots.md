# 128: Gathering spots in the overworld

**What to build:** Spots in the overworld where hunters gather materials; each regrows after a game day. From the developer, 2026-11-19: materials "collected in the overworld"; gathering spots that regrow.

**Read first:** ADR 0029, ADR 0020 (tiles), ADR 0015 (leaks). `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials; 141: The day clock

**Status:** ready-for-agent

## Decided

- A spot gives one material kind (tree → wood, rock → stone, bush → herb, and so on). Walk up and press E to gather 2–4 (a deterministic draw).
- **A spot regrows one game day after it was gathered** (developer, 2026-11-22); the day clock is ticket 141. Each player gathers their own, so a friend's gathering doesn't empty it for you.
- Spots are placed by ground and region: woods for wood, hills for stone, meadows for herbs. Higher-tier spots in higher-rank regions.
- **Rarer spots sit near gates' leak zones** (developer, 2026-11-22): C–B tier spots are placed within a gate's leak radius, so gathering them carries risk.
- Spots are part of each tile's data and stream with it.

## To build

- [ ] Spot data per tile (position, material, tier) written by the bake; read by the streamer
- [ ] A gather command; the host checks reach and the player's own regrow state
- [ ] Each character keeps, per spot, the game day it was last gathered; save and snapshot that (near spots only in snapshots)
- [ ] An empty spot looks bare; a full one has a small cue
- [ ] Placement rules in the bake, including the leak-zone rule
- [ ] Placeholder looks labelled "AI"
- [ ] Tests: gathering gives the material; the spot is empty for that player until a day passes; a second player can still gather it; rare spots only near leaks

## Where to work

- Bake and tiles: `Assets/Editor/Overworld/OverworldTools.cs`, `Game/Overworld/GroundBake.cs`, `Game/Overworld/EnvironmentScatter.cs` (placement by ground), `Game/Overworld/TileStreamer.cs`
- Leak zones: `Simulation/SimulationWorld.Leaks.cs`
- Save: `Simulation/CharacterRecord.cs`
