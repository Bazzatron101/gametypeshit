# 88: Castles with walls, a gatehouse and a town inside

**What to build:** Make castles proper strongholds. Split from ticket 82. The developer chose all four:
- **Stone walls and a gatehouse:** a walled ring with corner towers, and a gate the road goes through.
- **A town inside the walls:** houses, a market and a smithy round the keep.
- **A bigger keep:** taller and grander, seen from far off.
- **Houses outside the walls:** farms and cottages round the walls (ticket 86 for the fields).

**Read first:** ADR 0015, tickets 83 and 84. `docs/agents/working-a-ticket.md`.

**Blocked by:** 83: Streets instead of rings, 84: More building kinds (parent: 82)

**Status:** ready-for-human (open Assets/Scenes/Continent.unity, press Play and walk up to Westkeep or Farwatch: an eight-sided stone wall with corner towers, gatehouses where the roads meet it, a big keep, a small town inside and cottages and farms outside)

- [x] A castle's curtain wall follows the ground round its keep and inner town, with towers at the corners and along long runs
- [x] A gatehouse where each road meets the wall; the road runs through it and stays walkable. The walls themselves block (footprints), so the only ways in are the gates
- [x] A bigger keep (placeholder, labelled AI), drawn far enough out to be a landmark
- [x] Inside: a small town on streets (ticket 83) with a market, a smithy and houses
- [x] Outside: cottages and farms round the walls
- [x] Walls never cut a road, a gate entrance or the guild's board; a castle on a slope still closes its ring
- [x] Tests: every road into a castle passes through a gate; inside can be reached from outside only through gates

## Where to work

- `Game/Overworld/TownPlanner.cs`, castle sites in `Assets/Editor/Overworld/ContinentLayout.cs`, footprints in `Simulation/Ground.cs`
- Tests: `EnvironmentTest`, `GroundTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.

## Comments

**2026-11-24** (Claude)

*Built.* `Game/Overworld/CastleWalls.cs` lays a curtain wall round each castle at bake time, and `TownPlanner` now knows about it.
- The wall is an eight-sided ring, at 76% of the castle's reach, of wall runs (stretched to fit, about 6 m each), with a round tower at every corner and another along any run over 24 m. Wherever a road crosses the ring, or a main street meets it, there is a gatehouse: two square towers with the road between them (7.2 m clear at least, wider for a wide road) and a lintel and raised portcullis overhead. A gate is never put on a corner (the ring is turned to keep its corners furthest from the gates).
- Every piece stands on its own ground, so the ring closes on a slope or by water; the pieces' footprints block and the lintel does not, so the gates are the only ways in. Road ground is never covered.
- The keep is bigger (14 m square, 15 m tall with four 18 m corner turrets and a central tower).
- Inside the wall: the keep, inn, market, chapel, smithy, stables and warehouse, with houses along lanes. Outside it, between the wall and the castle's reach: houses, farmhouses and barns. The castle's reach grew from 58 m to 66 m so there is room for both, and the free-standing towers round the keep are gone (the wall's towers replace them).
- Walled towns got three layout fixes in `TownPlanner`: a kind that fits on no frontage is set aside (it used to hold up every house behind it), lanes start sooner and sit closer, and the ring search runs in finer steps. The town's reach inside the wall is worked out from the octagon's flat sides, not its corners.
- Four new placeholder kinds (labelled AI): wall segment, wall tower, gate tower, gate lintel. `EnvironmentView` now stretches an instanced piece to its footprint, which is how wall runs of different lengths fit.
- The continent was rebaked: 2556 buildings.

*Decided.* An octagon rather than a circle, because a polygon has straight runs for towers to stand on and gates to meet squarely. Wall pieces are 3 m thick so they block the ground's cells however the wall is turned.

*Not checked.* I have not looked at it in the editor: how the wall reads against the terrain, whether the gates line up with the painted roads by eye, and whether the interior feels like a town (it is small). Frame time not measured.

*Tests.* `CastleWallsTest` (9): the ring closes and gates are the only way in (walked on a metre grid), the same on a slope or by water, every road into the castle passes through a gate and no wall cuts one, towers at the corners and on long runs and two at every gate, the town inside and cottages outside with nothing in the wall, no overlaps and the same wall every time, no wall without a wall radius, the asset's kinds, and every castle of the baked continent walled and closed. One existing test changed: a castle no longer has four loose towers. EditMode 1279 and PlayMode 56 pass.
