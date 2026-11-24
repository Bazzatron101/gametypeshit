# 87: The life round the buildings

**What to build:** The small things that make a place feel lived in: fences, market stalls, carts, crates and barrels, lamp posts, signs, washing lines, benches, wells. Split from ticket 82.

**Read first:** ADR 0015, ticket 83. `docs/agents/working-a-ticket.md`.

**Blocked by:** 83: Streets instead of rings (parent: 82)

**Status:** ready-for-human (open Assets/Scenes/Continent.unity, press Play and walk through Westkeep or the guild town: lamps along the streets, stalls and benches on the square, signs at inns and shops, crates and barrels by the stores, fenced yards)

- [x] A set of small props (placeholder meshes, labelled AI): fence runs, stalls, carts, crates, barrels, lamp posts, hanging signs, benches, washing lines
- [x] Props are placed by rules: lamps along streets, crates and barrels by shops and warehouses, a sign over each inn and shop, fences round gardens and yards
- [x] Props are for looks and do not block (except fences, which block like footprints, with gaps for gates)
- [x] Drawn with instancing per kind, like the nature, so a full town stays cheap
- [x] Tests: props never stand on a street's middle or in a doorway

## Where to work

- `Game/Overworld/TownPlanner.cs` (streets, plots), `Game/Overworld/EnvironmentView.cs` (instanced drawing), `Assets/Editor/Overworld/EnvironmentArtSetup.cs` (placeholder meshes)
- Tests: `EnvironmentTest`, `SettlementTradeTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.

## Comments

**2026-11-24** (Claude)

*Built.* `Game/Overworld/TownProps.cs` lays small props out after a town's buildings, by rules, and the bake adds them to the overworld's buildings (`OverworldTools.PlanTowns`). Nine placeholder kinds (all labelled AI, made in `EnvironmentArtSetup`): lamp post, market stall, cart, crate, barrel, sign, bench, washing line, fence.
- Lamps stand along every street, 14 m apart, alternating sides. Stalls and benches ring the square (six stalls and four benches in the guild town, three in a castle town, two in a village). Each inn and shop has a sign at a front corner; crates and barrels stand on the side walls of shops, stores, the inn and the smithy; carts by stables, warehouses and barns; washing lines behind some houses; fences round about a third of the houses and half the barns, stables and granaries.
- A prop never stands on a street (all four corners stay off every street's width, so never at a junction), in a building, in the clear 2.8 x 3 m in front of any door, on the board's clear ground, on another prop, off buildable ground or past the town's reach. Fences leave the gate gap by the same rule.
- Only the fence blocks (its footprint is 3 x 1.2 m so the ground cells catch it); every other kind is walkable.
- Drawn instanced: a kind flagged `instanced` on the environment asset is skipped by `PlaceBuildings` and drawn by `EnvironmentView.DrawTownProps`, one call per kind and region per 64 m chunk, only within 220 m of the camera.

*Decided.* Props are entries in the overworld's building list, so the bake, the nature clearing and the footprint blocking already handle them. A fence is a thick footprint (3 x 1.2 m) with a thin look: the bake's ground cells are coarser than a rail.

*Not checked.* I have not looked at it in the editor, so how the props read (lamp spacing, stall facing, how many fences) is untested by eye, and I have not measured frame time with the props drawn. The continent was rebaked with them (1591 buildings in all). The test patch was not rebaked (ticket 89 rebuilds the guild town there).

*Tests.* `TownPropsTest` (9): same props every time, nothing on a street, in a doorway or in a building, board and arrival point clear, no overlaps, lamps along streets, signs and crates by the right buildings, stalls on the square, fences leave doors open, buildable ground only, and the asset's kinds are instanced, walkable except the fence, and labelled AI. EditMode 1261 and PlayMode 56 pass.
