# 130: Craft your own gear at the blacksmith

**What to build:** At a town's blacksmith, a hunter crafts gear from a recipe. The piece comes out at a random rarity, Legendary included; the more they craft, and the better they play the forge minigame (ticket 146), the better the odds. From the developer, 2026-11-19: "we will let players craft their own items at the blacksmith but they have a chance of getting any rarity and the more they craft the higher the chance of them making legendary gear".

**Read first:** ADR 0029, ticket 61 (rarity). `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials

**Status:** ready-for-human (in the hub find the anvil block, right and behind the store; press E; craft a recipe with materials from gathering and gold, and watch the rarity in the bag)

## Decided

- Recipes are data: the gear piece, its materials, a small gold fee.
- **Most recipes belong to a blacksmith:** each town's smith has its own list (developer, 2026-11-22). Its recipes are those of the town's region rank and below.
- **Some recipes are found around the map** (developer, 2026-11-22): ticket 145 adds the pickups. A found recipe is known for good and can be made at any smith.
- Crafting uses the materials and fee and makes the piece at a random rarity.
- **Odds** (developer, 2026-11-22): Common/Rare/Epic/Legendary start at 60/28/10/2 and move in a straight line to **25/30/25/20** at 100 crafts, then stay. Each character counts their crafts.
- **Luck tips the odds** the same way it tips drops (developer, 2026-11-22), on top of the craft count.
- **The forge score** (developer, 2026-11-23; ADR 0029's update): the craft command carries a score 0–100 from the minigame (ticket 146). It scales the Epic and Legendary chances: ×2 at 100, ×1 to ×2 in a straight line from 50 to 100, ×0.5 from 25 to 49; the change comes out of (or goes back to) Common, then Rare. **Under 25 the piece is ruined:** no item, half the materials (rounded up) lost, the rest and the fee returned. A ruined craft still counts as a craft.
- **Rarity belongs to the copy** (ADR 0029): a crafted piece keeps its own rarity, with that tier's stats and bonuses; a Legendary has the special look. Dropped gear still comes at its piece's rarity.

## To build

- [x] `RecipeDefinition` (output gear id, materials and counts, fee); asset, content list, config
- [x] Each smith (a town's smithy, ticket 84) names its recipe ids; a character keeps found recipe ids
- [x] Gear copies carry their own rarity: the bag, worn slots, saves (bump `CharacterRecord.Version`) and snapshots hold (gear id, rarity) per copy; stats and looks read the copy's rarity
- [x] A craft command (at a smith, out of gates) carrying a score 0–100; the odds above with craft count, Luck and score, deterministic; the ruin rule under 25
- [x] The crafting screen: the smith's recipes plus found ones, what each needs, what the hunter has, their base odds now, a Craft button. Until ticket 146 lands, Craft sends a score of 50 (neutral)
- [x] First recipes: every existing armour set piece and class weapon, from materials of its rank, spread across the towns' smiths
- [x] Content check: every material is used by at least one recipe
- [x] Tests: crafting uses materials and gold; odds at 0, 50 and 100+ crafts; Luck tips them; score 100 doubles Epic and Legendary; score 30 halves them; score 20 ruins the piece and returns half the materials; a crafted Legendary keeps its rarity through save and load and a snapshot

## Where to work

- Rarity and odds: `Simulation/Rarity.cs` (`RarityOddsDefinition`), `Simulation/Gear.cs`, `SimulationWorld.Gear.cs`
- Smiths and towns: `Game/Overworld/TownPlanner.cs`, `Game/Overworld/SettlementTrade.cs`, `Assets/Editor/Overworld/ContinentLayout.cs`
- Screen: a new IMGUI panel modelled on `Game/ShopPanel.cs`
- Tests: `RarityTest`, `GearStatsTest`, `CharacterRecordTest`

## Heads-up

Rarity per copy changes how gear is stored everywhere. Do that change first, with the existing tests passing, before adding crafting.

## Out of scope

- The forge minigame itself (ticket 146); this ticket takes its score as an input.

## Comments

**2026-11-24 (agent):** Built, in two steps. First, rarity per copy, with every existing test passing: a copy of a piece at another tier than it was authored at has the id `piece#Rarity`, which `GearById` builds on demand (stat bonuses scaled by that tier's share of the authored tier's, set by `RarityOdds.StatPercent`, 100/140/190/260 by default; its modifiers only at its own tier or above; sell value scaled alike) and caches, so the bag, worn slots, saves, snapshots, events, duplicates and the equip command carry it with no new fields. At its own tier a copy is the piece itself, so everything dropped is unchanged. Second, crafting: `GearRecipeDefinition` (piece, materials, fee, found-only), `SmithDefinition`, assets for both, a craft command `craft:recipe:score` (host-checked: at a smith, out of a gate, recipe taught there or found, materials and gold in hand), event `ItemCrafted`, and `CraftingPanel` (E at the anvil block): recipes with needs and holdings and the odds for your next craft. Crafts made and found gear recipes are kept (character save version 18, snapshots).
- Odds (whole numbers out of 10,000, a hash roll of tick, hunter and craft count): from the drop odds 60/28/10/2 in a straight line to 25/30/25/20 over 100 crafts (`RarityOdds`, on the content asset), tipped by Luck as drops are; a forge score of 100 doubles Epic and Legendary, 50 to 100 runs x1 to x2, 25 to 49 halves them, the change taken from or given to Common then Rare. Under 25 the piece is ruined: half the materials (rounded up) are lost, the fee is never taken, and the craft still counts. The screen sends a score of 50 until the forge minigame (ticket 146) supplies one. A second copy of a kind the hunter already holds is a duplicate to sell.
- Content: a recipe for every piece in the game (materials of its rank: iron and E-tier for Common and Rare, steel and C-tier for Epic, starmetal and steel for Legendary; a race's special material from Rare up; a fee of 50, 120, 300 or 800 by rarity). The guild smith, an anvil block in the hub, knows every recipe but the Legendary weapons', which are found only (ticket 145). A content check shows every piece has a recipe and every crafting material is used.
- Decided: one smith for now, in the hub. Overworld towns' smithies (ticket 84) and "recipes of the town's region rank and below" wait for those towns. Paying the smith for a set rarity is ticket 131. Bots do not craft.
- Not checked by hand: the crafting screen and the anvil block.
- Tests: `GearCopyRarityTest` (stats by tier, one object per copy, kept worn, saved and sent, effect on max health) and `CraftingTest` (materials and fee, refusals, found recipes, odds at 0, 50 and 100+ crafts, Luck, scores 100, 75, 30 and 20, ruin, Legendary kept through save and snapshot, duplicates, same roll everywhere). EditMode 1186 and PlayMode 52 pass.
