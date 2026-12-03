# 155: Hunters are human

**What to build:** Every hunter is a human again. The species from ticket 81 (ADR 0024) goes from the hunter: no species picker, no species stat bonus, no species perk on the hunter, no species look. The eight Australian animals live on as pets (ticket 157), which carry the perks; the stat bonus is dropped for good. Travel by species (ticket 90) is replaced by horses (ticket 156). From the developer, 2026-12-04: "we are going to make all the characters human but we will have pets that the players can get".

**Read first:** `docs/agents/working-a-ticket.md`, ADR 0024, ticket 81.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] The hunter has no species: `CharacterRecord`, `PlayerState`, snapshots and the simulation stop carrying one, and `SpeciesStatBonus` goes from `EffectiveStat` and `TotalStat`
- [ ] The species perks (`SpeciesPerk` and their simulation code) are kept, not deleted, so ticket 157 can hang them on pets; until then nothing grants them
- [ ] The character creator goes name and looks, then class: `SpeciesPicker` goes. Body colour is a clothing colour again; build (slim, average, broad) stays
- [ ] One human body: the greybox ears, snouts, beaks and tails (`SpeciesLooks`) go; nameplates and the stat screen stop showing a species
- [ ] One eye height for every hunter in first person (ticket 138 used `SpeciesDefinition.EyeHeight`), set in the simulation config
- [ ] Saves move up a format version. An older hunter loses its species silently: nothing to ask, and class, stats and progress are kept (their saved stats never held the species bonus, ADR 0024)
- [ ] Bot teammates and automated runs drop their species; `-species` is ignored with a warning, so old launch scripts still run
- [ ] The guild town's and settlements' people are human (ticket 81's follow-up said animal-folk; that is reversed)
- [ ] A new ADR supersedes ADR 0024 for hunters (ADR 0024's status says so); `CONTEXT.md` loses **Species** and the _Avoid_ note on **Race**, and **Hunter** reads "a player's human character"
- [ ] Tests: an old save with a species loads with no species and the same stats; a snapshot has no species; `SpeciesTest` is cut down to the perk code ticket 157 keeps

## Notes

- Enemies are unaffected: gate creatures stay monstrous and goblins stay (ticket 81's triage).
- Any art labelled "AI" for species heads and tails can be deleted with them.

## Comments

**2026-12-04 (developer, recorded by agent):** Decided:
- **Hunters:** all human.
- **Species bonus and perk:** the stat bonus is dropped; the perk moves to pets.
- **Travel:** horses for everyone (ticket 156).
- **Pets:** follow and help a bit; got by taming on the overworld and as gate and quest rewards (ticket 157).
