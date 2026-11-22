# 87: The life round the buildings

**What to build:** The small things that make a place feel lived in: fences, market stalls, carts, crates and barrels, lamp posts, signs, washing lines, benches, wells. Split from ticket 82.

**Read first:** ADR 0015, ticket 83. `docs/agents/working-a-ticket.md`.

**Blocked by:** 83: Streets instead of rings (parent: 82)

**Status:** ready-for-agent

- [ ] A set of small props (placeholder meshes, labelled AI): fence runs, stalls, carts, crates, barrels, lamp posts, hanging signs, benches, washing lines
- [ ] Props are placed by rules: lamps along streets, crates and barrels by shops and warehouses, a sign over each inn and shop, fences round gardens and yards
- [ ] Props are for looks and do not block (except fences, which block like footprints, with gaps for gates)
- [ ] Drawn with instancing per kind, like the nature, so a full town stays cheap
- [ ] Tests: props never stand on a street's middle or in a doorway

## Where to work

- `Game/Overworld/TownPlanner.cs` (streets, plots), `Game/Overworld/EnvironmentView.cs` (instanced drawing), `Assets/Editor/Overworld/EnvironmentArtSetup.cs` (placeholder meshes)
- Tests: `EnvironmentTest`, `SettlementTradeTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.
