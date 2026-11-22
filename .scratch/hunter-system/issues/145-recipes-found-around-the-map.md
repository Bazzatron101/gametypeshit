# 145: Recipes found around the map

**What to build:** Recipe pages lying at places in the overworld. Picking one up teaches its gear or meal recipe for good. From the developer, 2026-11-22: "some are tied to finding the recipes around the map".

**Read first:** ADR 0029, ADR 0030. `docs/agents/working-a-ticket.md`.

**Blocked by:** 130: Craft your own gear; 134: Cooking in town

**Status:** ready-for-agent

## Decided

- A recipe page is a placed object at a landmark, ruin, shrine or viewpoint (not inside gates). Press E to read it; the recipe is learned for good by that character.
- Each page is found once per character; it stays visible but greyed for characters who have it.
- A found gear recipe works at any blacksmith; a found meal recipe at any kitchen.
- First set: 6 gear recipes (stronger than most smiths' recipes) and 4 meal recipes, placed across regions, more in higher-rank regions.

## To build

- [ ] Recipe page sites in `ContinentLayout.cs`, with the recipe id each teaches
- [ ] A read command; the character keeps found recipe ids (ticket 130 and 134 already keep known recipes)
- [ ] The page object (placeholder labelled "AI"), greyed when known
- [ ] Tests: reading teaches the recipe; a second read does nothing; the recipe then works at a smith or kitchen

## Where to work

- `Assets/Editor/Overworld/ContinentLayout.cs`, `Game/Overworld/OverworldMarker.cs`, ticket 130's and 134's recipe code
