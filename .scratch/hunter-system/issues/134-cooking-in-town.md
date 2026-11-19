# 134: Cooking in town

**What to build:** Hunters cook meals from recipes at a kitchen in town, before a run. From the developer, 2026-11-19: foods give stat buffs "so players can make specific buffs for the dungeons"; cooking only in towns. ADR 0030.

**Blocked by:** 133: Ingredients; 119: Food and camping gear

**Status:** ready-for-agent

- [ ] Recipes are data: ingredients, the meal made, servings per cook, and the meal's buff
- [ ] A kitchen stands at the inn in each town and village (ticket 36); walk up and press E to open the cooking screen
- [ ] The screen lists recipes, what each needs, what the hunter has, the servings it makes and the buff it gives
- [ ] Cooking uses the ingredients and adds the meal's servings to the bag; a meal is food, so one serving is one ration at camp
- [ ] Cooking is a player command, never inside a gate or out in the overworld
- [ ] A first set of recipes: a simple meal for each stat (Strength, Agility, Vitality, Intelligence, Sense, Luck), and a few stronger ones that raise two stats from rarer ingredients
- [ ] Tests: cooking uses the ingredients; a meal counts as a ration at camp

## Notes

**To settle in triage:**
- **Recipes known from the start,** or learned (from an inn keeper, as drops)? Suggested: the simple six known, the stronger ones learned.
- **Do meals spoil?** Suggested: no, like plain food (ticket 119).
- **Cooking experience,** like crafting's (ticket 130), for more servings or stronger buffs? Suggested: not for now.
