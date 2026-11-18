# 110: Deep mine and its boss, the D to C rank-up

**What to build:** The Deep mine gate (brokenstone, rank D), found through an investigation, ending in its own boss that no other gate uses, and carrying the **D to C rank-up quest**. From the developer, 2026-11-18 (ticket 36's comments).

**Blocked by:** 109: Promotions come from quests (for the rank-up); its races' tickets, once chosen

**Status:** needs-info (the developer designs this boss's move set)

- [ ] The gate's rooms and encounters, made from the room kit; the gate names its race(s)
- [ ] Placed at its site in `ContinentLayout` (gate id set); not open at the start: it appears through an investigation (intel from quests such as protecting carts; walking up to it finds it too)
- [ ] Rank D, and its own drop list (ticket 61)
- [ ] Its special quest changes the gate; clearing it through that quest promotes the host's world from D to C straight away (ticket 109); clearing it too early gives only the items
- [ ] Its own boss as data (`BossDefinition`), with telegraphed attacks and an enrage, like the Warlord (ticket 18); it ends the gate and gives the clear reward
- [ ] Placeholder looks labelled "AI" (memory rule)
- [ ] Solo-completable at every party size; party scaling, snapshots and co-op work
- [ ] Tests or a playtest note cover the clear with and without the quest, at solo and full-party sizes, and the boss's attacks

## Notes

**To settle in triage:** its races (not chosen: it was a story-spawned gate; a collapsed mine suggests skeletons and zombies, or something new); what its quest is and how it changes the gate; the boss's name, attacks and enrage; the gate's length; its drop list. Ticket 36 called it "the beat that opens the Brokenstone hills".

## Comments

**2026-11-18 (developer, triage):** - **The boss's move set is the developer's to design,** so that bosses don't all play the same. An agent drafted a roster from the existing sweep, slam and charge; the developer turned it down for that reason. Once the moves are written here, the ticket is ready for an agent. Moves the simulation can't do yet (it has sweep, slam and charge, plus an enrage with adds) need new attack kinds, which the ticket then builds.
- **Gate length and drop list:** whoever builds the gate decides them, to suit the gate.
- Its races and its rank-up quest are still open (see Notes).
