# 96: Zombies race

**What to build:** The Zombies as an enemy race, for the starting gates that spawn them: Old well, Great quarry and South gate (with skeletons). Split from ticket 94.

**Read first:** tickets 63–67 (races and enemy behaviours), ADR 0002. `docs/agents/working-a-ticket.md`.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** ready-for-agent

- [ ] The race is data (a race asset, ticket 63), with its weakness by tag
- [ ] Its own signature types, built on the existing behaviours (archer, skirmisher, brute, healer/buffer) or new ones
- [ ] Every attack is telegraphed and dodgeable (ticket 04)
- [ ] Placeholder looks labelled "AI" (memory rule), reading as monsters, not ordinary creatures (ticket 69)
- [ ] Party scaling, snapshots, co-op and bot teammates work with its types
- [ ] Tests cover each new behaviour, its telegraph and dodge, and snapshots mid-attack

## Where to work

- Race data: `Simulation/Race.cs`, `Game/RaceAsset.cs`, `Assets/Data/Races`; enemies in `Game/EnemyDefinitionAsset.cs`, `Assets/Data/Enemies`, builder enemy data
- Behaviours to reuse: archer `SimulationWorld.Archers.cs`, skirmisher `SimulationWorld.Skirmishers.cs`, support/shaman `SimulationWorld.Support.cs`, brute in `SimulationWorld.Enemies.cs`
- Tags: `Simulation/Modifiers.cs` (`SkillTags.Standard`)
- Looks: `Game/EnemyView.cs`, `Game/GreyboxVisuals.cs` (placeholders labelled "AI")
- Tests: `RaceTest`, `ArcherTest`, `WolfTest`, `ShamanTest`, `BoarTest`, `SimulationSnapshotTest`

## Notes

**Settled:** the developer's triage comment below (2026-11-18) gives the types, weakness and look. It is final.

## Comments

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **Types:** three.
  - A slow shambler that comes in big numbers: cheap, weak, many. Encounters spawn it in crowds.
  - A bloater: a slow brute that bursts on death in a telegraphed sickness cloud (damage over time while standing in it). This is a new behaviour.
  - A spitter: a ranged type that lobs sickness (the archer behaviour with an arcing shot that leaves a short-lived puddle). The puddle is new.
- **Weakness:** fire 150%.
- **Look:** rotting, slow, many; sickly green-grey. Placeholder, labelled AI.
