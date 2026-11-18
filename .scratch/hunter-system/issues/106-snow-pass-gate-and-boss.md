# 106: Snow pass: the A to S raid and its boss

**What to build:** The Snow pass gate (riftlands), open from the start, spawning dragon kin: **a raid gate for up to ten players** that carries the **A to S rank-up quest**, ending in its own raid boss that no other gate uses. It sits in the Riftlands but is on the board at A. Split from ticket 94; made the raid by the developer, 2026-11-18.

**Blocked by:** 99: Dragon kin race; 109: Promotions come from quests (for the rank-up)

**Status:** needs-info (the developer designs this boss's move set)

- [ ] The gate's rooms and encounters, made from the room kit, spawning dragon kin; the gate names its race(s)
- [ ] Placed at its site in `ContinentLayout` (gate id set), open from the start
- [ ] Rank A (developer, 2026-11-18), and its own drop list (ticket 61)
- [ ] A raid for up to ten players with split objectives and a phase change (ADR 0023, like the Goblin King's raid in ticket 29), run with the ten-bot harness
- [ ] Its own raid boss as data (`BossDefinition`), with telegraphed attacks; it ends the gate and gives the clear reward
- [ ] Its special quest changes the gate; clearing it through that quest promotes the host's world from A to S straight away (ticket 109); clearing it too early gives only the items
- [ ] Placeholder looks labelled "AI" (memory rule)
- [ ] Party scaling, snapshots and co-op work (solo: see Notes)
- [ ] Tests or a playtest note cover the clear at solo and full-party sizes, and the boss's attacks

## Notes

**To settle in triage:** solo play (the spec wants every gate solo-completable; does this raid scale down to one player, or is it the one gate that needs a party?); whether the Goblin King's crystal-split rules carry over to a dragon kin boss; the boss's name, its attacks and its enrage; the gate's length; its drop list.

## Comments

**2026-11-18 (developer, recorded by agent):** Snow pass carries the **A to S rank-up quest** (ticket 109): cleared through that quest, it promotes the host's world to S straight away; cleared too early, it gives only the items. So it must be on the board at A, even though it sits in the Riftlands.

**2026-11-18 (developer, triage):** - **The boss's move set is the developer's to design,** so that bosses don't all play the same. An agent drafted a roster from the existing sweep, slam and charge; the developer turned it down for that reason. Once the moves are written here, the ticket is ready for an agent. Moves the simulation can't do yet (it has sweep, slam and charge, plus an enrage with adds) need new attack kinds, which the ticket then builds.
- **Gate length and drop list:** whoever builds the gate decides them, to suit the gate.
- **Solo play** (no preference from the developer; the agent's recommendation): the raid scales down to one player. It uses the Goblin King's crystal-split phase (ADR 0023), scaled to the party: one crystal per two players, at least one. With ten players it is the full split.
