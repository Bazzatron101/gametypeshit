# 171: A living overworld: townsfolk, more monsters and wild animals

**What to build:** The overworld feels empty. Fill it with life in three parts: **townsfolk** going about the settlements, **more enemies** out in the land, and **non-hostile animals** in the fields, woods and hills. From the developer, 2026-12-06: "we need to add npcs to the towns and add more enemies and non hostile animals into the overworld to make it feel more alive".

**Read first:** `docs/agents/working-a-ticket.md`; ADR 0004 (host-run simulation, guests predict), ADR 0015 (monsters leak from gates); ticket 43 (leaks, `GroundPath` steering), ticket 81 (the guild town's people become animal-folk), ticket 85 (trades), ticket 87 (town props), ticket 141 (day clock), ticket 157 (wild pets), ticket 161 (quest-giver people).

**Blocked by:** none

**Status:** ready-for-agent

## What exists today

- **Monsters:** only gate leaks (`SimulationWorld.Leaks.cs`): `OverworldDefinition.LeakCount` (3) of a gate's own kinds within `LeakRadius` (10 m) of its entrance, leashed at `LeakLeash` (30 m), gone once the gate is cleared. Away from gates the land has no enemies at all.
- **Animals:** only the seven wild pets (`WildPetPlanner`, ticket 157), one standing still beside a gate site per pet.
- **People:** only side-quest givers (`SideQuestView`, ticket 161), standing still. Towns have buildings and props (tickets 83 to 89) but nobody in them.

## To build

Decided 2026-12-06 (see Comments). Townsfolk and animals are **simulation entities**, run by the host, carried in snapshots and predicted by guests like enemies (ADR 0004).

### Townsfolk
- [ ] Townsfolk are simulation entities with positions and a simple routine in `Assets/Scripts/Simulation` (a `SimulationWorld.Townsfolk.cs`), placed from the settlement plan by a hash of known values, never `System.Random`
- [ ] Press E beside one: most say a short flavour line from a per-trade list (data, not code); some offer side quests (ticket 161), replacing or joining today's standing quest givers
- [ ] Animal-folk townspeople (ticket 81's species, plus maybe non-hunter Australian natives) in every settlement, more in bigger places: guild town most, then castle towns, then villages
- [ ] They walk the streets between doors, stalls, benches and the square (from `TownPlanner` and `TownProps`), stand at stalls, sit on benches, and go indoors at night (ticket 141)
- [ ] Their work fits the town's trade (ticket 85): farmers in the fields, fishers on the docks, woodcutters, miners
- [ ] Town development (ticket 91) changes the crowd: a war-damaged or small town has fewer people, a grown one more
- [ ] They step aside for hunters and do not block streets or doors
- [ ] Placeholder looks from simple shapes, labelled AI

### More enemies (both bigger leaks and roaming packs)
- [ ] **Bigger leaks:** raise `LeakCount`, widen `LeakRadius` and the leash, and add more hidden gates in empty stretches of the map (`ContinentLayout.cs` / `SicilySites.json`)
- [ ] **Roaming packs:** small groups of the region's monsters, matched to its rank (ticket 36, ticket 109), wander anywhere outside settlements, not tied to a gate; killed packs come back after a wait somewhere else in the region
- [ ] **A new ADR** records that the overworld's danger is no longer only gate leaks, and supersedes that part of ADR 0015
- [ ] Never inside a settlement's reach; a town is safe
- [ ] Counts, radii, respawn and leash are configuration values, not constants

### Wild animals (Sicilian)
- [ ] Sicily's animals, fitting the land: sheep and goats on pastures (ticket 86) and hillsides, boar and deer in woods, hares in fields, gulls on the coast, hawks over the hills. Species are data (a definition class, a `...DefinitionAsset`, a list on `GameContentAsset`), so adding one needs no code
- [ ] They wander and graze, and flee from a hunter who comes close; they never attack
- [ ] They can be hunted: hit and killed like an enemy, and some drop cooking ingredients (meat, and others if fitting) from their own small drop list. New ingredients get item icons (`ItemIcons`, `ItemIconSetup`)
- [ ] Killed animals come back after a wait, as leaks do
- [ ] Separate from wild pets (ticket 157): those stay as they are
- [ ] Placeholder looks from simple shapes, labelled AI

### Everywhere
- [ ] Only near players (inside loaded tiles, ticket 40), and drawn cheaply (instancing where possible, ticket 170) so a full town keeps its frame time
- [ ] Townsfolk, animals and packs are in snapshots; a guest's world never makes or removes them itself (like leaks, `RunsLeaks`)
- [ ] Measure the network and CPU cost in a full town with a full party, and keep counts within it
- [ ] Tests: counts per settlement and region, nobody in a doorway or off walkable ground, the same layout every time, monsters and packs never in a town, animals flee and never attack, a killed animal drops from its list and comes back, a townsperson's E gives a line or a quest, guests see snapshot entities only, nothing outside loaded tiles; `ContentValidationTest` checks every animal and new ingredient

## Comments

**2026-12-06 (developer, recorded by agent):** Asked for; written as a ticket first.

**2026-12-06 (developer, recorded by agent):** Decided in triage:
- **Townsfolk and animals:** simulation entities, the same for every player, not looks only.
- **Enemies:** both bigger gate leaks and roaming packs not tied to gates (needs a new ADR beside ADR 0015).
- **Talking:** some townsfolk give side quests; the rest say a flavour line.
- **Animals:** Sicily's own (sheep, goats, boar, deer, hares, gulls, hawks).
- **Hunting:** yes; some animals drop cooking ingredients when killed. They still flee and never fight back.
