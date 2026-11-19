# 117: Gates have floors

**What to build:** A gate can be a stack of floors joined by stairs down, with the boss on the last floor. From the developer, 2026-11-19: dungeons have "multiple levels" and the player "decends to the next level". ADR 0027.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] A gate is a list of floors; each floor is its own layout of rooms (ADR 0025) with an entrance and, except the last, stairs down
- [ ] Reaching the stairs with the whole party present (living players, not away ones) offers the descent; going down moves everyone to the next floor's entrance
- [ ] The boss is on the last floor; a gate with one floor plays exactly as today
- [ ] Checkpoints, wipes and solo restarts (ADR 0006) work per floor: a wipe returns the party to the latest checkpoint on the floor they are on, and a floor's entrance is a checkpoint
- [ ] Joiners and rejoiners appear on the party's current floor
- [ ] Snapshots carry which floor the party is on; only that floor's rooms are in the world
- [ ] The top-down gate editor view (ticket 74) shows one floor at a time, with a floor picker
- [ ] Tests: going down moves the party; a wipe on floor 2 stays on floor 2; a one-floor gate is unchanged

## Notes

- Camping at the stairs is ticket 120; this ticket's stairs just go down.

**To settle in triage:**
- **Going back up:** can the party return to a floor above, or is the way only down? (Suggested: only down.)
- **A solo restart** with no revives left: back to the gate's entrance (today's rule) or the current floor's?
- **Which gates get floors,** and how many: suggested, 2 floors for E and D gates, 3 for C and above.
