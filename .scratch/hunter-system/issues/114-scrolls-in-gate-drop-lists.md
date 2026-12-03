# 114: Scrolls in gates' drop lists

**What to build:** Scrolls drop from gates and their bosses, from each gate's fixed drop list. From the developer, 2026-11-19: scrolls are "in the loot pool for the dungeons".

**Read first:** ADR 0026, ADR 0007 (clear reward), ticket 61 (drop lists and rarity). `docs/agents/working-a-ticket.md`.

**Blocked by:** 113: Skills come from scrolls

**Status:** done (play-test moved to ticket 166)

## Decided

- Each gate's drop list is **fixed**: drops don't lean toward the classes in the party (developer, 2026-11-22).
- About **one scroll per player every three clears** on average (developer, 2026-11-22): a configuration value, a percentage chance per player per clear (start at 33%). Bosses' clear rewards that are skills become scrolls.
- A gate's scrolls are for skills of its rank: the builder assigns each skill a rank from its old unlock level (old band E 1–15 → E, D 16–35 → D, and so on) and puts it in that rank's gates' lists.
- Most scrolls in a list are class- or specialty-locked; unlocked ones (any class) are given the Rare tier so they come up less.
- Luck and gate rank tip scroll rarity like gear's.
- A scroll for a class nobody in the party plays can drop; it sells or can be handed on.

## To build

- [x] Drop lists (`GateDefinition.RewardPool`) can hold scrolls; scrolls have a rarity
- [x] A per-player scroll chance on each clear (configuration, 33%), drawn from the gate's scrolls with the existing weighted, deterministic draw
- [x] Builder: each skill's rank from its old unlock level; each gate's list gets its rank's scrolls; boss skill rewards become scrolls
- [x] Content check: every gate's list has at least one scroll; every non-weapon skill's scroll is in at least one list or quest reward
- [x] Tests: drops come only from the gate's list; the chance is close to 33% over many seeded clears; the draw is the same on host and replay

## Where to work

- Draws: `Simulation/SimulationWorld.Gate.cs` (`GrantDraw`, `WeightedPick`, `Mix`), `Simulation/Rarity.cs`
- Gate data: `Simulation/Gate.cs`, `Game/GateDefinitionAsset.cs`, builder gate data
- Tests: `LootTest`, `RarityTest`, `ContentValidationTest`

## Out of scope

- The guild showing a gate's full reward list after five clears (ticket 143).

## Comments

**2026-11-24 (agent):** Built. `ScrollDefinition.Rarity`; `SimulationConfig.ScrollChancePercent` (33, set on the content asset); a gate asset has a `scrollPool`. On a clear, each player present still gets the usual draw from the non-scroll part of the list, then a separate seeded roll (a hash of tick, player, attempt) at the chance for one scroll from the gate's scrolls, weighted by rarity, rank and Luck like gear. The list is fixed: a scroll the hunter cannot read, holds or knows is a duplicate (sells or can be handed on), as for a class nobody plays.
- Decided: the builder reads each skill's old unlock level from the skill asset's saved `unlockLevel` (the field is gone from code but still in the YAML) and sets a gate's scrolls once, only if it has none. Class skills: up to 15 is E, above is D. Specialty skills: 13 and up is B, 5 and up is D. No skill sits at C, A or S, so a gate there gets the scrolls of the nearest lower rank that has some, and a gate with no rank counts as E. Scrolls any class can read are Rare.
- Not done: "boss clear rewards that are skills become scrolls": no boss reward is a skill today, so there was nothing to convert.
- Tests: `ScrollDropTest` (about 33% over 600 clears, only the gate's list, replay is identical, unreadable and readable scrolls); content check that every gate has a scroll and every scroll drops somewhere. `GatePlaythroughTest` now counts the clear's usual reward apart from a scroll. A decoder bug (reading the scroll id once per scroll) was caught by `RaidBotTest`.
- Both suites pass (EditMode 1127, PlayMode 52).

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166.
