# 152: Item icons

**What to build:** Every item is shown as text only. Give gear, scrolls, materials, ingredients, food, meals, potions and camping gear an icon, with placeholder icons made in code and a slot on each content asset for real art later. Found in a code review on 2026-12-03: at least ten tickets list icons as not done (113, 119, 121, 127, 133, 137, 141, 142 and others: "no item icon system").

**Read first:** `docs/agents/working-a-ticket.md` (Art: placeholders labelled AI, made from simple shapes in code, as `GearLookSetup.cs` does).

**Blocked by:** none

**Status:** needs-triage

- [ ] An icon field on each item asset (`GearDefinitionAsset`, `ScrollDefinitionAsset`, `MaterialDefinitionAsset`, `FoodAsset`, `PotionAsset`, `CampingGearAsset`), read by the screens
- [ ] Placeholder icons generated in code: a shape by kind (a blade, a bow, a scroll, an ore, a bottle...) tinted by what it is, with a border coloured by rarity; each file labelled `AI` with an `_AI` suffix
- [ ] The bag, gear, store, storage, crafting, scribe, kitchen and camp screens show the icon beside each name
- [ ] The HUD's potion and food counts, and the reward shown after a gate, show it too
- [ ] `ContentValidationTest` checks every item has an icon
- [ ] A PlayMode test that the gear screen draws an icon for a worn piece

## Notes

- Rarity colours already exist (`GearText.RarityColour`); the border uses the same ones.

## Comments
