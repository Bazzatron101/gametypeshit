# 69: Beast gates

**What to build:** Gates that spawn the Beasts race, so players meet wolves and boars in their own places. Gates also say which race(s) they spawn. Split from ticket 62.

**Read first:** ADR 0015, tickets 63 and 61. `docs/agents/working-a-ticket.md`.

**Blocked by:** 65: Wolf, 66: Armoured boar (and 68: Elites, if it is done first)

**Status:** ready-for-agent

- [ ] A gate names the race(s) it spawns; existing goblin gates keep working unchanged
- [ ] At least one Beast gate placed in the overworld, with rooms of wolves and boars
- [ ] Its own drop list (ticket 61) and rank
- [ ] It stays solo-completable at every party size (spec)
- [ ] Tests or a playtest note cover the gate clearing at solo and full-party sizes

## Where to work

- Races on gates: `Simulation/Race.cs`, `Game/RaceAsset.cs`, `Game/GateDefinitionAsset.cs`, `Game/EncounterAsset.cs`
- Placing a gate: `Assets/Editor/Overworld/ContinentLayout.cs`
- Beast types: `SimulationWorld.Skirmishers.cs` (wolf), the boar's brute behaviour in `SimulationWorld.Enemies.cs`
- Tests: `RaceTest`, `GatePlaythroughTest`, `WolfTest`, `BoarTest`

## Comments

**2026-11-17 (developer, recorded by agent):** From ticket 81's triage: hunters are now Australian animal-folk, so gate creatures should read clearly as monsters (for example dire, corrupted or crystal-grown), not ordinary animals.

**2026-11-18 (developer, recorded by agent):** Thornwood hollow is **rank E**, and Herd grounds (ticket 105) **rank B**.

**2026-11-18 (developer, recorded by agent):** Thornwood hollow carries the **E to D rank-up quest** (ticket 109): cleared through that quest, it promotes the host's world to D straight away; cleared too early, it gives only the items.
