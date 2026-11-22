# 133: Ingredients

**What to build:** Ingredients for cooking, as a kind of material: gathered, bought and dropped. From the developer, 2026-11-19: a cooking system whose foods give stat buffs.

**Read first:** ADR 0030, ADR 0029. `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials; 128: Gathering spots; 129: Ore and special materials in dungeons

**Status:** ready-for-agent

## Decided

- Ingredients are materials (ticket 127) with an "ingredient" flag; the bag shows them with food. Hub storage holds them (ticket 144).
- **Gathered** at gathering spots (ticket 128), by region. Sicilian ones fit the map (ADR 0028): lemon, orange, olive, wild fennel, caper, almond.
- **Bought** at town markets: flour, salt, oil, rice.
- **Dropped** in gates as personal loot (ticket 129's drop rules): game meat from beasts, fish from fish creatures; a rare one from elites and bosses (for example dragon pepper from dragon kin).
- Ingredients have a tier like materials; rarer ones go into stronger meals (ticket 134).

## To build

- [ ] The ingredient flag on `MaterialDefinition`
- [ ] The ingredients above in the builder (12–14 of them), with placeholder icons labelled "AI"
- [ ] Gathering spot kinds for the gathered ones, placed by region
- [ ] Markets sell the bought ones
- [ ] Race and elite/boss drops for the dropped ones
- [ ] Tests: each source gives its ingredient; ingredients stack and save like materials

## Where to work

- Ticket 127's material code; ticket 128's spot placement; ticket 129's drop code; stores in `Game/ShopAsset.cs`
