# 132: Fuse scrolls into stronger ones

**What to build:** Two chosen scrolls of different skills fuse into a scroll for a new, stronger skill, from an authored list of pairs. From the developer, 2026-11-19: "players can combine selected scrolls together to make a more powerful scroll"; different skills fuse. ADR 0029.

**Blocked by:** 113: Skills come from scrolls

**Status:** ready-for-agent

- [ ] Fusions are data: two scroll ids, the new skill's scroll they make, and any materials it takes
- [ ] The fusion screen lets the hunter pick two scrolls from the bag; if the pair is on the list it shows what it makes, otherwise it says they don't fuse
- [ ] Fusing uses up both scrolls (and the materials) and gives the new scroll, which is read like any other (ADR 0026)
- [ ] A fused skill is a normal skill asset, stronger than either part, usually mixing their tags (for example fire + area)
- [ ] Fusing is a player command, never inside a gate
- [ ] A first set of fusions: two per class, built in the builder like other skills
- [ ] Tests: a listed pair fuses; an unlisted pair is refused; both scrolls are used up

## Notes

**To settle in triage:**
- **Where:** at the blacksmith, a separate scribe or mage in towns (suggested), or anywhere out of a gate?
- **Must the hunter know the skills first?** Fusing scrolls only (suggested), or can a known skill be fused too?
- **Class locks of the result:** the classes both parts allow (suggested), or set per fusion?
- **Materials:** do fusions need special dungeon materials (suggested, as a catalyst)?
- **Hidden recipes:** are the pairs shown to the player, or found by trying (and is a failed try free)?
