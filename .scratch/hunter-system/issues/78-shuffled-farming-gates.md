# 78: Shuffled farming gates

**What to build:** Repeatable farming gates build a new layout from their pieces every run, so farming stays fresh (spec story 43). Story gates keep their fixed layouts. Split from ticket 71.

**Read first:** ADR 0025, ADR 0003. `docs/agents/working-a-ticket.md`.

**Blocked by:** 72: Encounters separate from rooms, 73: Gate layouts that turn, branch and loop

**Status:** ready-for-human (open a gate asset, tick Shuffled and fill its entrance, boss and pool; in Hunter System > Gate Layout, press "Roll another layout" to see them; no gate in the game is shuffled yet)

- [x] A gate is marked fixed or shuffled
- [x] A shuffled gate lists the pieces it can draw from (room shapes, encounters, features) and rules (how many rooms, how many branches, where checkpoints go, the boss room last)
- [x] The host rolls a seed when the run starts; guests build the same layout from it, and it rides in snapshots for late joiners (ADR 0003)
- [x] Every rolled layout passes the content check; a layout that fails is re-rolled
- [x] Each run gets a new layout (developer's default; change in triage if it should be daily or weekly)
- [x] Party scaling (ticket 27) and solo-completability still hold
- [x] Tests cover the same seed giving the same layout, many seeds all passing the check, and a guest joining mid-run

## Where to work

- Layouts: `Simulation/GateLayout.cs`, `Simulation/Gate.cs`, `SimulationWorld.Gate.cs`
- Seeds and snapshots: `SimulationWorld.Snapshot.cs`; deterministic draws as in `Mix` (`SimulationWorld.Gate.cs`)
- Content check: `ContentValidationTest`; tests `GateLayoutTest`, `NetSessionTest`

## Comments

**2026-11-18 (agent, from ticket 74):** Ticket 74 left this to you: for a shuffled gate, the gate layout window (Hunter System > Gate Layout) needs a button that rolls a new layout to preview. `GatePicture.Of` would take the roll.

## Comments

**2026-11-24 (agent):** Built. A gate is fixed unless it has a `ShuffleDefinition` (`Simulation/GateShuffle.cs`): an entrance room, a boss room, a pool of rooms, how many rooms in all, the most side rooms, and a checkpoint every so many rooms (rooms are the existing `RoomDefinition`s, so shapes, encounters and features come with them). `GateShuffler.Roll(gate, seed)` builds a layout with a fixed hash and whole numbers: the entrance, a way through of pool rooms (never the same one twice in a row, turning east or west now and then), the boss room last, and dead-end side rooms. A layout that fails the content check (rooms that overlap, a doorway onto bare wall, the boss not at an end) is thrown away and the roll tries again (up to 60 times, then it says so). It returns the gate with the same id, rank, rewards, elites and theme and no shuffle of its own. The host rolls a seed each time a run starts (the tick, how many shuffled runs it has started, and the gate); the seed is in the gate's snapshot, so a guest or a late joiner rolls the same layout (the test checks the guest stays byte for byte in step). A wipe restarts the same run on the same layout; leaving and going in again is a new run.
- Assets: `GateDefinitionAsset` has Shuffled, an entrance, a boss, a pool and the rules; a shuffled asset's own room list is unused and its definition holds a sample layout (seed 0) so the board, the content check and the bots' lists work. The gate layout window shows a shuffled gate with a "Roll another layout" button and a "Sample" button.
- Not done in content: no gate in the game is shuffled yet (ticket 79 converts the existing ones). Party scaling and solo play are untouched: each drawn room brings its own enemies as authored.
- Decided: "a new layout every run" as the default; the seed rolls from the world tick and a counter, so it is never the same twice in a session.
- Tests: `GateShuffleTest` (same seed same layout, different seeds differ, 400 seeds all pass the check with the boss at an end and a checkpoint and every room reachable, fixed gates unchanged, a new layout each run in a world, a guest builds the host's layout mid-run and stays in step, an asset gate's sample layout). EditMode 1252 and PlayMode 56 pass.
