# 86: Farms and fields round villages

**What to build:** Farmland round villages and outside castle walls: fields of crops, fences and hedges, barns and a windmill, so open land between places looks worked. Split from ticket 82.

**Read first:** ADR 0015, ticket 84. `docs/agents/working-a-ticket.md`.

**Blocked by:** 84: More building kinds (parent: 82)

**Status:** ready-for-human (open Assets/Scenes/Continent.unity, press Play and walk out of a farming village such as Midland town or Farwatch: fields of wheat, vegetables, an orchard and a fenced pasture, barns, farmhouses and a windmill)

- [x] Fields are patches of crop on flat open ground round a village or castle: wheat, vegetables, an orchard, a pasture with fences
- [x] Barns and farmhouses stand among the fields; a farming village has a windmill
- [x] Fields keep off roads, water and steep ground, and the nature scatter keeps out of them (no trees in a wheat field)
- [x] Fields can be walked through (crops are for looks); fences and buildings block like other footprints
- [x] Tests: fields only on flat dry land, never on a road; nature does not grow in them

## Where to work

- Town and land generation: `Game/Overworld/TownPlanner.cs`, `Game/Overworld/SettlementTrade.cs`, `Game/Overworld/TradeGrounds.cs`, `Game/Overworld/EnvironmentScatter.cs`
- Tests: `SettlementTradeTest`, `EnvironmentTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.

## Comments

**2026-11-24** (Claude)

*Built.* `Game/Overworld/FarmFields.cs` lays farmland round every village and castle town at bake time (the guild town gets none). Six new placeholder kinds, labelled AI: wheat field, vegetable field, orchard, pasture (all flat, walked through and drawn instanced), a farmhouse and a windmill (they block).
- A farming place gets nine fields, a windmill, two farmhouses and two barns; any other village three fields, a farmhouse and a barn. Fields come in a mixed order (wheat, pasture, vegetables, orchard...).
- They go on random spots, nearer the place first, within 70 m of its edge. A spot must be dry and buildable, off roads (1.5 m), off the streets, not under another piece and not rising or falling more than 1 m under the field. Houses and barns stand beside a field already laid down, door to the place.
- Each pasture is fenced all round in runs of about 3 m with a 3 m gate gap on its door side (the fence from ticket 87, which blocks).
- Nature stays out of them for free: the bake already clears a circle round every building's footprint, and a test checks that on the baked continent.
- The continent was rebaked: 2003 buildings, fields round every place bar Southport, which found no flat dry ground (0 fields).

*Decided.* Fields are `BuildingKind`s with `walkable` and `instanced` set, so the bake, the nature clearing and instanced drawing from ticket 87 carry them; fields draw out to 420 m so farmland shows from a hill. A flat mesh has a soil skirt that reaches 0.8 m under the ground so a gentle slope shows no gap. The guild town and Southport's lack of fields are left as they are.

*Not checked.* I have not looked at it in the editor: how the fields sit on real slopes, whether nine fields is too many or too few, and whether the windmill and pastures read well. No frame times measured.

*Tests.* `FarmFieldsTest` (9): kinds and counts by trade and a windmill only for farming, barns and farmhouses among the fields, same land gives same farm and nothing overlaps, outside the place and off streets, off roads and water and steep ground, pastures fenced with a gate, no farmland for the guild town, the asset's kinds, and nature cleared under every field of the baked continent. EditMode 1270 and PlayMode 56 pass.
