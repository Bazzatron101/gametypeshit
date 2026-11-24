# 134: Cooking in town

**What to build:** Hunters cook meals from recipes at an inn's kitchen, before a run. Meals give stat buffs, and cooking more makes them stronger. From the developer, 2026-11-19: foods give stat buffs "so players can make specific buffs for the dungeons"; cooking only in towns.

**Read first:** ADR 0030. `docs/agents/working-a-ticket.md`.

**Blocked by:** 133: Ingredients; 119: Food and camping gear

**Status:** ready-for-human (in the hub find the kitchen counter right of the scribe; press E; cook a simple recipe with ingredients from the market and the wild, and learn a stronger one for 300 gold)

## Decided

- A meal is food (ticket 119): one serving is one ration at camp. It also has a buff: one or two stats raised by a set amount.
- Cooking happens at the kitchen of an inn, in towns and villages, out of gates only.
- **Six simple recipes are known from the start**, one per stat (Strength, Agility, Vitality, Intelligence, Sense, Luck) (developer, 2026-11-22). **Stronger recipes are learned**: bought from inn keepers (each inn sells one or two) or found around the map (ticket 145's pickups).
- **Cooking experience makes buffs stronger** (developer, 2026-11-22): each character counts meals cooked; meals they cook get +10% buff at 25, +20% at 50 and +30% at 100 meals cooked. The strength is fixed into the meal when cooked (a meal remembers its buff).
- Meals keep forever.

## To build

- [x] `MealRecipeDefinition` (ingredients, servings, base buff); asset, content list, config
- [x] Meals as food items carrying their buff (so meals cooked at different experience don't stack as one)
- [x] Each character keeps known recipes and meals-cooked count; save both
- [x] Inn kitchens (a spot in each inn, press E); inn keepers sell recipes
- [x] A cook command; the host checks ingredients and the recipe
- [x] The cooking screen: known recipes, what each needs, what the hunter has, servings, the buff it will give now
- [x] First recipes: the six simple ones (common ingredients, +2 to one stat) and six stronger ones (rarer ingredients, +3 to two stats)
- [x] Tests: cooking uses ingredients and gives servings; an unknown recipe is refused; the buff grows at 25, 50 and 100 cooks; a meal counts as a ration

## Where to work

- Food from ticket 119; inns from `Game/Overworld/TownPlanner.cs`; screen modelled on `Game/ShopPanel.cs`; save in `Simulation/CharacterRecord.cs`

## Comments

**2026-11-24 (agent):** Built. `MealRecipeDefinition` (ingredients, servings, buff, known from start, price) and `KitchenDefinition` (a spot, and the recipes its keeper sells), with `MealRecipeAsset` and `KitchenAsset`. A meal is food: it is kept in the food stacks under `recipe@bonus` (for example `grilled-game@10`), so meals cooked at different experience never stack as one; `FoodById` builds the meal as a food (one ration a serving) with its buff already raised, so camp rations, the shop and saves needed no new rules. Camp's `TakeRations` now also eats meals. Commands on the sell text: `cook:recipe` and `learn:recipe` (host-checked: at a kitchen, out of a gate, known recipe, ingredients in the bag, gold). Each character keeps known recipes and servings cooked (character save version 17, and snapshots). The cooking screen (E at the counter, `CookingPanel`): known recipes with needs, what you hold, servings, the buff as it would be cooked now, and the keeper's recipes for sale. The bag screen lists meals with their buffs.
- Content: 12 recipes. Six known from the start (one per stat, common ingredients, +2). Six stronger (rarer ingredients, +3 to two stats, 300 gold): the guild kitchen's keeper sells two (Dragon-Pepper Roast, Blood Orange Fish); the other four wait for other inns or the found recipes of ticket 145. A placeholder counter stands in the hub, left side, made from an existing material (no new art).
- Decided: "meals cooked" counts servings (a cook of 2 servings adds 2), and the bonus is the one in force when the cook starts. The buff rounds to the nearest whole stat point (+2 at +30% is +3, +2 at +10% stays +2). Inns in the overworld's towns and villages do not exist yet (ticket 89 and the town planner), so only the guild town has a kitchen for now.
- Not done: applying the buff at camp is ticket 135. Not checked by hand: the kitchen screen.
- Tests: `CookingTest` (cooking uses ingredients and gives servings that count as rations, refusals, the keeper teaching, the buff growing at 25, 50 and 100 and fixed into each meal, meals eaten at camp, saves and snapshots, bad recipes) and a content check of the 12 recipes. EditMode 1162 and PlayMode 52 pass.
