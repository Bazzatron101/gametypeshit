# 127: Crafting materials

**What to build:** Materials as a kind of item: overworld materials, and ore and special materials from dungeons. From the developer, 2026-11-19: "crafting materials that are able to be collected in the overworld and special materials and ore thats inside the dungeons". ADR 0029.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] A material is loot (a `LootDefinition`) that stacks in the bag, with a tier (the rank it belongs to) and a sell value; spare materials sell at stores (ADR 0016)
- [ ] A first set of overworld materials (for example wood, stone, herbs, hide, fibre), each in a tier or two
- [ ] A first set of dungeon materials: ore by rank (for example iron at E and D, steel at C and B, a rare ore at A and S) and special materials by race (for example goblin trinkets, wolf pelts, bone dust, mermaid scales, dragon scale)
- [ ] The bag shows materials in their own tab with counts
- [ ] Saves keep material counts; snapshots carry them
- [ ] Placeholder icons labelled "AI"
- [ ] Content check: every material is used by at least one recipe or fusion (once 130 and 132 land)

## Notes

**To settle in triage:** does storage in the hub (story 50) hold materials, so the bag doesn't fill?
