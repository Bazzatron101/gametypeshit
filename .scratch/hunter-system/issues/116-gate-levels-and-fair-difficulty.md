# 116: Every gate has a level

**What to build:** Each gate is tuned to one level in its rank's band, so a fair difficulty is one number to work out. From the developer, 2026-11-19: a cap of 20 "will keep the tuning of the enemies easy and it wont be hard to calculate a fair difficulty for the players to go against".

**Read first:** ADR 0026, ADR 0010 (party scaling). `docs/agents/working-a-ticket.md`.

**Blocked by:** 112: The level cap is 20

**Status:** ready-for-agent

## Decided

- Each gate has a level within its rank's band (E 1–4, D 5–8, C 9–12, B 13–16, A 17–19, S 20).
- Enemy and boss health and damage = a per-level table (configuration) × each enemy's own multiplier. Retuning one level retunes every gate at it.
- **Fair** (developer, 2026-11-22): a party at the gate's level clears it with a real chance of a death or two; two levels above, it coasts. Tune the table to that using the bot playthrough (below).
- Party-size scaling (ADR 0010) stays on top. Power is never scaled down for over-levelled hunters.
- Existing gates get a level: their rank's first level unless the builder data says otherwise.

## To build

- [ ] `GateDefinition.Level`, set for every gate in the builder
- [ ] A per-level enemy table in configuration (health and damage per level 1–20); enemy definitions hold multipliers instead of raw numbers, converted so today's E-rank gates play the same at level 1
- [ ] The gate board shows each gate's level next to its rank
- [ ] Content check: every gate's level is inside its rank's band
- [ ] A bot playthrough test: a bot party at the gate's level vs two levels above, asserting the higher party takes clearly less damage (a guard against the table being inverted, not an exact balance)
- [ ] Tests: an enemy's health at two gate levels follows the table

## Where to work

- Enemy numbers: `Simulation/Definitions.cs` (`EnemyDefinition`), `Game/EnemyDefinitionAsset.cs`, `Simulation/SimulationWorld.Enemies.cs` (where enemies are made in a room)
- Gates: `Simulation/Gate.cs`, `Game/GateDefinitionAsset.cs`, `Game/GateBoard.cs`
- Scaling: `Simulation/PartyScaling.cs`
- Bot playthroughs: `GatePlaythroughTest`, `Netcode/BotBrain.cs`
