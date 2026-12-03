# 118: Mana

**What to build:** Every hunter has a mana pool, and skills cost mana as well as having a cooldown. From the developer, 2026-11-19: camping is how players "replenish their mana", so they "learn to either clear the earlier floors without spending much mana or they will bring in more food".

**Read first:** ADR 0027 (reverses the spec's "cooldowns only"), ADR 0006 (revives), ADR 0018 (weapon attacks). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 164)

## Decided

- Each hunter has mana and a maximum; Intelligence raises the maximum (configuration, like health per Vitality).
- Each skill has a mana cost on top of its cooldown. Without the mana, the skill can't be used.
- Weapon attacks cost nothing.
- Inside a gate, health and mana don't come back on their own. Out of a gate (town, overworld) both refill fully over a few seconds.
- **A revive brings a hunter back at half health and no mana** (developer, 2026-11-22), replacing ADR 0006's full health. Applies to solo revives and co-op returns.
- Mana potions are a separate ticket (142).

## To build

- [x] `Mana`, `MaxMana` on the player; max from Intelligence (configuration on the progression asset)
- [x] `SkillDefinition.ManaCost`; using a skill spends it; refused without it
- [x] Out-of-gate refill; no refill in gates
- [x] Revives at half health, zero mana
- [x] HUD: a mana bar under health for the player and party; skills without enough mana shown greyed
- [x] Modifiers can change mana cost by tag (like cooldown modifiers)
- [x] Builder: every non-weapon skill gets a cost from its cooldown and damage (start at cooldown seconds × 5, rounded); content check that every non-weapon skill's cost is above zero
- [x] Snapshots and events carry mana
- [x] Tests: spending; refusal; weapon attacks free; no refill in a gate; refill out of one; revive at half health and no mana

## Where to work

- Players: `Simulation/SimulationWorld.Players.cs`, `Simulation/PlayerState.cs`, `SimulationWorld.Skills.cs`
- Revives: `Simulation/SimulationWorld.Gate.cs` (solo revive and co-op return)
- Stats: `Simulation/Progression.cs`, `Game/ProgressionAsset.cs`
- Modifiers: `Simulation/Modifiers.cs`, `SimulationWorld.Modifiers.cs`
- HUD: `Game/SystemHud.cs`
- Tests: `SimulationSkillsTest`, `GateRulesTest`, `SimulationSnapshotTest`

## Comments

**2026-11-22 (agent):** Built. Mana is stored as one number and clamped to a maximum derived from Intelligence (`PlayerMaxMana` on the tuning asset, 100; `ManaPerIntelligence` on the progression asset, 5). Skills pay `ManaCost` (x `ManaCostPercent` from modifiers) when pressed, charges included. `OutOfGateRefillSeconds` (5) refills health and mana outside gates; `ReviveHealthPercent` (50) with zero mana applies to solo revives, co-op returns and wipes (the standing-up after a clear and a solo restart are still full). `RefreshContent` gave every skill asset a cost of cooldown x 5; a content test requires a cost above zero. Mana is in snapshots (no events carry it; the stat is read from state).
- Not done: the HUD shows the player's mana bar and greys skills they cannot pay for, but there are no mana bars for teammates yet. Not seen in play.
- **Heads-up:** with 100 mana and no refill in gates, a hunter can cast only a handful of skills per gate until camping (120) and potions (142) exist. Bot playthrough and companion tests use a huge mana pool (`PlayerMaxMana = 100000`) to stay as winnable as before.
- `SimulationWorld.OutOfGateRefill` also now heals health outside gates (the ticket said both refill).

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 164.
