# 134: Cooking in town

**What to build:** Hunters cook meals from recipes at an inn's kitchen, before a run. Meals give stat buffs, and cooking more makes them stronger. From the developer, 2026-11-19: foods give stat buffs "so players can make specific buffs for the dungeons"; cooking only in towns.

**Read first:** ADR 0030. `docs/agents/working-a-ticket.md`.

**Blocked by:** 133: Ingredients; 119: Food and camping gear

**Status:** ready-for-agent

## Decided

- A meal is food (ticket 119): one serving is one ration at camp. It also has a buff: one or two stats raised by a set amount.
- Cooking happens at the kitchen of an inn, in towns and villages, out of gates only.
- **Six simple recipes are known from the start**, one per stat (Strength, Agility, Vitality, Intelligence, Sense, Luck) (developer, 2026-11-22). **Stronger recipes are learned**: bought from inn keepers (each inn sells one or two) or found around the map (ticket 145's pickups).
- **Cooking experience makes buffs stronger** (developer, 2026-11-22): each character counts meals cooked; meals they cook get +10% buff at 25, +20% at 50 and +30% at 100 meals cooked. The strength is fixed into the meal when cooked (a meal remembers its buff).
- Meals keep forever.

## To build

- [ ] `MealRecipeDefinition` (ingredients, servings, base buff); asset, content list, config
- [ ] Meals as food items carrying their buff (so meals cooked at different experience don't stack as one)
- [ ] Each character keeps known recipes and meals-cooked count; save both
- [ ] Inn kitchens (a spot in each inn, press E); inn keepers sell recipes
- [ ] A cook command; the host checks ingredients and the recipe
- [ ] The cooking screen: known recipes, what each needs, what the hunter has, servings, the buff it will give now
- [ ] First recipes: the six simple ones (common ingredients, +2 to one stat) and six stronger ones (rarer ingredients, +3 to two stats)
- [ ] Tests: cooking uses ingredients and gives servings; an unknown recipe is refused; the buff grows at 25, 50 and 100 cooks; a meal counts as a ration

## Where to work

- Food from ticket 119; inns from `Game/Overworld/TownPlanner.cs`; screen modelled on `Game/ShopPanel.cs`; save in `Simulation/CharacterRecord.cs`
