# 0033: Hunters are human; the animals are pets

**Status:** Accepted (2026-12-04). Supersedes ADR 0024 for hunters.

## Context

ADR 0024 made every hunter an Australian animal-folk with a species (ticket 81). The developer reversed it on
2026-12-04: "we are going to make all the characters human but we will have pets that the players can get"
(ticket 155). Travel by species (ticket 90) becomes horses for everyone (ticket 156); the animals become pets
(ticket 157).

## Decision

- **A hunter is a human with a class and a level, and no species.** `CharacterRecord`, `PlayerState` and snapshots
  carry none. The character creator is name and looks, then class. Body colour is a clothing colour; build stays.
- **The stat bonus is dropped for good.** `SpeciesStatBonus` is gone from the stat rules. Saved stats never held it
  (ADR 0024), so an older hunter keeps the same stats.
- **The perks stay in the simulation** (`SpeciesPerk` and `SimulationWorld.Species.cs`) for pets to carry. Nothing
  grants them yet; `SimulationWorld.SetPerkSpecies` is the one way in, and pets will use it. A perk is not saved
  and not in snapshots until pets define how it travels.
- **Saves move to character format 19.** An older save's species is read and dropped without asking.
- **One eye height for every hunter**, `SimulationConfig.HunterEyeHeight`.
- Enemies are unaffected: gate creatures stay monstrous, and goblins stay goblins.

## Consequences

- `-species` on the launcher is ignored with a warning, so old launch scripts still run.
- Bot teammates (ADR 0014) are human too; the friends (ticket 52) are human characters.
- The mount style code (fly, run, bicycle) is still in the simulation until horses replace it (ticket 156); with no
  species, every hunter runs.
