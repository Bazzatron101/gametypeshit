# 77: Dungeon theme kits

**What to build:** Each race or gate theme has its own room look, so a goblin warren and a beast cave feel like different places while using the same room shapes. Split from ticket 71.

**Read first:** ADR 0002, ADR 0025. `docs/agents/working-a-ticket.md`.

**Blocked by:** 63: Enemy races as data, 75: New room shapes

**Status:** done (play-test moved to ticket 166)

- [x] A theme kit asset holds the look for floors, walls, doorways and features (colours, materials, props)
- [x] A gate names its theme kit; the same room piece looks different under different kits
- [x] Two kits for the first pass: goblin warren and beast cave (pairs with ticket 69, Beast gates)
- [x] Changing a gate's kit is one field; no scene editing
- [x] Looks are placeholders labelled "AI", in the flat-shaded style (ADR 0002)

## Where to work

- Gate looks today: `Game/GateView.cs`, `Game/GreyboxVisuals.cs`
- New asset beside `Game/RoomPieceAsset.cs`; gates name it in `Game/GateDefinitionAsset.cs`
- Placeholder art in code, labelled "AI" (see the guide)

## Comments

**2026-11-24 (agent):** Built. `GateThemeKitAsset` (`Game/`): the colours of floors, walls, doorway floors, and room features (pillars, ledges and stairs, chests), and a list of props with a count per room. A gate asset has one field, `Theme Kit` (empty is the plain look); its definition carries the kit's id (`GateDefinition.ThemeId`, also on a lower floor's view), and the content asset lists the kits, so changing a gate's look is that one field with no scene editing. `GateView` builds a gate's rooms from the kit: flat materials made in code (named with the AI suffix), and props tucked against the walls at places fixed by a hash of the room and the prop, off checkpoints and the curve's edge. Props: torch, bone pile, stalagmite, mushroom, banner. `RoomFeatureView` takes its colours from the kit too. Two kits are made by the builder: Goblin Warren (earth browns; torches, bone piles, a banner) for the Goblin Warren, the Cellar Warren and the Battlefield, and Beast Cave (grey-green stone; stalagmites, mushrooms, bones) for Thornwood Hollow. The class trials keep the plain look until you choose a kit for them. Shaped rooms (ticket 75) are dressed the same way.
- Decided: the beast cave is on Thornwood Hollow, the only beast gate there is; ticket 69's gates can name it when they exist. Only the stalagmite and the discs and the materials carry the AI suffix in their names; the other prop boxes are named plainly like the rest of the gate's boxes.
- Tests: `ThemeKitTest` (both kits exist and differ, gates name them, a gate's kit is one field, a lower floor wears the gate's kit, ids unique) and `ThemeKitSceneTest` (the warren and the cave are drawn in their own floor colours with their own props, and nothing of the last gate's props is left). EditMode 1244 and PlayMode 56 pass. Not looked at by eye.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166.
