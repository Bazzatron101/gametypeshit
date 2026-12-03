# 131: Pay the blacksmith for a set rarity

**What to build:** Instead of crafting themselves, a hunter pays the blacksmith gold to make a piece at a chosen rarity, up to Epic. From the developer, 2026-11-19: "if they use the blacksmith they spend more money to get a higher rarity and that caps at epic".

**Read first:** ADR 0029. `docs/agents/working-a-ticket.md`.

**Blocked by:** 130: Craft your own gear at the blacksmith

**Status:** done (play-test moved to ticket 168)

## Decided

- On the crafting screen, each recipe can be made by the smith at Common, Rare or Epic. Legendary is never offered.
- The smith takes the recipe's materials plus gold: the Common price is the recipe's fee × 5; **Rare is 5× the Common price and Epic 25×** (developer, 2026-11-22). Multipliers are configuration values.
- The piece comes out at exactly the chosen rarity.
- The smith's work does not count toward the hunter's crafting experience, and skips the forge minigame (ticket 146).

## To build

- [x] A "smith makes it" command with a chosen rarity; the host checks gold and materials
- [x] Prices from the recipe fee and the configured multipliers
- [x] Three buttons per recipe on the crafting screen with their prices; greyed when short
- [x] Tests: each rarity comes out as chosen; no Legendary; refused when short; craft count unchanged

## Where to work

- Ticket 130's crafting code and screen

## Comments

**2026-11-24 (agent):** Built. A `smith:RECIPE:Rarity` command (on the sell command's text): at a smith, out of a gate, the recipe taught there or found, the materials and the price in gold in hand. The copy comes out at exactly the chosen rarity (Common, Rare or Epic; Legendary and any other name are refused). Price: the recipe's fee times 5 is the Common price, Rare 5 times that and Epic 25 times that; the three multipliers are `RarityOdds.SmithFeeMultiplier`, `SmithRareMultiplier` and `SmithEpicMultiplier` on the content asset. The smith's work adds nothing to the hunter's crafts made and skips the forge. Three buttons per recipe on the crafting screen with prices, greyed when short of gold or materials. A second copy of a kind already held is a duplicate to sell, as for crafting.
- Decided: a recipe with a fee of 0 (a found one) costs 0 gold at every tier, since the price is built from the fee. Set a fee on it if the smith should charge for it.
- Tests (in `CraftingTest`): each of the three rarities comes out as chosen at the scaled price with materials taken and the craft count unchanged; no Legendary; refused when short of gold, short of materials, away from the smith or for an unknown rarity; the multipliers are configuration. EditMode 1198 and PlayMode 52 pass, except `SpreadOutStressTest`'s speed limit, which also fails at earlier commits here. Not checked by hand: the buttons.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 168.
