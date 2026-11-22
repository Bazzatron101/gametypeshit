# 77: Dungeon theme kits

**What to build:** Each race or gate theme has its own room look, so a goblin warren and a beast cave feel like different places while using the same room shapes. Split from ticket 71.

**Read first:** ADR 0002, ADR 0025. `docs/agents/working-a-ticket.md`.

**Blocked by:** 63: Enemy races as data, 75: New room shapes

**Status:** ready-for-agent

- [ ] A theme kit asset holds the look for floors, walls, doorways and features (colours, materials, props)
- [ ] A gate names its theme kit; the same room piece looks different under different kits
- [ ] Two kits for the first pass: goblin warren and beast cave (pairs with ticket 69, Beast gates)
- [ ] Changing a gate's kit is one field; no scene editing
- [ ] Looks are placeholders labelled "AI", in the flat-shaded style (ADR 0002)

## Where to work

- Gate looks today: `Game/GateView.cs`, `Game/GreyboxVisuals.cs`
- New asset beside `Game/RoomPieceAsset.cs`; gates name it in `Game/GateDefinitionAsset.cs`
- Placeholder art in code, labelled "AI" (see the guide)
