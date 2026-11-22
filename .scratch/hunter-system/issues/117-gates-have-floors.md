# 117: Gates have floors

**What to build:** A gate can be a stack of floors joined by stairs, with the boss on the last floor. From the developer, 2026-11-19: dungeons have "multiple levels" and the player "decends to the next level".

**Read first:** ADR 0027, ADR 0006 (checkpoints, wipes, revives), ADR 0025 (layouts), ADR 0003 (joining). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-human (enter "Cellar Warren" from the board or its entrance: clear the den, walk everyone onto the stairs in its last room, then back up from the lower floor's entrance)

## Decided

- A gate is a list of floors. Each floor is its own layout (ADR 0025) with an entrance, stairs down (except the last), and stairs up (except the first). The boss is on the last floor. A one-floor gate plays exactly as today.
- **Stairs go both ways** (developer, 2026-11-22): the party can go back up to a cleared floor and down again.
- Taking stairs needs every living, present player standing in the stairs' area; then everyone moves to the matching stairs on the next floor (up or down).
- Each floor keeps its own state (cleared rooms, checkpoints) while the party is elsewhere.
- **A solo player out of revives restarts at the current floor's entrance** (developer, 2026-11-22): that floor's rooms refill and its checkpoints reset; other floors stay as they were. This replaces ADR 0006's "start the gate again" for multi-floor gates.
- A co-op wipe returns the party to the latest checkpoint on the floor they are on. Each floor's entrance counts as a checkpoint.
- Joiners and rejoiners appear on the party's current floor.
- **Floor count is set per gate** (developer, 2026-11-22). Existing gates stay one floor; give one test gate two floors.

## To build

- [x] `GateDefinition.Floors` (each a layout); a gate with one layout is one floor
- [x] Stairs areas on each floor; the all-present check; moving the party
- [x] Per-floor room and checkpoint state; only the current floor's rooms in the world and snapshots
- [x] Solo restart and co-op wipe rules per floor as above
- [x] Join and rejoin on the current floor
- [x] Snapshots carry the current floor and each floor's state
- [x] The gate editor view (ticket 74) shows one floor at a time with a picker
- [x] A two-floor test gate in the builder
- [x] Tests: down and back up; floor state kept; a wipe on floor 2 stays on 2; a solo restart refills only floor 2; a joiner lands on 2; a one-floor gate unchanged

## Where to work

- Gate runtime: `Simulation/SimulationWorld.Gate.cs`, `Simulation/Gate.cs`, `Simulation/GateLayout.cs`
- Joining: `Netcode/JoinPoint.cs`
- Snapshots: `Simulation/SimulationWorld.Snapshot.cs`
- Editor view: `Assets/Editor/GateLayoutWindow.cs`, `GatePicture.cs`
- Scene views: `Game/GateView.cs`
- Tests: `GateRulesTest`, `GatePlaythroughTest`, `GateLayoutTest`

## Out of scope

- Camping at the stairs (ticket 120): here, stairs just move the party.

## Comments

**2026-11-22 (agent):** Built. `GateDefinition.Floors` holds the floors below the first (each a gate-shaped definition of rooms and doorways); the definition's own rooms are floor 1, so existing gates are unchanged. `FloorAt(i)` gives each floor as a gate of its own with the parent's rank, rewards, revives and elites. A run holds a `GateRun` per floor; `_gate` is the floor the party is on, so every existing rule (rooms, checkpoints, wipes, restarts, revives, joiners) works on the current floor unchanged. Stairs: `StairsRoom` and `StairsOffset` on a floor place its stairs down; the stairs up are at the floor's entrance. When every living present hunter is within `StairsRadius` (3 m) of a staircase, everyone moves (a `FloorChanged` event); a lock stops the arrival from bouncing the party back until everyone steps off the stairs (also set when someone is revived or joins onto stairs). Leaving a floor puts it away: rooms mid-fight start over and nothing of it stays in the world. The gate is cleared only on the last floor. Snapshots carry the floor and every floor's state. `GateView` redraws on a floor change; the gate editor window has a floor picker. "Cellar Warren" is the two-floor test gate (goblin den, stairs, antechamber and the Warlord); it has no overworld site.
- Decided: stairs are walked onto, not pressed; the stairs up sit at the lower floor's entrance (no separate placement). A solo restart sends the hunter to the current floor's entrance, which counts as its first checkpoint (the existing rule).
- Not seen in play: how the stairs look (there is no marker for them yet, only the rule), or the lower floor's drawing. The camp (120) can build on `Floor` and the stairs positions.
