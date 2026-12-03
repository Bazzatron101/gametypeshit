# 116: Every gate has a level

**What to build:** Each gate is tuned to one level in its rank's band, so a fair difficulty is one number to work out. From the developer, 2026-11-19: a cap of 20 "will keep the tuning of the enemies easy and it wont be hard to calculate a fair difficulty for the players to go against".

**Read first:** ADR 0026, ADR 0010 (party scaling). `docs/agents/working-a-ticket.md`.

**Blocked by:** 112: The level cap is 20

**Status:** done (play-test moved to ticket 166)

## Decided

- Each gate has a level within its rank's band (E 1â€“4, D 5â€“8, C 9â€“12, B 13â€“16, A 17â€“19, S 20).
- Enemy and boss health and damage = a per-level table (configuration) Ã— each enemy's own multiplier. Retuning one level retunes every gate at it.
- **Fair** (developer, 2026-11-22): a party at the gate's level clears it with a real chance of a death or two; two levels above, it coasts. Tune the table to that using the bot playthrough (below).
- Party-size scaling (ADR 0010) stays on top. Power is never scaled down for over-levelled hunters.
- Existing gates get a level: their rank's first level unless the builder data says otherwise.

## To build

- [x] `GateDefinition.Level`, set for every gate in the builder
- [x] A per-level enemy table in configuration (health and damage per level 1â€“20); enemy definitions hold multipliers instead of raw numbers, converted so today's E-rank gates play the same at level 1
- [x] The gate board shows each gate's level next to its rank
- [x] Content check: every gate's level is inside its rank's band
- [x] A bot playthrough test: a bot party at the gate's level vs two levels above, asserting the higher party takes clearly less damage (a guard against the table being inverted, not an exact balance)
- [x] Tests: an enemy's health at two gate levels follows the table

## Where to work

- Enemy numbers: `Simulation/Definitions.cs` (`EnemyDefinition`), `Game/EnemyDefinitionAsset.cs`, `Simulation/SimulationWorld.Enemies.cs` (where enemies are made in a room)
- Gates: `Simulation/Gate.cs`, `Game/GateDefinitionAsset.cs`, `Game/GateBoard.cs`
- Scaling: `Simulation/PartyScaling.cs`
- Bot playthroughs: `GatePlaythroughTest`, `Netcode/BotBrain.cs`

## Comments

**2026-11-23 (agent):** Built. `GateDefinition.Level` (0 = the first level of its rank) with `GateDefinitionAsset.level`. Two tables on the progression asset, `enemyHealthPercentByLevel` and `enemyDamagePercentByLevel` (20 entries each, level 1 = 100 so level 1 plays as before; first pass 25 % more health and 12.5 % more damage a level, so level 20 is about 70 times the health and 8 times the damage). Gate enemies, a boss's added help and floors take them through `CurrentPartyTier`: the gate's level table times the party-size tier, never scaled down for over-levelled hunters. The board shows `[C, Lv 9]` next to a gate. Content check: a gate's level is inside its rank's band (and the tables are 20 long, start at 100 and rise).
- Decided differently: enemy definitions keep their raw numbers, which now mean level 1 numbers, instead of being turned into multipliers; the table multiplies them, so nothing was converted. No builder gate sets an explicit level yet, so each gate is at its rank's first level (the trials at D are level 5, the Battlefield level 9); that makes them much tougher than before, which the tables should be tuned against in play.
- The bot test (`GateLevelTest`) shows a level 7 bot takes clearly less damage than a level 5 one at a level 5 gate. `RaidBotTest` now runs the Battlefield at level 1 and three hunters a crystal, as it is the ten-bot crystal split. The tables are first guesses: tune them in play.


**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166.
