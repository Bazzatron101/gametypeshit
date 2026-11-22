# 99: Dragon kin race

**What to build:** The Dragon kin as an enemy race, for the starting gates that spawn them: Snow pass. Split from ticket 94.

**Read first:** tickets 63–67 (races and enemy behaviours), ADR 0002. `docs/agents/working-a-ticket.md`.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** ready-for-human (test arena: spawn a Dragon Warden and stand 4 to 6 m in front of it: it rears, then a cone of fire; sidestep or dodge. Also the Wyvern and the Drake)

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
  - A shielded brute (the brute behaviour, ticket 66) with a telegraphed cone of fire breath. The cone is new.
  - A winged skirmisher that dives: the skirmisher behaviour, with a dive from above as its lunge.
  - A drake caster that strengthens the others (the shaman's strengthen, ticket 67; no heal).
- **Weakness:** fire 25% (they resist it). Arrows find gaps in the scales: projectile 150%.
- **Look:** scaled, horned, part dragon. Placeholder, labelled AI.

## Comments

**2026-11-22 (agent):** Built from the settled triage. Race `dragon-kin` (dark red placeholder, fire 25 %, projectile 150 %, drops dragon scales, ticket 129). **Dragon Warden**: the brute behaviour (140 degree guard, ticket 66) plus a new **fire breath** (`BreathDefinition`, `Breathing` on the enemy): when its target is past its bite but within 7 m it rears for 1.3 s (an `EnemyAttackStarted`, the telegraph), then everyone in the 60 degree cone takes 22; a dodge as it lands avoids it (and a perfect dodge counters), stepping out of the cone during the windup avoids it, and a 7 s cooldown follows. **Wyvern**: the skirmisher behaviour with a new `DiveHeight` (2.5 m): in the arena it hovers while it circles and drops low during its lunge; this is looks only (the simulation's lunge is the same ground lunge). **Drake**: the shaman's support behaviour with healing at 0, so it only strengthens (35 % damage, 20 % speed for 7 s).
- The dive as a view-only effect is my reading of "a dive from above as its lunge"; if you want it to change who the wyvern can be hit by or dodged by, that is a rule, not a look. Numbers are first guesses; no gate uses these enemies yet. Not seen in play. Tests: `BreathTest`, a content test.
