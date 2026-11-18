# 99: Dragon kin race

**What to build:** The Dragon kin as an enemy race, for the starting gates that spawn them: Snow pass. Split from ticket 94.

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
- **Types:** which ones (for example a shielded brute with a fire breath, and a winged skirmisher).
- **Weakness:** for example resisting fire, taking extra cold or piercing damage.
- **Look:** scaled, horned, part dragon.

## Comments

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **Types:** three.
  - A shielded brute (the brute behaviour, ticket 66) with a telegraphed cone of fire breath. The cone is new.
  - A winged skirmisher that dives: the skirmisher behaviour, with a dive from above as its lunge.
  - A drake caster that strengthens the others (the shaman's strengthen, ticket 67; no heal).
- **Weakness:** fire 25% (they resist it). Arrows find gaps in the scales: projectile 150%.
- **Look:** scaled, horned, part dragon. Placeholder, labelled AI.
