# 86: Farms and fields round villages

**What to build:** Farmland round villages and outside castle walls: fields of crops, fences and hedges, barns and a windmill, so open land between places looks worked. Split from ticket 82.

**Read first:** ADR 0015, ticket 84. `docs/agents/working-a-ticket.md`.

**Blocked by:** 84: More building kinds (parent: 82)

**Status:** ready-for-agent

- [ ] Fields are patches of crop on flat open ground round a village or castle: wheat, vegetables, an orchard, a pasture with fences
- [ ] Barns and farmhouses stand among the fields; a farming village has a windmill
- [ ] Fields keep off roads, water and steep ground, and the nature scatter keeps out of them (no trees in a wheat field)
- [ ] Fields can be walked through (crops are for looks); fences and buildings block like other footprints
- [ ] Tests: fields only on flat dry land, never on a road; nature does not grow in them

## Where to work

- Town and land generation: `Game/Overworld/TownPlanner.cs`, `Game/Overworld/SettlementTrade.cs`, `Game/Overworld/TradeGrounds.cs`, `Game/Overworld/EnvironmentScatter.cs`
- Tests: `SettlementTradeTest`, `EnvironmentTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.
