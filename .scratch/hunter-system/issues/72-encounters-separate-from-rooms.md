# 72: Encounters separate from rooms

**What to build:** Take a room's enemies out of the room piece and make them their own swappable piece, an "encounter" (who spawns and where). A gate then pairs a room shape with an encounter, so the same room can hold different fights and a fight can be reused in different rooms. Split from ticket 71.

**Blocked by:** none (parent: 71)

**Status:** done (checked in the editor by the developer, 2026-11-18)

- [x] An encounter asset holds a list of spawns (enemy and position) and, optionally, a boss; positions are relative to the room so one encounter fits rooms of a similar size
- [x] A gate's room entry is a room piece plus an encounter (or none, for an empty room)
- [x] The content check warns when an encounter's spawns fall outside the room they are paired with
- [x] Existing gates keep working: today's room pieces are split into a room and an encounter (an editor step does it, so nothing is hand-copied)
- [x] The simulation's `RoomDefinition` does not change shape (rooms still arrive with their spawns), so snapshots and co-op are untouched
- [x] Tests cover pairing, an empty room, and the content check

## Comments

**2026-11-18 (agent):** Built.
- **Encounter:** `EncounterAsset` (menu: Hunter System > Encounter) holds spawns (enemy and place from the room's centre) and an optional boss with its place. `AddTo` puts them in a simulation room; the one-definition-per-enemy helper moved here from the room piece.
- **Room piece:** now only width, length and checkpoint. `ToDefinition(encounter, enemies)` builds the room with the encounter's enemies in it.
- **Gate:** its room list is now `RoomEntry` rows (a room piece and an encounter, which may be empty). The same piece or encounter can be used any number of times.
- **The check:** `GateDefinitionAsset.EncounterProblems()` lists each spawn or boss that stands outside its paired room. The Inspector logs them as warnings when a gate is edited, and the content test fails on them. The content test also fails while any room piece or gate still holds enemies the old way.
- **Converting today's data:** Hunter System > Split Rooms Into Encounters moves each piece's enemies into an encounter of the same name and turns each gate's piece list into entries. Refresh Content runs it first, so nothing old slips through. It is safe to run again. Result: 7 encounters (Goblin Den, Guard Room, Great Hall, Proving Ground, Raid Barracks, Warlord Chamber, Throne Hall); all 19 gates converted; every room keeps its asset and id. The old fields stay hidden on the assets for the split step only.
- **Scene builder:** makes rooms and encounters separately. The Goblin Den's three goblins are one encounter shared by the warren, Thornwood Hollow and the D trials.
- **Simulation:** untouched. `RoomDefinition` still arrives with its spawns, so snapshots, co-op, checkpoints, party scaling and elites are as before.
- ADR 0006 has a note that pieces no longer hold enemies.

**Evidence:**
- 6 new `EncounterTest` tests: one room with two different fights, one encounter in two rooms with shared definitions, an empty room keeps its checkpoint, a boss placed after the spawns, and the check catching spawns and a boss outside the room.
- 1 new `ContentValidationTest`: no room piece still holds its own enemies. The gate chain test now checks entries, an empty entrance, encounter fit and no old-style rooms.
- **EditMode:** 965 of 965 pass. **PlayMode:** 46 of 46 pass. Refresh Content run after the split changed nothing and made no duplicate encounters. These runs included the uncommitted ticket 92 and 93 changes from other sessions.

Not verified: nobody has opened the new room list in the Inspector. Unity draws it with its default list view.
