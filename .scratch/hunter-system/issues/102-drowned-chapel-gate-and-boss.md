# 102: Drowned chapel: the gate and its boss

**What to build:** The Drowned chapel gate (fenward), open from the start, spawning mermaids, and ending in its own boss that no other gate uses. The Fenward mire's first gate, known to the guild. Split from ticket 94.

**Blocked by:** 98: Mermaids race

**Status:** needs-info (the developer designs this boss's move set)

- [ ] The gate's rooms and encounters, made from the room kit, spawning mermaids; the gate names its race(s)
- [ ] Placed at its site in `ContinentLayout` (gate id set), open from the start
- [ ] Rank B (developer, 2026-11-18), and its own drop list (ticket 61)
- [ ] Its own boss as data (`BossDefinition`), with telegraphed attacks and an enrage, like the Warlord (ticket 18); it ends the gate and gives the clear reward
- [ ] Placeholder looks labelled "AI" (memory rule)
- [ ] Solo-completable at every party size; party scaling, snapshots and co-op work
- [ ] Tests or a playtest note cover the clear at solo and full-party sizes, and the boss's attacks

## Notes

**To settle in triage:** the boss's name, its attacks and its enrage; the gate's length; its drop list.

## Comments

**2026-11-18 (developer, recorded by agent):** The Drowned chapel carries the **B to A rank-up quest** (ticket 109): cleared through that quest, it promotes the host's world to A straight away; cleared too early, it gives only the items.

**2026-11-18 (developer, triage):** - **The boss's move set is the developer's to design,** so that bosses don't all play the same. An agent drafted a roster from the existing sweep, slam and charge; the developer turned it down for that reason. Once the moves are written here, the ticket is ready for an agent. Moves the simulation can't do yet (it has sweep, slam and charge, plus an enrage with adds) need new attack kinds, which the ticket then builds.
- **Gate length and drop list:** whoever builds the gate decides them, to suit the gate.
