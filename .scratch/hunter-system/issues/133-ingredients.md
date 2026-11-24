# 133: Ingredients

**What to build:** Ingredients for cooking, as a kind of material: gathered, bought and dropped. From the developer, 2026-11-19: a cooking system whose foods give stat buffs.

**Read first:** ADR 0030, ADR 0029. `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials; 128: Gathering spots; 129: Ore and special materials in dungeons

**Status:** ready-for-human (the guild exchange sells flour, salt, oil and rice; press I for the Ingredients list; in the overworld gather lemon, olive, fennel and caper near the town; kill beasts and fish creatures for meat and fish)

## Decided

- Ingredients are materials (ticket 127) with an "ingredient" flag; the bag shows them with food. Hub storage holds them (ticket 144).
- **Gathered** at gathering spots (ticket 128), by region. Sicilian ones fit the map (ADR 0028): lemon, orange, olive, wild fennel, caper, almond.
- **Bought** at town markets: flour, salt, oil, rice.
- **Dropped** in gates as personal loot (ticket 129's drop rules): game meat from beasts, fish from fish creatures; a rare one from elites and bosses (for example dragon pepper from dragon kin).
- Ingredients have a tier like materials; rarer ones go into stronger meals (ticket 134).

## To build

- [x] The ingredient flag on `MaterialDefinition`
- [x] The ingredients above in the builder (12–14 of them), with placeholder icons labelled "AI"
- [x] Gathering spot kinds for the gathered ones, placed by region
- [x] Markets sell the bought ones
- [x] Race and elite/boss drops for the dropped ones
- [x] Tests: each source gives its ingredient; ingredients stack and save like materials

## Where to work

- Ticket 127's material code; ticket 128's spot placement; ticket 129's drop code; stores in `Game/ShopAsset.cs`

## Comments

**2026-11-24 (agent):** Built. `MaterialDefinition` has `IsIngredient`, `Gathered` and `Price`; ingredients stack, save, store and sell like materials. 13 ingredients: gathered lemon, olive, wild fennel, caper (E) and blood orange, almond (C); bought flour, salt, salt, oil and rice at the guild exchange (`buy:` on the shop, price on the material); dropped game meat (beasts), fish fillet (fish creatures) and the rare dragon pepper (dragon kin). A race names an `IngredientId` (about one kill in three; elites one; bosses two or three) and a `RareIngredientId` (elites and bosses only). The gathering planner puts every common gathered ingredient in the town and one at each gate in turn; a C-or-higher gate holds every rare one inside its leak zone. The bag screen lists ingredients apart from materials.
- Decided: "by region" is by gate, as the planner knows gates and not regions. Ingredients carry no icons or art yet (text only), so there is nothing to label "AI".
- Not checked: the overworld spots in the real game (the continent asset is what turns on the planner; tests cover the planner with a small overworld) and the shop and bag screens by hand.
- Tests: `IngredientTest` (planner spots, gathering, market buying, drop rates, rare drops from elites and bosses only, saves) and a content check. The old material count check now counts crafting materials only.
- EditMode 1154 and PlayMode 52 pass, except `SpreadOutStressTest`'s speed limit (1.0 ms), which also fails at an earlier commit here.
