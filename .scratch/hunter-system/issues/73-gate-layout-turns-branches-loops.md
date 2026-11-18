# 73: Gate layouts that turn, branch and loop

**What to build:** Replace the straight line of rooms (ADR 0006) with a layout step that places rooms on a grid and joins them by doorways, so a gate can turn, branch into side rooms and dead ends, and loop (paths that rejoin). Split from ticket 71.

**Blocked by:** none (parent: 71)

**Status:** ready-for-human (no real gate uses doorways yet; ticket 79 converts them. To see one, open Thornwood Hollow in the Inspector, give its rooms the labels `hall`, `corridor` and `den`, give `hall` a doorway East to `corridor`, tick **Turned** on `corridor` and give it a doorway East to `den`. The Console should stay free of warnings. Play it: the corridor should run east, with a wall everywhere but the two doorways. Then put the gate back with git, or keep it for ticket 79)

- [x] A gate describes its rooms and how they connect (which doorway of one room leads to which room), not just an order
- [x] A layout step places the rooms on a grid from that description; the result is the same on host and guests
- [x] The floor is still the union of rooms and doorways; players and enemies cannot leave it
- [x] Checkpoints, room wake-up, room clearing, the boss room and the gate clear all work with branches (a side room need not be cleared to clear the gate)
- [x] The content check catches broken gates: rooms that overlap, doorways that lead nowhere, rooms that can't be reached, a boss room that isn't at an end, a gate with no checkpoint
- [x] A straight-line gate still works, so existing gates don't break before ticket 79 converts them
- [x] Bot teammates find their way through turns, branches and loops
- [x] Update ADR 0006 (or add a new ADR) for the new layout rules
- [x] Tests cover placement, a branch, a loop, and each content check failure

## Comments

**2026-11-18 (agent):** Built. ADR 0025 records the rules; ADR 0006 points to it.
- **Data:**
  - Each room in a gate has a label, its doorways (side, the label it leads to, an optional shift and width), and two ticks: **turned** (a quarter turn, so a corridor can run east-west) and **side room**.
  - The simulation gets `GateDefinition.Doorways` (rooms by number), plus `Turned`, `IsSideRoom` and `Label` on each room.
  - A gate with no doorways is today's straight line, exactly, so all 19 gates play as before.
- **Layout step:** `GateLayout` (now in its own file).
  - It places the entrance at the origin, then goes outwards along the doorways in list order. Each room sits one 1 m wall beyond its doorway's side, shifted along it.
  - A doorway's floor crosses the wall, 3 m wide by default. The floor is the rooms plus the doorways, so a doorway is the only way through a wall.
  - A loop's closing doorway must line up with rooms already placed.
  - Checkpoints are numbered outwards (fewest doorways from the entrance, then room order), so "latest is furthest" still holds.
  - The layout depends only on the gate's data, so every machine gets the same one.
- **Rules:** a gate without a boss clears once every room except its side rooms is cleared. Side rooms still fill when someone walks in. Spawns, checkpoints and the raid's crystals and shelter turn with a turned room.
- **Getting round corners:** `GateLayout.NextWaypoint` finds the route with the fewest doorways (ties go to the doorway listed first) and aims for the near side of the next doorway, then the far side, or straight at the target when it is in plain sight. Enemies, bots (walking, following and closing on a target) and companions (following, walking alone and closing in a fight) all use it. In a straight-line gate it always says "straight there", so nothing changes there.
- **Drawing:** `GateView` walls each side of a room except where a doorway opens it, and draws each doorway's floor with walls down both sides. Wall pieces are now named by side (`Room 0 north wall (part 1)`); `GateSceneTest` follows.
- **Content check:** `GateCheck.Problems` (simulation) and `GateDefinitionAsset.RoomProblems` (labels and encounters too) find:
  - rooms that overlap or are closer than a wall
  - doorways that lead nowhere or do not line up
  - rooms that cannot be reached
  - duplicate labels
  - a boss room not at an end
  - no checkpoint

  The Inspector warns while you edit, and the content test fails every gate with a problem.

**Evidence:**
- 24 new `GateLayoutTest` tests:
  - placement, a shift, a turned room turning its spawn and checkpoint, a loop, the straight line unchanged, and the same layout every time
  - walls holding except at a doorway, and neighbours not joined
  - routes round corners and round a loop
  - an enemy chasing through three doorways, and a bot clearing a gate with two turns and a side room
  - side rooms and the gate clear, checkpoint order, and a snapshot round trip
  - one failure test for each content check problem
- 3 new `EncounterTest` tests: labels turn into doorways, turned and side-room ticks carry over, and bad labels are caught.
- **EditMode:** 992 of 992 pass. **PlayMode:** 46 of 46 pass.

Not verified:
- Nobody has seen a gate with doorways drawn or played in the editor, and no real gate uses one yet (ticket 79).
- Companions have no test in a turning gate of their own. They route through the same code the bot test covers.
