# 131: Pay the blacksmith for a set rarity

**What to build:** Instead of crafting themselves, a hunter pays the blacksmith gold to make a piece at a chosen rarity, up to Epic. From the developer, 2026-11-19: "if they use the blacksmith they spend more money to get a higher rarity and that caps at epic".

**Read first:** ADR 0029. `docs/agents/working-a-ticket.md`.

**Blocked by:** 130: Craft your own gear at the blacksmith

**Status:** ready-for-agent

## Decided

- On the crafting screen, each recipe can be made by the smith at Common, Rare or Epic. Legendary is never offered.
- The smith takes the recipe's materials plus gold: the Common price is the recipe's fee × 5; **Rare is 5× the Common price and Epic 25×** (developer, 2026-11-22). Multipliers are configuration values.
- The piece comes out at exactly the chosen rarity.
- The smith's work does not count toward the hunter's crafting experience, and skips the forge minigame (ticket 146).

## To build

- [ ] A "smith makes it" command with a chosen rarity; the host checks gold and materials
- [ ] Prices from the recipe fee and the configured multipliers
- [ ] Three buttons per recipe on the crafting screen with their prices; greyed when short
- [ ] Tests: each rarity comes out as chosen; no Legendary; refused when short; craft count unchanged

## Where to work

- Ticket 130's crafting code and screen
