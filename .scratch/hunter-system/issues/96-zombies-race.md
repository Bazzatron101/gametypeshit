# 96: Zombies race

**What to build:** The Zombies as an enemy race, for the starting gates that spawn them: Old well, Great quarry and South gate (with skeletons). Split from ticket 94.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** ready-for-agent

- [ ] The race is data (a race asset, ticket 63), with its weakness by tag
- [ ] Its own signature types, built on the existing behaviours (archer, skirmisher, brute, healer/buffer) or new ones
- [ ] Every attack is telegraphed and dodgeable (ticket 04)
- [ ] Placeholder looks labelled "AI" (memory rule), reading as monsters, not ordinary creatures (ticket 69)
- [ ] Party scaling, snapshots, co-op and bot teammates work with its types
- [ ] Tests cover each new behaviour, its telegraph and dodge, and snapshots mid-attack

## Notes

**To settle in triage:**
- **Types:** which ones (for example slow brutes that come in numbers, and one that bursts or spreads a sickness).
- **Weakness:** for example extra fire damage.
- **Look:** rotting, slow, many.

## Comments

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **Types:** three.
  - A slow shambler that comes in big numbers: cheap, weak, many. Encounters spawn it in crowds.
  - A bloater: a slow brute that bursts on death in a telegraphed sickness cloud (damage over time while standing in it). This is a new behaviour.
  - A spitter: a ranged type that lobs sickness (the archer behaviour with an arcing shot that leaves a short-lived puddle). The puddle is new.
- **Weakness:** fire 150%.
- **Look:** rotting, slow, many; sickly green-grey. Placeholder, labelled AI.
