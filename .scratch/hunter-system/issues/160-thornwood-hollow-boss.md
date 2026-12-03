# 160: Thornwood Hollow's boss

**What to build:** Thornwood Hollow's own goblin boss. Thornwood stays a goblin gate (rank E, the E to D rank-up quest gate, ticket 109), and each gate has its own boss (ticket 94), so it needs one that no other gate uses; the Goblin Warlord is the Goblin Warren's. From the developer, 2026-12-04 (ticket 69).

**Read first:** `docs/agents/working-a-ticket.md`, tickets 18, 69 and 94.

**Blocked by:** none

**Status:** needs-info (the developer designs this boss's move set)

- [ ] The boss is data (`BossDefinition`), with telegraphed attacks and an enrage, like the Warlord (ticket 18)
- [ ] It ends Thornwood Hollow and gives the clear reward; a clear through the rank-up quest still promotes the world to D (ticket 109)
- [ ] Placeholder look labelled "AI" (memory rule)
- [ ] Party scaling, snapshots and co-op work
- [ ] Tests cover its attacks and the clear

## Notes

**To settle in triage:** its name, its attacks and its enrage. The move set is the developer's to design, so that bosses don't all play the same (ticket 70's 2026-11-18 comment). Moves the simulation can't do yet need new attack kinds, which this ticket then builds.

## Comments
