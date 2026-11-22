# 98: Mermaids race

**What to build:** The Mermaids as an enemy race, for the starting gates that spawn them: Drowned chapel, Riverbed gate, and the Lighthouse (with fish creatures). Split from ticket 94.

**Read first:** tickets 63–67 (races and enemy behaviours), ADR 0002. `docs/agents/working-a-ticket.md`.

**Blocked by:** 63: Enemy races as data, with weaknesses; 97: Fish creatures (adds the lightning tag)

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
  - A singer who heals and strengthens (the shaman behaviour, ticket 67).
  - A spear thrower (the archer behaviour, ticket 64).
  - A siren: a new behaviour. Her telegraphed song pulls a player toward her for a moment. A dodge or moving out of the cone breaks it.
- **Weakness:** lightning 150%. The tag comes from ticket 97, so this waits for it.
- **Look:** sea-folk, singers and spear carriers. Placeholder, labelled AI.
