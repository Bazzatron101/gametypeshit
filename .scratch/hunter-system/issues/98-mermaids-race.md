# 98: Mermaids race

**What to build:** The Mermaids as an enemy race, for the starting gates that spawn them: Drowned chapel, Riverbed gate, and the Lighthouse (with fish creatures). Split from ticket 94.

**Read first:** tickets 63–67 (races and enemy behaviours), ADR 0002. `docs/agents/working-a-ticket.md`.

**Blocked by:** 63: Enemy races as data, with weaknesses; 97: Fish creatures (adds the lightning tag)

**Status:** ready-for-human (test arena: spawn a Mermaid Siren and stand in front of her: after the telegraph her song drags you toward her; dodge to break it. Also the Singer and the Spear Thrower)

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
- **Types:** three.
  - A singer who heals and strengthens (the shaman behaviour, ticket 67).
  - A spear thrower (the archer behaviour, ticket 64).
  - A siren: a new behaviour. Her telegraphed song pulls a player toward her for a moment. A dodge or moving out of the cone breaks it.
- **Weakness:** lightning 150%. The tag comes from ticket 97, so this waits for it.
- **Look:** sea-folk, singers and spear carriers. Placeholder, labelled AI.

## Comments

**2026-11-22 (agent):** Built from the settled triage. Race `mermaids` (blue placeholder, lightning 150 %, drops mermaid pearls, ticket 129). **Mermaid Singer** (the shaman's support behaviour: heals 30 %, strengthens 25 % damage and 20 % speed), **Mermaid Spear Thrower** (the archer behaviour, a longer, faster throw than a goblin's) and **Mermaid Siren**, a new behaviour (`SirenDefinition`, `SimulationWorld.Sirens.cs`): she keeps 7 m from her target and, when ready, begins her song, a 1.1 s windup sent as an `EnemyAttackStarted` (the same telegraph every enemy has). When it lands, each hunter inside her 70 degree cone and 9 m reach is pulled toward her for 1.2 s at 4 m/s; a hunter dodging as it lands is untouched (`AttackDodged`, a perfect dodge counters), a dodge during the pull breaks it, and anyone out of the cone when it lands is left alone (so stepping aside during the windup avoids it). The pull stops 1.2 m from her. Definitions and each hunter's pull ride snapshots. Tests: `SirenTest` (telegraph, pull, out of cone, dodge, snapshot, validation) and a content test.
- Numbers are first guesses; none of the three is in a gate yet. EnemyView has no special look for the song beyond the usual windup glow. Bots fight her as any enemy. Not seen in play.
