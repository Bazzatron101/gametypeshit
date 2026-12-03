# 119: Food and camping gear

**What to build:** Food and camping gear as items the party brings into a gate for camping. From the developer, 2026-11-19: players "spend food to heal up", and penalties come if "their camping equipment is not in good shape"; gear wears down and is repaired in town.

**Read first:** ADR 0027, ADR 0016 (stores), ADR 0017 (the bag). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 166)

## Decided

- Food is a stackable item bought at town stores. A few kinds; better food costs more and counts as more rations.
- **Food keeps forever** (developer, 2026-11-22).
- **No ready food drops in gates**; gates drop only ingredients (ticket 133) (developer, 2026-11-22).
- Camping gear is an item with a condition (100% new). Better gear wears more slowly. A town trader repairs it for gold.
- In a gate, the party's food is one shared supply: everything anyone carries counts.
- **The camp uses the best-condition gear anyone in the party carries; only that piece wears** (developer, 2026-11-22).

## To build

- [x] `FoodDefinition` (rations per item, price) and `CampingGearDefinition` (wear per camp, repair cost per point); assets, content lists, config
- [x] Food stacks in the bag; gear has a condition per copy
- [x] Stores sell food and camping gear; a repair trader in the guild town
- [x] Helpers the camp (ticket 120) will call: party ration total, take N rations, best gear in the party, wear it
- [x] Bag shows ration counts and gear condition
- [x] Saves keep food counts and each gear copy's condition (bump `CharacterRecord.Version`); snapshots carry them
- [x] First content: three foods (plain 1 ration, hearty 2, travel rations 1 but cheap), three camping kits (worn, standard, fine)
- [x] Placeholder icons labelled "AI"
- [x] Tests: buying; stacking; party ration total across players; best gear picked; wear; repair for gold

## Where to work

- Items: `Simulation/Loot.cs`, `Simulation/Gear.cs`
- Stores: `Game/ShopAsset.cs`, `Game/ShopPanel.cs`, `Simulation/SimulationWorld.Hub.cs`
- Save: `Simulation/CharacterRecord.cs`
- Tests: `HubStoreSceneTest` (PlayMode), `LootTest`

## Comments

**2026-11-22 (agent):** Built. `FoodDefinition` (rations, price) and `CampingGearDefinition` (wear per camp, repair cost per point, price) with `FoodAsset` and `CampingGearAsset`, content lists, config. Food stacks per hunter; each kit is its own copy with a condition. Stores sell them through the stock list and `buy:ID` from ticket 142 (the stock now holds potion, food and kit ids). `repair:N` (or `repair:all`) fully repairs a kit at a store whose `Repairs` flag is set, for (100 - condition) x cost per point. The camp helpers (ticket 120 will call them): `PartyRations()`, `TakeRations(n)` (whole items, worst food first, from the lowest player id; refuses with too little), `BestCampKit()`, `WearBestCampKit()`. `CharacterRecord` Version 13 keeps food and each kit's condition; snapshots carry them. First content: Plain Rations (1, 10 gold), Hearty Meal (2, 25), Travel Rations (1, 6); Worn (wear 20, 60 gold), Standard (10, 200), Fine (5, 600) kits. The gear screen shows rations and kit condition; the store panel has Buy and Repair buttons.
- Decided: the repair trader is the Guild Exchange itself (flagged `Repairs`), since the guild town has no other trader yet; a town smithy trader can set the flag later. Food and kits are bought only for now: nothing drops them (ticket 133 adds ingredients). The consequence of a kit at 0 condition ("not in good shape") belongs to the camp (120).
- Not done: placeholder icons (no item icon system). Not seen in play.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166.
