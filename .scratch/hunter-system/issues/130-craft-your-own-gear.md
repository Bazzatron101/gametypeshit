# 130: Craft your own gear at the blacksmith

**What to build:** At a town's blacksmith, a hunter crafts gear themselves from a recipe. The piece comes out at a random rarity, Legendary included, and the more they craft, the better the odds. From the developer, 2026-11-19: "we will let players craft their own items at the blacksmith but they have a chance of getting any rarity and the more they craft the higher the chance of them making legendary gear". ADR 0029.

**Blocked by:** 127: Crafting materials

**Status:** ready-for-agent

- [ ] Recipes are data: the gear piece, its materials and a small gold fee
- [ ] The blacksmith stands at the smithy in towns (ticket 84); walk up and press E to open the crafting screen, never inside a gate
- [ ] The screen lists recipes, what each needs, what the hunter has, and the odds of each rarity for them
- [ ] Crafting uses the materials and fee and makes the piece at a random rarity (Common, Rare, Epic or Legendary)
- [ ] Each character has a crafting experience count; every craft raises it, and it tips the odds toward the rarer tiers, Legendary most of all (configuration values, in whole numbers like ticket 61's odds)
- [ ] **Rarity belongs to the copy:** each crafted piece keeps its own rarity, with that tier's stats and bonuses; a Legendary has the special look. The bag, saves and snapshots carry each copy's rarity
- [ ] Crafting is a player command, so the host rolls it
- [ ] A first set of recipes: each existing armour set and class weapon, from materials of its rank
- [ ] Tests: crafting uses the materials; odds rise with crafting experience; a crafted Legendary keeps its rarity after save and load

## Notes

**To settle in triage:**
- **Odds:** suggested to start at the gate odds (60/28/10/2) and reach about 40/30/20/10 after a hundred crafts.
- **Recipes:** are all known from the start, or found (for example as drops, like scrolls)?
- **Luck:** does Luck tip crafting odds as it does drops?
