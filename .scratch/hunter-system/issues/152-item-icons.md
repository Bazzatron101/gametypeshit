# 152: Item icons

**What to build:** Every item is shown as text only. Give gear, scrolls, materials, ingredients, food, meals, potions and camping gear an icon, with placeholder icons made in code and a slot on each content asset for real art later. Found in a code review on 2026-12-03: at least ten tickets list icons as not done (113, 119, 121, 127, 133, 137, 141, 142 and others: "no item icon system").

**Read first:** `docs/agents/working-a-ticket.md` (Art: placeholders labelled AI, made from simple shapes in code, as `GearLookSetup.cs` does).

**Blocked by:** none

**Status:** done (play-test moved to ticket 168)

- [x] An icon field on each item asset (`GearDefinitionAsset`, `ScrollDefinitionAsset`, `MaterialDefinitionAsset`, `FoodAsset`, `PotionAsset`, `CampingGearAsset`), read by the screens
- [x] Placeholder icons generated in code: a shape by kind (a blade, a bow, a scroll, an ore, a bottle...) tinted by what it is, with a border coloured by rarity; each file labelled `AI` with an `_AI` suffix
- [x] The bag, gear, store, storage, crafting, scribe, kitchen and camp screens show the icon beside each name
- [x] The HUD's potion and food counts, and the reward shown after a gate, show it too
- [x] `ContentValidationTest` checks every item has an icon
- [ ] A PlayMode test that the gear screen draws an icon for a worn piece

## Notes

- Rarity colours already exist (`GearText.RarityColour`); the border uses the same ones.

## Comments

**2026-12-03** (Claude)

*Built.*
- **On the assets:** an `icon` field on `GearDefinitionAsset`, `ScrollDefinitionAsset`, `MaterialDefinitionAsset` (ingredients are materials), `FoodAsset`, `MealRecipeAsset` (a cooked meal shows its recipe's), `PotionAsset` and `CampingGearAsset`, through one interface, `IItemIcon`.
- **The lookup:** `ItemIcons` maps the ids the world uses to pictures, so a rarity copy of gear (`id#Epic`) shows its piece's and a meal (`recipe@10`) its recipe's. It's built when a scene's `SimulationRunner` wakes. `ItemIcons.Layout`, `LabelRow` and `Draw` show an icon in a small frame, in the rarity's colour for gear (`GearText.RarityColour`) and dark for everything else.
- **Placeholders:** `Editor/ItemIconSetup.cs` (Hunter System > Content > Make Placeholder Item Icons, and run by Refresh Content) draws 238 icons of 64 × 64 from simple shapes with an outline. Weapons are a blade, a bow (projectile and physical), fists (knuckles and wraps) or a staff with an orb (magic and summon). Armour is a helm, a vest, a glove, a boot or an amulet by slot, tinted fire red, holy gold, magic blue, summon green, or steel or leather. Materials are a rock (ores, stone), a log, a hide, a sack (flour, rice, salt), a bottle (oil), a fruit with a leaf (ingredients), or a gem in its own colour (beast parts). Scrolls are parchment with a coloured seal, food and meals bowls, the mana potion a blue bottle, camping kits tents. Each is saved as `Assets/Art/Icons/<Kind>/<Name>_AI.png` with the `AI` label; an icon without that label (drawn by hand) is never replaced.
- **Screens:** the gear screen (worn slots, the bag, meals, kits, scrolls, materials, ingredients), the store (everything for sale and to sell), the storage chest, the anvil (the piece a recipe makes), the scribe (scrolls, materials), the kitchen (recipes) and the camp's meal vote.
- **HUD:** the mana potion beside "[Q] potions", and the reward's picture beside the gate's notice line (a clear's reward, an elite's spoils, a found scroll).

*Decided.* Rarity is a frame drawn at runtime, not part of the picture, so one icon serves every rarity copy of a piece. The HUD has no food count, so nothing there needed an icon.

*Not done, and why.* The sixth box asked for a PlayMode test that the gear screen draws an icon; IMGUI does not draw in batch mode (ticket 154), so `ItemIconSceneTest` checks instead that in a real scene the worn weapon's icon is found for the screen, and nobody has looked at the screens in the game yet. The box stays open.

*Tests.* New: `ContentValidationTest.EveryItemHasAnIconAndEveryPlaceholderIsLabelled`, `ItemIconsTest` (rarity copies and meals find their item's picture), `ItemIconSceneTest`. EditMode 1327 of 1328, PlayMode 58 of 59 (the skips as before). `working-a-ticket.md` says how a new kind of item gets its icon. Refresh Content also re-saved a few older material assets with their default fields written out (no value changed).


**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 168. Its open box (seeing the icons drawn on the gear screen) can't be automated, since IMGUI does not draw in batch mode, so it is part of the play-test.
