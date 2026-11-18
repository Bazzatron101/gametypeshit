# 0025: Gate layouts place rooms by their doorways

**Status:** Accepted (2026-11-18). Amends ADR 0006's room rules.

## Context

ADR 0006 runs a gate's rooms in one straight line. Ticket 71 asks for gates that turn, branch and loop, so
they feel varied and are quick to change by editing data. Ticket 73 had to settle how rooms are placed, what
keeps neighbouring rooms apart, what "furthest checkpoint" means once a gate branches, and what a side room
owes the gate clear. The developer's triage (2026-11-17) asked for turns, branches and loops. The rest are the
agent's defaults.

## Decision

**Placing rooms**
- Each room in a gate has a label and a list of doorways. A doorway names a side of its room (north is away
  from the entrance, east is to the right going in), the label of the room it leads to, and optionally a
  shift and a width. Each way between two rooms is listed once, on either room.
- The layout step places the entrance at the origin facing +Z, then goes outwards along doorways in list
  order. Each new room sits one **1 m wall** beyond the side its doorway is in. Its centre lines up with the
  room it came from, moved along that side by the doorway's shift. Rooms stay axis-aligned.
- A doorway's floor crosses the wall, centred on the stretch of wall the two rooms share. It is 3 m wide by
  default, and never wider than that stretch. **A doorway is the only way through a wall.** Rooms that end up
  side by side without one are walled off from each other.
- A loop is a doorway between two rooms already placed. It must line up: the rooms face each other across
  exactly one wall, with at least 1 m of wall in common.
- A room can be **turned** a quarter turn clockwise, so its length runs east-west. Its spawns, checkpoint and
  raid places turn with it.
- A gate with **no doorways** keeps the straight line of ADR 0006 exactly, so today's gates are unchanged until
  ticket 79 converts them.
- The layout is a pure function of the gate's data, so host and guests get the same layout without sending it.

**Rules on branches**
- Checkpoints are numbered outwards from the entrance: first by the fewest doorways from the entrance, then by
  room order. "The latest checkpoint is the furthest one activated" (ADR 0006) keeps its meaning.
- A room can be marked a **side room**. A gate without a boss is cleared once every room except its side
  rooms is cleared. A gate with a boss is still cleared by defeating it. Side rooms fill like any other room
  when someone walks in.

**Moving through a gate**
- Enemies, bots and companions head for the next doorway on the route with the fewest doorways. Ties go to
  the doorway listed first, so every machine agrees. Within one room, or with the target in plain sight, they
  go straight. In a straight-line gate they go straight, as before.

**The content check fails a gate when:** rooms overlap or are closer than a wall, a doorway leads nowhere or
does not line up, a room cannot be reached from the entrance, two rooms share a label, a boss room is not at
an end (the last room of a straight line; otherwise a room with exactly one doorway that is not the
entrance), or the gate has no checkpoint.

## Consequences

- A gate is changed by editing its room list: reorder, add, remove or rewire rooms without code or scenes.
- The 1 m walls make a turned gate's floor larger than the sum of its rooms. Nothing depends on gates being
  compact.
- Ticket 78 (shuffled farming gates) can generate doorway lists. The layout step and content check already
  judge whether a shuffled gate works.
