# 97: Fish creatures race

**What to build:** The Fish creatures as an enemy race, for the starting gates that spawn them: Peat camp, and the Lighthouse (with mermaids). Split from ticket 94.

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
- **Types:** a lunging skirmisher (the skirmisher behaviour, ticket 65) and a ranged spitter (the archer behaviour, ticket 64).
- **Weakness:** a new standard tag, **lightning**, at 150%. This ticket adds it to `SkillTags.Standard` and re-tags a couple of existing Wizard spells and a couple of Warlock skills as lightning (for example one single-target bolt and one area spell each), in the assets and the scene builder. The content test checks those skills carry it.
- **Look:** scaled, finned, from bog and sea. Placeholder, labelled AI.

## Comments

**2026-11-22 (agent):** Built from the settled triage. New standard tag **lightning** (`SkillTags.Lightning`, in `Standard`). Four skills carry it: Wizard's Arcane Orb (bolt) and Monarch's Decree (area), Warlock's Soul Siphon (bolt) and Void Rupture (area); the builder data has it and `RefreshContent` adds it to existing skill assets once. Race `fish-creatures` (teal placeholder, lightning 150 %, drops fish scales, ticket 129) with two enemies on existing behaviours: **Fish Lunger** (skirmisher, 38 health, 12 damage, 6.5 m lunge) and **Fish Spitter** (archer behaviour, 28 health, 11 damage, keeps 7 m). Telegraphs, scaling and snapshots are those behaviours' own. Content test checks the tag, the four skills, the weakness and the behaviours.
- The mermaids (98) can now use the tag. Numbers are first guesses; neither enemy is in a gate yet. Not seen in play.


**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 165.
