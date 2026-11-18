# 95: Skeletons race

**What to build:** The Skeletons as an enemy race, for the starting gates that spawn them: Old well, Great quarry and South gate (with zombies), and the Battlefield raid (with goblins). Split from ticket 94.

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
- **Types:** which ones (for example skeleton archers and quick skirmishers).
- **Weakness:** for example extra blunt or holy damage.
- **Look:** bones and old armour.

## Comments

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **Types:** a skeleton archer (the archer behaviour, ticket 64) and a quick sword skirmisher (the skirmisher behaviour, ticket 65).
- **Weakness:** holy 150%. Arrows pass through bones: projectile 75%.
- **Look:** bones and old armour, pale grey. Placeholder, labelled AI.
