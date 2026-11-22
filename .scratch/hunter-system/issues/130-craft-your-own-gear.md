# 130: Craft your own gear at the blacksmith

**What to build:** At a town's blacksmith, a hunter crafts gear from a recipe. The piece comes out at a random rarity, Legendary included, and the more they craft, the better the odds. From the developer, 2026-11-19: "we will let players craft their own items at the blacksmith but they have a chance of getting any rarity and the more they craft the higher the chance of them making legendary gear".

**Read first:** ADR 0029, ticket 61 (rarity). `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials

**Status:** ready-for-agent

## Decided

- Recipes are data: the gear piece, its materials, a small gold fee.
- **Most recipes belong to a blacksmith:** each town's smith has its own list (developer, 2026-11-22). Its recipes are those of the town's region rank and below.
- **Some recipes are found around the map** (developer, 2026-11-22): ticket 145 adds the pickups. A found recipe is known for good and can be made at any smith.
- Crafting uses the materials and fee and makes the piece at a random rarity.
- **Odds** (developer, 2026-11-22): Common/Rare/Epic/Legendary start at 60/28/10/2 and move in a straight line to **25/30/25/20** at 100 crafts, then stay. Each character counts their crafts.
- **Luck tips the odds** the same way it tips drops (developer, 2026-11-22), on top of the craft count.
- **Rarity belongs to the copy** (ADR 0029): a crafted piece keeps its own rarity, with that tier's stats and bonuses; a Legendary has the special look. Dropped gear still comes at its piece's rarity.

## To build

- [ ] `RecipeDefinition` (output gear id, materials and counts, fee); asset, content list, config
- [ ] Each smith (a town's smithy, ticket 84) names its recipe ids; a character keeps found recipe ids
- [ ] Gear copies carry their own rarity: the bag, worn slots, saves (bump `CharacterRecord.Version`) and snapshots hold (gear id, rarity) per copy; stats and looks read the copy's rarity
- [ ] A craft command (at a smith, out of gates); the odds above with craft count and Luck, deterministic
- [ ] The crafting screen: the smith's recipes plus found ones, what each needs, what the hunter has, their odds now, a Craft button
- [ ] First recipes: every existing armour set piece and class weapon, from materials of its rank, spread across the towns' smiths
- [ ] Content check: every material is used by at least one recipe
- [ ] Tests: crafting uses materials and gold; odds at 0, 50 and 100+ crafts; Luck tips them; a crafted Legendary keeps its rarity through save and load and a snapshot

## Where to work

- Rarity and odds: `Simulation/Rarity.cs` (`RarityOddsDefinition`), `Simulation/Gear.cs`, `SimulationWorld.Gear.cs`
- Smiths and towns: `Game/Overworld/TownPlanner.cs`, `Game/Overworld/SettlementTrade.cs`, `Assets/Editor/Overworld/ContinentLayout.cs`
- Screen: a new IMGUI panel modelled on `Game/ShopPanel.cs`
- Tests: `RarityTest`, `GearStatsTest`, `CharacterRecordTest`

## Heads-up

Rarity per copy changes how gear is stored everywhere. Do that change first, with the existing tests passing, before adding crafting.
