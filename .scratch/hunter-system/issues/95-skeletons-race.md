# 95: Skeletons race

**What to build:** The Skeletons as an enemy race, for the starting gates that spawn them: Old well, Great quarry and South gate (with zombies), and the Battlefield raid (with goblins). Split from ticket 94.

**Read first:** tickets 63â€“67 (races and enemy behaviours), ADR 0002. `docs/agents/working-a-ticket.md`.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** done (play-test moved to ticket 165)

- [x] The race is data (a race asset, ticket 63), with its weakness by tag
- [x] Its own signature types, built on the existing behaviours (archer, skirmisher, brute, healer/buffer) or new ones
- [x] Every attack is telegraphed and dodgeable (ticket 04)
- [x] Placeholder looks labelled "AI" (memory rule), reading as monsters, not ordinary creatures (ticket 69)
- [x] Party scaling, snapshots, co-op and bot teammates work with its types
- [x] Tests cover each new behaviour, its telegraph and dodge, and snapshots mid-attack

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
- **Types:** a skeleton archer (the archer behaviour, ticket 64) and a quick sword skirmisher (the skirmisher behaviour, ticket 65).
- **Weakness:** holy 150%. Arrows pass through bones: projectile 75%.
- **Look:** bones and old armour, pale grey. Placeholder, labelled AI.

## Comments

**2026-11-22 (agent):** Built from the settled triage. Race `skeletons` (pale grey placeholder, taller than goblins): holy 150 %, projectile 75 %; special material bone dust (ticket 129). Two enemies on existing behaviours, so no new simulation code: **Skeleton Archer** (the archer behaviour: 32 health, 14 damage, keeps 8 m, shoots up to 15 m) and **Skeleton Swordsman** (the skirmisher behaviour: 44 health, 13 damage, circles at 4.5 m and lunges 6 m). Their telegraph, dodge, party scaling, snapshot and bot handling are those behaviours' own, covered by their tests (`ArcherTest`, `WolfTest`); the new test checks the race, its weaknesses and that each enemy carries its behaviour.
- Numbers are first guesses to tune. Neither enemy is in a gate yet (Old well, Great quarry, South gate and the Battlefield come with their tickets). Not seen in play.


**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 165.
