# 127: Crafting materials

**What to build:** Materials as a kind of item: overworld materials, and ore and special materials from dungeons. From the developer, 2026-11-19: "crafting materials that are able to be collected in the overworld and special materials and ore thats inside the dungeons".

**Read first:** ADR 0029, ADR 0016 (selling). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

## Decided

- A material is loot that stacks in the bag, with a tier (the rank it belongs to) and a sell value. Spares sell at stores.
- **Hub storage holds materials and ingredients** (developer, 2026-11-22). Storage doesn't exist yet: ticket 144 builds it. This ticket only needs materials to be storable items (stackable, with ids).
- First set, overworld: wood, stone, herb, hide, fibre; each in an E–D tier and a C–B tier (10 materials).
- First set, dungeons: ore by rank (iron E–D, steel C–B, starmetal A–S) and one special material per race: goblin trinket, wolf pelt, boar tusk, bone dust, rotten ichor, fish scale, mermaid pearl, dragon scale (11 materials).

## To build

- [ ] `MaterialDefinition : LootDefinition` (tier, sell value, stack); asset, content list, config
- [ ] Stacks in the bag with counts; a Materials tab in the bag screen
- [ ] The 21 materials in the builder, with placeholder icons labelled "AI"
- [ ] `CharacterRecord` keeps material counts (bump `Version`); snapshots carry them
- [ ] Selling materials at stores, one at a time and "sell all of this"
- [ ] Content check: every material's tier is a real rank (the "used by a recipe" check comes with ticket 130)
- [ ] Tests: stacking; selling; save and load counts

## Where to work

- `Simulation/Loot.cs`, `Simulation/Gear.cs` (model), `Game/GearPanel.cs` (bag), `Game/ShopPanel.cs`, `Simulation/CharacterRecord.cs`, builder data in `Assets/Editor/`
