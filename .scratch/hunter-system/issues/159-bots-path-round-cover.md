# 159: Bot teammates plan a way round cover

**What to build:** Bot teammates slide along a pillar as anyone does (ticket 76), so a wide wall of cover can hold one back from its leader or its target. Give them a planned route round cover, from the ground path code. From the developer, 2026-12-04: make ticket 76's open box a ticket.

**Read first:** `docs/agents/working-a-ticket.md`, ticket 76 (room features), ticket 33 (bot teammates).

**Blocked by:** none

**Status:** done

- [x] A bot whose straight line to where it wants to go is blocked by cover steers round it by a planned route, not by sliding along it
- [x] Works for following the leader, closing on a target, and the trap avoidance already in `CompanionBrain.AvoidTraps`
- [x] Stays deterministic (the same on every machine) and cheap enough for ten bots in a room
- [x] Tests: a bot behind a wide wall of pillars reaches its leader on the far side in a set time; a bot with a clear line goes straight

## Comments

**2026-12-04 (agent):** Built in `GateLayout.NextWaypoint`, which every bot walk in a gate already goes through (following the leader, closing on a target, walking the gate): when the line is blocked by cover, it plans with `GroundPath` (1.5 m cells, 20 m margin, 4000 nodes, and a new `clearance` of 0.7 m so the way keeps off the edges of pillars). Rooms with no cover never search; a pure function of the layout, so deterministic. The trap sidestep (`AvoidTraps`) is unchanged: it only turns the bot aside for a moment and the planned route takes over again, so it works with the plan rather than being planned itself. Tests: `CompanionCoverTest` (straight when clear, planned when blocked, a bot behind a 19-pillar wall reaches its leader's side, cost). Not done: caching plans between ticks; the worst case (ten bots all planning every tick) was well inside the budget in the test.
