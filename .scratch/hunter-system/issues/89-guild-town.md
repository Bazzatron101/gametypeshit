# 89: A bigger guild town with streets, walls and a market square

**What to build:** Grow the guild town (the hub, where players start) into a proper town. Split from ticket 82. The developer chose: bigger, with streets; town walls; a market square.

**Read first:** ADR 0008 (the hub), ADR 0015. `docs/agents/working-a-ticket.md`.

**Blocked by:** 83: Streets instead of rings, 87: The life round the buildings (parent: 82)

**Status:** ready-for-human (open Assets/Scenes/Continent.unity or OverworldPatch.unity, press Play: a walled guild town with gates on the roads, a market square with stalls, benches and a fountain, the hall behind the board, 40+ buildings)

- [x] Bigger: about 40 to 60 buildings on streets (ticket 83) round the square, with the guild hall on the square behind the board
- [x] A market square: stalls, a fountain, benches (ticket 87's props); the gate board stays where it is and stays clear
- [x] Town walls with a gate on each road in; the walls block, the gates do not
- [x] The town's reach (the hub, where players arrive and where the guild's story scenes play) grows to fit, and joining players still arrive next to the host (ticket 36)
- [x] Both the continent and the test patch get the new town
- [x] Tests: the board, the square and the arrival point stay clear; every road in passes through a gate

## Where to work

- `Game/Overworld/TownPlanner.cs`, the guild town in `Assets/Editor/Overworld/ContinentLayout.cs` and the test patch `GreyboxSceneBuilder.OverworldPatch.cs`, the hub reach in `Simulation/SimulationWorld.Hub.cs`
- Tests: `HubTest`, `OverworldTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.

## Comments

**2026-11-24** (Claude)

*Built.* The guild town reuses the castle wall from ticket 88 (`CastleWalls`): an eight-sided wall at 76% of its reach, towers at the corners and along long runs, and a gatehouse wherever a road crosses it or a main street meets it. Its walls block and the gates do not.
- Reach: the guild town's radius grew to 80 m on the continent (60) and on the test patch (40), so the hub's `TownRadius` (where nobody rides, where gathering spots and the story scenes sit) grows with it. The flattened square under it grew to 72 m (continent and patch; an existing patch recipe is upgraded once).
- Bigger: the town's square is 15 m, with up to 44 houses on streets on top of the hall (on the square, north of the board), inn, shop, well, market, chapel, smithy, stables, warehouse and workshop. Both baked overworlds hold 40 or more buildings (not counting props). Cottages and farms stand outside the wall too.
- Market square: six stalls and four benches round the square (ticket 87's props) and a new placeholder fountain (labelled AI) opposite the board, off the middle where players arrive. The board's 4 m stays clear, and nothing stands within 3 m of the arrival point.
- Joining players arrive next to the host as before (ticket 36): nothing about arrival changed.
- Fixes found on the way: a wall piece's gate is now recorded where it stands on the wall's flat side (it was on the circle); fences are 1.5 m thick so they block the ground's cells; a prop that finds its spot taken now tries the whole ring.

*Not checked.* I have not looked at it in the editor: how the wall, fountain and square read, and whether the hall stands well behind the board on the real roads.

*Tests.* `GuildTownTest` (6): a big town with the hall north of the board and houses on streets, the square's stalls, bench and fountain with the board, arrival point and middle clear, a gate on every road and no other way in (walked on a grid), nothing overlapping, and both baked overworlds (continent and test patch) walled with gates, a fountain, stalls, 40+ buildings, and an open board and square. Two older tests were adjusted for props and thin fences. EditMode 1285 and PlayMode 56 pass.
