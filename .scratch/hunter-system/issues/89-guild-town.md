# 89: A bigger guild town with streets, walls and a market square

**What to build:** Grow the guild town (the hub, where players start) into a proper town. Split from ticket 82. The developer chose: bigger, with streets; town walls; a market square.

**Read first:** ADR 0008 (the hub), ADR 0015. `docs/agents/working-a-ticket.md`.

**Blocked by:** 83: Streets instead of rings, 87: The life round the buildings (parent: 82)

**Status:** ready-for-agent

- [ ] Bigger: about 40 to 60 buildings on streets (ticket 83) round the square, with the guild hall on the square behind the board
- [ ] A market square: stalls, a fountain, benches (ticket 87's props); the gate board stays where it is and stays clear
- [ ] Town walls with a gate on each road in; the walls block, the gates do not
- [ ] The town's reach (the hub, where players arrive and where the guild's story scenes play) grows to fit, and joining players still arrive next to the host (ticket 36)
- [ ] Both the continent and the test patch get the new town
- [ ] Tests: the board, the square and the arrival point stay clear; every road in passes through a gate

## Where to work

- `Game/Overworld/TownPlanner.cs`, the guild town in `Assets/Editor/Overworld/ContinentLayout.cs` and the test patch `GreyboxSceneBuilder.OverworldPatch.cs`, the hub reach in `Simulation/SimulationWorld.Hub.cs`
- Tests: `HubTest`, `OverworldTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.
