# 136: The map is revealed by exploring

**What to build:** The host's world keeps a revealed map: walking uncovers the ground round each player, and finding a place uncovers a wider circle. From the developer, 2026-11-19: "have the map reveal more of the map when the player walks around and finds towns and castles give a bigger reveal radius".

**Read first:** ADR 0031, ADR 0015, ADR 0005 (saves). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

## Decided

- The host's world keeps a grid of revealed cells (32 m) and a list of found places. Guests reveal the host's map.
- **Radii, smaller** (developer, 2026-11-22), all configuration values: walking 100 m round each player; finding a village reveals 300 m round it, a town 500 m, a castle 800 m.
- At the start: the guild town's 500 m, and **each gate the guild already knows reveals a 100 m circle** (developer, 2026-11-22).
- A place is found when a player first comes within its edge (its settlement radius).

## To build

- [ ] The overworld's settlements (position, kind: village, town, castle, radius) in the simulation's `OverworldDefinition` (today they are only in the Game-side `OverworldAsset`)
- [ ] A revealed-cells bitset and found-places list on the world; reveal on movement (every few ticks, not every tick) and on finding a place
- [ ] Start reveal as above
- [ ] `WorldRecord` keeps the bitset (compressed) and found places; bump its `Version`; old worlds load with only the start revealed
- [ ] Snapshots send newly revealed cells and found places; a joiner gets the whole grid once
- [ ] Tests: walking reveals 100 m; a castle reveals 800 m; a guest's walk reveals the host's map; save and load keep it; old saves load

## Where to work

- `Simulation/Overworld.cs` (`OverworldDefinition`), `Simulation/SimulationWorld.Overworld.cs` (found gates work the same way: `_foundGates`)
- Settlements today: `Game/Overworld/OverworldAsset.cs` (`SettlementData`), `Assets/Editor/Overworld/ContinentLayout.cs`
- World save: `Game/Saves.cs` (`WorldRecord`, `Version`)
- Snapshots: `Simulation/SimulationWorld.Snapshot.cs`, `SimulationWorld.Interest.cs`
- Tests: `OverworldTest`, `SaveFilesTest`, `SimulationSnapshotTest`
