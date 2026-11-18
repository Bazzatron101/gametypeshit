# 97: Fish creatures race

**What to build:** The Fish creatures as an enemy race, for the starting gates that spawn them: Peat camp, and the Lighthouse (with mermaids). Split from ticket 94.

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
- **Types:** which ones (for example a lunging skirmisher and a spitting ranged type).
- **Weakness:** for example extra lightning damage.
- **Look:** scaled, finned, from bog and sea.

## Comments

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **Types:** a lunging skirmisher (the skirmisher behaviour, ticket 65) and a ranged spitter (the archer behaviour, ticket 64).
- **Weakness:** a new standard tag, **lightning**, at 150%. This ticket adds it to `SkillTags.Standard` and re-tags a couple of existing Wizard spells and a couple of Warlock skills as lightning (for example one single-target bolt and one area spell each), in the assets and the scene builder. The content test checks those skills carry it.
- **Look:** scaled, finned, from bog and sea. Placeholder, labelled AI.
