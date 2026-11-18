# 98: Mermaids race

**What to build:** The Mermaids as an enemy race, for the starting gates that spawn them: Drowned chapel, Riverbed gate, and the Lighthouse (with fish creatures). Split from ticket 94.

**Blocked by:** 63: Enemy races as data, with weaknesses; 97: Fish creatures (adds the lightning tag)

**Status:** ready-for-agent

- [ ] The race is data (a race asset, ticket 63), with its weakness by tag
- [ ] Its own signature types, built on the existing behaviours (archer, skirmisher, brute, healer/buffer) or new ones
- [ ] Every attack is telegraphed and dodgeable (ticket 04)
- [ ] Placeholder looks labelled "AI" (memory rule), reading as monsters, not ordinary creatures (ticket 69)
- [ ] Party scaling, snapshots, co-op and bot teammates work with its types
- [ ] Tests cover each new behaviour, its telegraph and dodge, and snapshots mid-attack

## Notes

**To settle in triage:**
- **Types:** which ones (for example casters that heal or buff, and spear throwers).
- **Weakness:** for example extra lightning damage.
- **Look:** sea-folk, singers and spear carriers.

## Comments

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **Types:** three.
  - A singer who heals and strengthens (the shaman behaviour, ticket 67).
  - A spear thrower (the archer behaviour, ticket 64).
  - A siren: a new behaviour. Her telegraphed song pulls a player toward her for a moment. A dodge or moving out of the cone breaks it.
- **Weakness:** lightning 150%. The tag comes from ticket 97, so this waits for it.
- **Look:** sea-folk, singers and spear carriers. Placeholder, labelled AI.
