# 129: Ore and special materials in dungeons

**What to build:** Ore veins to mine inside gates, and special materials dropped by enemies. From the developer, 2026-11-19: "special materials and ore thats inside the dungeons".

**Read first:** ADR 0029, ticket 76 (room features). `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials; 141: The day clock

**Status:** ready-for-agent

## Decided

- Ore veins are a room feature: press E to mine 2–4 ore of the gate's rank.
- **Veins refill once per game day** (developer, 2026-11-22): a vein mined by a player stays empty for that player until a day passes, across runs of that gate.
- Enemies drop their race's special material (about 1 in 4 kills; elites always; bosses 3–5). Drops are personal loot, each player their own.
- Each gate's drop list can hold materials too.

## To build

- [ ] A vein room feature (position, rank) in gate layouts; two or three veins in each existing gate
- [ ] A mine command; per-character, per-vein last-mined game day; save it
- [ ] Race special-material drops on kills, personal per player, deterministic
- [ ] Placeholder vein look labelled "AI"
- [ ] Tests: a vein gives ore once per day per player; it refills after a day; a race's enemies drop its material at about the set rate over seeded kills

## Where to work

- Rooms and features: `Simulation/Gate.cs`, `Simulation/GateLayout.cs`, `Game/RoomPieceAsset.cs`, `Game/EncounterAsset.cs`
- Kills and loot: `Simulation/SimulationWorld.Enemies.cs`, `SimulationWorld.Gate.cs` (`GrantDraw`), `Simulation/Race.cs`
