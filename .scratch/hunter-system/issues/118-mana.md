# 118: Mana

**What to build:** Every hunter has a mana pool, and skills cost mana as well as having a cooldown. From the developer, 2026-11-19: camping is how players "replenish their mana", so they "learn to either clear the earlier floors without spending much mana or they will bring in more food".

**Read first:** ADR 0027 (reverses the spec's "cooldowns only"), ADR 0006 (revives), ADR 0018 (weapon attacks). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

## Decided

- Each hunter has mana and a maximum; Intelligence raises the maximum (configuration, like health per Vitality).
- Each skill has a mana cost on top of its cooldown. Without the mana, the skill can't be used.
- Weapon attacks cost nothing.
- Inside a gate, health and mana don't come back on their own. Out of a gate (town, overworld) both refill fully over a few seconds.
- **A revive brings a hunter back at half health and no mana** (developer, 2026-11-22), replacing ADR 0006's full health. Applies to solo revives and co-op returns.
- Mana potions are a separate ticket (142).

## To build

- [ ] `Mana`, `MaxMana` on the player; max from Intelligence (configuration on the progression asset)
- [ ] `SkillDefinition.ManaCost`; using a skill spends it; refused without it
- [ ] Out-of-gate refill; no refill in gates
- [ ] Revives at half health, zero mana
- [ ] HUD: a mana bar under health for the player and party; skills without enough mana shown greyed
- [ ] Modifiers can change mana cost by tag (like cooldown modifiers)
- [ ] Builder: every non-weapon skill gets a cost from its cooldown and damage (start at cooldown seconds × 5, rounded); content check that every non-weapon skill's cost is above zero
- [ ] Snapshots and events carry mana
- [ ] Tests: spending; refusal; weapon attacks free; no refill in a gate; refill out of one; revive at half health and no mana

## Where to work

- Players: `Simulation/SimulationWorld.Players.cs`, `Simulation/PlayerState.cs`, `SimulationWorld.Skills.cs`
- Revives: `Simulation/SimulationWorld.Gate.cs` (solo revive and co-op return)
- Stats: `Simulation/Progression.cs`, `Game/ProgressionAsset.cs`
- Modifiers: `Simulation/Modifiers.cs`, `SimulationWorld.Modifiers.cs`
- HUD: `Game/SystemHud.cs`
- Tests: `SimulationSkillsTest`, `GateRulesTest`, `SimulationSnapshotTest`
