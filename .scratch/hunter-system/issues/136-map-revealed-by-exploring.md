# 136: The map is revealed by exploring

**What to build:** The host's world keeps a revealed map: walking uncovers the ground round each player, and finding a place uncovers a wider circle. From the developer, 2026-11-19: "have the map reveal more of the map when the player walks around and finds towns and castles give a bigger reveal radius".

**Read first:** ADR 0031, ADR 0015, ADR 0005 (saves). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 167)

## Decided

- The host's world keeps a grid of revealed cells (32 m) and a list of found places. Guests reveal the host's map.
- **Radii, smaller** (developer, 2026-11-22), all configuration values: walking 100 m round each player; finding a village reveals 300 m round it, a town 500 m, a castle 800 m.
- At the start: the guild town's 500 m, and **each gate the guild already knows reveals a 100 m circle** (developer, 2026-11-22).
- A place is found when a player first comes within its edge (its settlement radius).

## To build

- [x] The overworld's settlements (position, kind: village, town, castle, radius) in the simulation's `OverworldDefinition` (today they are only in the Game-side `OverworldAsset`)
- [x] A revealed-cells bitset and found-places list on the world; reveal on movement (every few ticks, not every tick) and on finding a place
- [x] Start reveal as above
- [x] `WorldRecord` keeps the bitset (compressed) and found places; bump its `Version`; old worlds load with only the start revealed
- [x] Snapshots send newly revealed cells and found places; a joiner gets the whole grid once
- [x] Tests: walking reveals 100 m; a castle reveals 800 m; a guest's walk reveals the host's map; save and load keep it; old saves load

## Where to work

- `Simulation/Overworld.cs` (`OverworldDefinition`), `Simulation/SimulationWorld.Overworld.cs` (found gates work the same way: `_foundGates`)
- Settlements today: `Game/Overworld/OverworldAsset.cs` (`SettlementData`), `Assets/Editor/Overworld/ContinentLayout.cs`
- World save: `Game/Saves.cs` (`WorldRecord`, `Version`)
- Snapshots: `Simulation/SimulationWorld.Snapshot.cs`, `SimulationWorld.Interest.cs`
- Tests: `OverworldTest`, `SaveFilesTest`, `SimulationSnapshotTest`

## Comments

**2026-11-22 (agent):** Built the world's side; ticket 137 draws it. `OverworldDefinition` now has the map's box (`MapOriginX/Z`, `MapWidth/Depth`, from the overworld asset's origin and tiles), `Places` (each settlement as village, town or castle, from `SettlementData`; the guild town counts as a town) and the radii: walking 100 m, village 300, town 500, castle 800, guild town 500 at the start, 100 for each known gate (`WalkReveal`, `VillageReveal`, ... all config). `SimulationWorld.Map.cs` keeps a bit grid of 32 m cells and the found places; every 6 ticks each present, living hunter in the overworld reveals round them, and coming within a settlement's radius finds it and reveals its circle. `IsRevealed`, `FoundPlaces`, `RevealedBits`, `MapCells` for the screen. `WorldRecord` Version 7 keeps the bits (GZip) and found places; the runner loads and saves them (an old world has only its start). Snapshots carry the whole grid; snapshots are already sent as differences from the last one, so an unchanged map costs next to nothing.
- Decided differently from the ticket: no "newly revealed cells" stream; the whole grid rides each snapshot instead, which also gives a joiner everything at once.
- Not checked: the real continent's numbers (settlement radii, map size) in play, or the bandwidth of the grid in a long co-op session (ticket 31 and the stress tests are the place to look).

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167.
