# 119: Food and camping gear

**What to build:** Food and camping gear as items the party brings into a gate for camping. From the developer, 2026-11-19: players "spend food to heal up", and penalties come if "their camping equipment is not in good shape"; gear wears down and is repaired in town.

**Read first:** ADR 0027, ADR 0016 (stores), ADR 0017 (the bag). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

## Decided

- Food is a stackable item bought at town stores. A few kinds; better food costs more and counts as more rations.
- **Food keeps forever** (developer, 2026-11-22).
- **No ready food drops in gates**; gates drop only ingredients (ticket 133) (developer, 2026-11-22).
- Camping gear is an item with a condition (100% new). Better gear wears more slowly. A town trader repairs it for gold.
- In a gate, the party's food is one shared supply: everything anyone carries counts.
- **The camp uses the best-condition gear anyone in the party carries; only that piece wears** (developer, 2026-11-22).

## To build

- [ ] `FoodDefinition` (rations per item, price) and `CampingGearDefinition` (wear per camp, repair cost per point); assets, content lists, config
- [ ] Food stacks in the bag; gear has a condition per copy
- [ ] Stores sell food and camping gear; a repair trader in the guild town
- [ ] Helpers the camp (ticket 120) will call: party ration total, take N rations, best gear in the party, wear it
- [ ] Bag shows ration counts and gear condition
- [ ] Saves keep food counts and each gear copy's condition (bump `CharacterRecord.Version`); snapshots carry them
- [ ] First content: three foods (plain 1 ration, hearty 2, travel rations 1 but cheap), three camping kits (worn, standard, fine)
- [ ] Placeholder icons labelled "AI"
- [ ] Tests: buying; stacking; party ration total across players; best gear picked; wear; repair for gold

## Where to work

- Items: `Simulation/Loot.cs`, `Simulation/Gear.cs`
- Stores: `Game/ShopAsset.cs`, `Game/ShopPanel.cs`, `Simulation/SimulationWorld.Hub.cs`
- Save: `Simulation/CharacterRecord.cs`
- Tests: `HubStoreSceneTest` (PlayMode), `LootTest`
