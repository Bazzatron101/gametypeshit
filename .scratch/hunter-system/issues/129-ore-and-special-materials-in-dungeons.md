# 129: Ore and special materials in dungeons

**What to build:** Ore veins to mine inside gates, and special materials dropped by enemies. From the developer, 2026-11-19: "special materials and ore thats inside the dungeons".

**Read first:** ADR 0029, ticket 76 (room features). `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials; 141: The day clock

**Status:** done (play-test moved to ticket 168)

## Decided

- Ore veins are a room feature: press E to mine 2–4 ore of the gate's rank.
- **Veins refill once per game day** (developer, 2026-11-22): a vein mined by a player stays empty for that player until a day passes, across runs of that gate.
- Enemies drop their race's special material (about 1 in 4 kills; elites always; bosses 3–5). Drops are personal loot, each player their own.
- Each gate's drop list can hold materials too.

## To build

- [x] A vein room feature (position, rank) in gate layouts; two or three veins in each existing gate
- [x] A mine command; per-character, per-vein last-mined game day; save it
- [x] Race special-material drops on kills, personal per player, deterministic
- [x] Placeholder vein look labelled "AI"
- [x] Tests: a vein gives ore once per day per player; it refills after a day; a race's enemies drop its material at about the set rate over seeded kills

## Where to work

- Rooms and features: `Simulation/Gate.cs`, `Simulation/GateLayout.cs`, `Game/RoomPieceAsset.cs`, `Game/EncounterAsset.cs`
- Kills and loot: `Simulation/SimulationWorld.Enemies.cs`, `SimulationWorld.Gate.cs` (`GrantDraw`), `Simulation/Race.cs`

## Comments

**2026-11-22 (agent):** Built. Veins are `RoomDefinition.Veins` (set on `RoomPieceAsset`); mining is the command text `mine` (nearest vein in reach, 2 to 4 ore: iron for E and D gates, steel for C and B, starmetal above), once per vein per hunter per game day, using the same per-character "last gathered" record as spots (so it is saved, in snapshots, and holds across runs of the gate). Veins sit in the Entrance Hall and each fighting room piece, giving the Warren three and every other gate two. `RaceDefinition.SpecialMaterialId` (goblins: goblin trinket; beasts: wolf pelt; set once by `RefreshContent`): a kill drops it for each hunter present at about 1 in 4 (a hash of tick, hunter and enemy), 1 for an elite, 3 to 5 for a boss. `GatheringView` shows the veins (code-made blue blocks named `_AI`) and the E prompt.
- Decided: a general "room features" system is ticket 76's; this adds only veins as a list on the room, which 76 can absorb. Each gate's own drop list holding materials needs no change (a material is loot; list support comes when a gate asks for one). The boar's tusk is unused: the Beasts drop wolf pelts as one race material.
- Not seen in play; the vein positions are guesses in each room.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 168.
