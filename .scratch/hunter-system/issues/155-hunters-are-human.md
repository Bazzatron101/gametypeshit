# 155: Hunters are human

**What to build:** Every hunter is a human again. The species from ticket 81 (ADR 0024) goes from the hunter: no species picker, no species stat bonus, no species perk on the hunter, no species look. The eight Australian animals live on as pets (ticket 157), which carry the perks; the stat bonus is dropped for good. Travel by species (ticket 90) is replaced by horses (ticket 156). From the developer, 2026-12-04: "we are going to make all the characters human but we will have pets that the players can get".

**Read first:** `docs/agents/working-a-ticket.md`, ADR 0024, ticket 81.

**Blocked by:** none

**Status:** ready-for-human (make a new hunter: the creator should go name and looks, then class, with no species; check the stat screen, nameplates and the first-person eye height)

- [x] The hunter has no species: `CharacterRecord`, `PlayerState`, snapshots and the simulation stop carrying one, and `SpeciesStatBonus` goes from `EffectiveStat` and `TotalStat`
- [x] The species perks (`SpeciesPerk` and their simulation code) are kept, not deleted, so ticket 157 can hang them on pets; until then nothing grants them
- [x] The character creator goes name and looks, then class: `SpeciesPicker` goes. Body colour is a clothing colour again; build (slim, average, broad) stays
- [x] One human body: the greybox ears, snouts, beaks and tails (`SpeciesLooks`) go; nameplates and the stat screen stop showing a species
- [x] One eye height for every hunter in first person (ticket 138 used `SpeciesDefinition.EyeHeight`), set in the simulation config
- [x] Saves move up a format version. An older hunter loses its species silently: nothing to ask, and class, stats and progress are kept (their saved stats never held the species bonus, ADR 0024)
- [x] Bot teammates and automated runs drop their species; `-species` is ignored with a warning, so old launch scripts still run
- [x] The guild town's and settlements' people are human (ticket 81's follow-up said animal-folk; that is reversed)
- [x] A new ADR supersedes ADR 0024 for hunters (ADR 0024's status says so); `CONTEXT.md` loses **Species** and the _Avoid_ note on **Race**, and **Hunter** reads "a player's human character"
- [x] Tests: an old save with a species loads with no species and the same stats; a snapshot has no species; `SpeciesTest` is cut down to the perk code ticket 157 keeps

## Notes

- Enemies are unaffected: gate creatures stay monstrous and goblins stay (ticket 81's triage).
- Any art labelled "AI" for species heads and tails can be deleted with them.

## Comments

**2026-12-04 (developer, recorded by agent):** Decided:
- **Hunters:** all human.
- **Species bonus and perk:** the stat bonus is dropped; the perk moves to pets.
- **Travel:** horses for everyone (ticket 156).
- **Pets:** follow and help a bit; got by taming on the overworld and as gate and quest rewards (ticket 157).

**2026-12-04 (agent):** Built. ADR 0033 supersedes ADR 0024 for hunters; `CONTEXT.md` has no **Species** and **Hunter** is "a player's human character".

- Simulation: `CharacterRecord.SpeciesId`, `PlayerState.Species`/`SpeciesStats`, the snapshot field and `SpeciesStatBonus` are gone. Character format 19 reads an older save's species and drops it; stats and progress are untouched. `SimulationConfig.HunterEyeHeight` (1.6 m) is every hunter's eye height; the species' `EyeHeight` and stat-bonus fields are gone from `SpeciesDefinition` and the content asset.
- Kept for pets (ticket 157): `SpeciesPerk` and `SimulationWorld.Species.cs`. The one way in is `SimulationWorld.SetPerkSpecies(id, species)`; nothing in the game calls it yet. It is not saved and not in snapshots, but survives a snapshot restore on the machine that set it.
- Game: `SpeciesPicker`, `SpeciesLooks` (ears, snouts, tails, proportions), the stat screen's species row, the nameplate species and the launcher's species step are gone. `-species` logs a warning and carries on. Bots have no species.
- Tests: `SpeciesTest` is cut to the perk code plus "a hunter has no stat bonus", "an old save loads with no species and the same stats", "snapshots carry none". `TravelTest` gives its flyer and bicycle hunters their style through `SetPerkSpecies`. The two overworld scene tests now expect a hunter on a mount to run with no bicycle drawn. Both suites pass (EditMode 1331, PlayMode 59).

Decided without asking: the mount styles (fly, run, bicycle) stay in the simulation until horses replace them (ticket 156), so with no species every hunter rides at a run. The gate-clearing "town people are human" box needed no change (the town folk were never drawn as animals). The AI-labelled species art: none existed (the looks were made in code).
Not checked by hand: the creator and stat screen in a real run.
