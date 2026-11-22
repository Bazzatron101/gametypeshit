# 117: Gates have floors

**What to build:** A gate can be a stack of floors joined by stairs, with the boss on the last floor. From the developer, 2026-11-19: dungeons have "multiple levels" and the player "decends to the next level".

**Read first:** ADR 0027, ADR 0006 (checkpoints, wipes, revives), ADR 0025 (layouts), ADR 0003 (joining). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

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

- [ ] `GateDefinition.Floors` (each a layout); a gate with one layout is one floor
- [ ] Stairs areas on each floor; the all-present check; moving the party
- [ ] Per-floor room and checkpoint state; only the current floor's rooms in the world and snapshots
- [ ] Solo restart and co-op wipe rules per floor as above
- [ ] Join and rejoin on the current floor
- [ ] Snapshots carry the current floor and each floor's state
- [ ] The gate editor view (ticket 74) shows one floor at a time with a picker
- [ ] A two-floor test gate in the builder
- [ ] Tests: down and back up; floor state kept; a wipe on floor 2 stays on 2; a solo restart refills only floor 2; a joiner lands on 2; a one-floor gate unchanged

## Where to work

- Gate runtime: `Simulation/SimulationWorld.Gate.cs`, `Simulation/Gate.cs`, `Simulation/GateLayout.cs`
- Joining: `Netcode/JoinPoint.cs`
- Snapshots: `Simulation/SimulationWorld.Snapshot.cs`
- Editor view: `Assets/Editor/GateLayoutWindow.cs`, `GatePicture.cs`
- Scene views: `Game/GateView.cs`
- Tests: `GateRulesTest`, `GatePlaythroughTest`, `GateLayoutTest`

## Out of scope

- Camping at the stairs (ticket 120): here, stairs just move the party.
