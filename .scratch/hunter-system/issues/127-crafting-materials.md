# 127: Crafting materials

**What to build:** Materials as a kind of item: overworld materials, and ore and special materials from dungeons. From the developer, 2026-11-19: "crafting materials that are able to be collected in the overworld and special materials and ore thats inside the dungeons".

**Read first:** ADR 0029, ADR 0016 (selling). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 168)

## Decided

- A material is loot that stacks in the bag, with a tier (the rank it belongs to) and a sell value. Spares sell at stores.
- **Hub storage holds materials and ingredients** (developer, 2026-11-22). Storage doesn't exist yet: ticket 144 builds it. This ticket only needs materials to be storable items (stackable, with ids).
- First set, overworld: wood, stone, herb, hide, fibre; each in an E–D tier and a C–B tier (10 materials).
- First set, dungeons: ore by rank (iron E–D, steel C–B, starmetal A–S) and one special material per race: goblin trinket, wolf pelt, boar tusk, bone dust, rotten ichor, fish scale, mermaid pearl, dragon scale (11 materials).

## To build

- [x] `MaterialDefinition : LootDefinition` (tier, sell value, stack); asset, content list, config
- [x] Stacks in the bag with counts; a Materials tab in the bag screen
- [x] The 21 materials in the builder, with placeholder icons labelled "AI"
- [x] `CharacterRecord` keeps material counts (bump `Version`); snapshots carry them
- [x] Selling materials at stores, one at a time and "sell all of this"
- [x] Content check: every material's tier is a real rank (the "used by a recipe" check comes with ticket 130)
- [x] Tests: stacking; selling; save and load counts

## Where to work

- `Simulation/Loot.cs`, `Simulation/Gear.cs` (model), `Game/GearPanel.cs` (bag), `Game/ShopPanel.cs`, `Simulation/CharacterRecord.cs`, builder data in `Assets/Editor/`

## Comments

**2026-11-22 (agent):** Built. `MaterialDefinition : LootDefinition` (`Tier`, `SellValue`) in `Simulation/Materials.cs`; `MaterialDefinitionAsset`, a materials list on `GameContentAsset`, `SimulationConfig.Materials`. Stacks live on the player as id to count (`GrantMaterial`, `MaterialCount`); `CharacterRecord` Version 9 and snapshots carry them (a material the game no longer has is dropped on load). Selling reuses the sell command: the item id sells one, `all:<id>` sells the stack. The gear screen lists materials in the left column (a list, not a separate tab) and the store panel has "Sell one" and "Sell all". The builder makes the 21 materials (ids like `wood-e`, `wood-c`, `iron`, `wolf-pelt`).
- Decided: a tier is the band's lowest rank (E for E-D, C for C-B, A for A-S). The special materials' tiers are my guess (goblin, wolf, boar E; bone dust, ichor, fish scale, pearl C; dragon scale A).
- Not done: icons. There is no icon system for any item yet, so there is nothing to label "AI". The "used by a recipe" check comes with 130. Not seen in the game (IMGUI).

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 168.
