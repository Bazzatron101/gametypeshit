# 145: Recipes found around the map

**What to build:** Recipe pages lying at places in the overworld. Picking one up teaches its gear or meal recipe for good. From the developer, 2026-11-22: "some are tied to finding the recipes around the map".

**Read first:** ADR 0029, ADR 0030. `docs/agents/working-a-ticket.md`.

**Blocked by:** 130: Craft your own gear; 134: Cooking in town

**Status:** ready-for-human (walk out into the overworld; yellow slabs stand off to the side of the gates, brightest near the hardest; press E at one to read it, then try the recipe at the smith or the kitchen)

## Decided

- A recipe page is a placed object at a landmark, ruin, shrine or viewpoint (not inside gates). Press E to read it; the recipe is learned for good by that character.
- Each page is found once per character; it stays visible but greyed for characters who have it.
- A found gear recipe works at any blacksmith; a found meal recipe at any kitchen.
- First set: 6 gear recipes (stronger than most smiths' recipes) and 4 meal recipes, placed across regions, more in higher-rank regions.

## To build

- [x] Recipe page sites in `ContinentLayout.cs`, with the recipe id each teaches
- [x] A read command; the character keeps found recipe ids (ticket 130 and 134 already keep known recipes)
- [x] The page object (placeholder labelled "AI"), greyed when known
- [x] Tests: reading teaches the recipe; a second read does nothing; the recipe then works at a smith or kitchen

## Where to work

- `Assets/Editor/Overworld/ContinentLayout.cs`, `Game/Overworld/OverworldMarker.cs`, ticket 130's and 134's recipe code

## Comments

**2026-11-24 (agent):** Built. `RecipePage` (a place, and the gear or meal recipe it teaches) and `RecipePagePlanner`: a page for every recipe no smith teaches and no kitchen sells, placed from the gate sites the way gathering spots are (so a new layout or a re-bake does not lose them). The gate sites are ordered highest rank first and the pages go round them in that order, gear recipes first, so the hardest regions hold the most and the strongest; each page lies off to the side of a gate's entrance, outside its leak zone. A read command (`readpage:ID`, E near a page) teaches the recipe: gear to `KnownGearRecipes` (works at any smith, ticket 130) and meal to `KnownRecipes` (works at any kitchen, ticket 134); the character already keeps both, so the page is found once per character and greyed afterwards. `RecipePageView` draws a placeholder slab (named with the AI suffix, no art file) and says "Press E to read the page". With the content as it is that is 8 gear pages (every Legendary weapon's recipe) and 4 meal pages (the stronger meals no inn sells).
- Decided differently: the pages are planned from the gate sites in code rather than written into `ContinentLayout.cs`: the Sicily map (tickets 122 to 126) will move every site, and a planner follows them for free. If you want hand-placed pages, `OverworldDefinition.RecipePages` takes a list and wins over the planner. Also, 8 gear pages, not 6: every Legendary weapon's recipe is found only.
- Not checked by hand: the slabs and the prompt in the real overworld (tests cover the planner and the read with a small overworld).
- Tests: `RecipePageTest` (a page for each unsold recipe, hardest gate first, gear and meal reads teach once and then work at the smith and kitchen, out of reach and wrong id do nothing, once per character and kept in the save) and a content check of the page counts. EditMode 1193 and PlayMode 52 pass, except `SpreadOutStressTest`'s speed limit (1.01 ms against 1.0), which also fails at earlier commits here.
