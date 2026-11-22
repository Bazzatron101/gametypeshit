# 114: Scrolls in gates' drop lists

**What to build:** Scrolls drop from gates and their bosses, from each gate's fixed drop list. From the developer, 2026-11-19: scrolls are "in the loot pool for the dungeons".

**Read first:** ADR 0026, ADR 0007 (clear reward), ticket 61 (drop lists and rarity). `docs/agents/working-a-ticket.md`.

**Blocked by:** 113: Skills come from scrolls

**Status:** ready-for-agent

## Decided

- Each gate's drop list is **fixed**: drops don't lean toward the classes in the party (developer, 2026-11-22).
- About **one scroll per player every three clears** on average (developer, 2026-11-22): a configuration value, a percentage chance per player per clear (start at 33%). Bosses' clear rewards that are skills become scrolls.
- A gate's scrolls are for skills of its rank: the builder assigns each skill a rank from its old unlock level (old band E 1–15 → E, D 16–35 → D, and so on) and puts it in that rank's gates' lists.
- Most scrolls in a list are class- or specialty-locked; unlocked ones (any class) are given the Rare tier so they come up less.
- Luck and gate rank tip scroll rarity like gear's.
- A scroll for a class nobody in the party plays can drop; it sells or can be handed on.

## To build

- [ ] Drop lists (`GateDefinition.RewardPool`) can hold scrolls; scrolls have a rarity
- [ ] A per-player scroll chance on each clear (configuration, 33%), drawn from the gate's scrolls with the existing weighted, deterministic draw
- [ ] Builder: each skill's rank from its old unlock level; each gate's list gets its rank's scrolls; boss skill rewards become scrolls
- [ ] Content check: every gate's list has at least one scroll; every non-weapon skill's scroll is in at least one list or quest reward
- [ ] Tests: drops come only from the gate's list; the chance is close to 33% over many seeded clears; the draw is the same on host and replay

## Where to work

- Draws: `Simulation/SimulationWorld.Gate.cs` (`GrantDraw`, `WeightedPick`, `Mix`), `Simulation/Rarity.cs`
- Gate data: `Simulation/Gate.cs`, `Game/GateDefinitionAsset.cs`, builder gate data
- Tests: `LootTest`, `RarityTest`, `ContentValidationTest`

## Out of scope

- The guild showing a gate's full reward list after five clears (ticket 143).
