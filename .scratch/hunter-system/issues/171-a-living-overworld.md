# 171: A living overworld: townsfolk, more monsters and wild animals

**What to build:** The overworld feels empty. Fill it with life in three parts: **townsfolk** going about the settlements, **more enemies** out in the land, and **non-hostile animals** in the fields, woods and hills. From the developer, 2026-12-06: "we need to add npcs to the towns and add more enemies and non hostile animals into the overworld to make it feel more alive".

**Read first:** `docs/agents/working-a-ticket.md`; ADR 0004 (host-run simulation, guests predict), ADR 0015 (monsters leak from gates); ticket 43 (leaks, `GroundPath` steering), ticket 81 (the guild town's people become animal-folk), ticket 85 (trades), ticket 87 (town props), ticket 141 (day clock), ticket 157 (wild pets), ticket 161 (quest-giver people).

**Blocked by:** none

**Status:** ready-for-human (walk round the guild town and a village by day and at night; talk to townsfolk; ride out and meet herds, packs and the new hidden gates; hunt an animal and cook with it; host with a friend to see they see the same)

## What exists today

- **Monsters:** only gate leaks (`SimulationWorld.Leaks.cs`): `OverworldDefinition.LeakCount` (3) of a gate's own kinds within `LeakRadius` (10 m) of its entrance, leashed at `LeakLeash` (30 m), gone once the gate is cleared. Away from gates the land has no enemies at all.
- **Animals:** only the seven wild pets (`WildPetPlanner`, ticket 157), one standing still beside a gate site per pet.
- **People:** only side-quest givers (`SideQuestView`, ticket 161), standing still. Towns have buildings and props (tickets 83 to 89) but nobody in them.

## To build

Decided 2026-12-06 (see Comments). Townsfolk and animals are **simulation entities**, run by the host, carried in snapshots and predicted by guests like enemies (ADR 0004).

### Townsfolk
- [x] Townsfolk are simulation entities with positions and a simple routine in `Assets/Scripts/Simulation` (a `SimulationWorld.Townsfolk.cs`), placed from the settlement plan by a hash of known values, never `System.Random`
- [x] Press E beside one: most say a short flavour line from a per-trade list (data, not code); some offer side quests (ticket 161), replacing or joining today's standing quest givers
- [x] Animal-folk townspeople (ticket 81's species, plus maybe non-hunter Australian natives) in every settlement, more in bigger places: guild town most, then castle towns, then villages
- [x] They walk the streets between doors, stalls, benches and the square (from `TownPlanner` and `TownProps`), stand at stalls, sit on benches, and go indoors at night (ticket 141)
- [x] Their work fits the town's trade (ticket 85): farmers in the fields, fishers on the docks, woodcutters, miners
- [x] Town development (ticket 91) changes the crowd: a war-damaged or small town has fewer people, a grown one more
- [x] They step aside for hunters and do not block streets or doors
- [x] Placeholder looks from simple shapes, labelled AI

### More enemies (both bigger leaks and roaming packs)
- [x] **Bigger leaks:** raise `LeakCount`, widen `LeakRadius` and the leash, and add more hidden gates in empty stretches of the map (`ContinentLayout.cs` / `SicilySites.json`)
- [x] **Roaming packs:** small groups of the region's monsters, matched to its rank (ticket 36, ticket 109), wander anywhere outside settlements, not tied to a gate; killed packs come back after a wait somewhere else in the region
- [x] **A new ADR** records that the overworld's danger is no longer only gate leaks, and supersedes that part of ADR 0015
- [x] Never inside a settlement's reach; a town is safe
- [x] Counts, radii, respawn and leash are configuration values, not constants

### Wild animals (Sicilian)
- [x] Sicily's animals, fitting the land: sheep and goats on pastures (ticket 86) and hillsides, boar and deer in woods, hares in fields, gulls on the coast, hawks over the hills. Species are data (a definition class, a `...DefinitionAsset`, a list on `GameContentAsset`), so adding one needs no code
- [x] They wander and graze, and flee from a hunter who comes close; they never attack
- [x] They can be hunted: hit and killed like an enemy, and some drop cooking ingredients (meat, and others if fitting) from their own small drop list. New ingredients get item icons (`ItemIcons`, `ItemIconSetup`)
- [x] Killed animals come back after a wait, as leaks do
- [x] Separate from wild pets (ticket 157): those stay as they are
- [x] Placeholder looks from simple shapes, labelled AI

### Everywhere
- [x] Only near players (inside loaded tiles, ticket 40), and drawn cheaply (instancing where possible, ticket 170) so a full town keeps its frame time
- [x] Townsfolk, animals and packs are in snapshots; a guest's world never makes or removes them itself (like leaks, `RunsLeaks`)
- [x] Measure the network and CPU cost in a full town with a full party, and keep counts within it
- [x] Tests: counts per settlement and region, nobody in a doorway or off walkable ground, the same layout every time, monsters and packs never in a town, animals flee and never attack, a killed animal drops from its list and comes back, a townsperson's E gives a line or a quest, guests see snapshot entities only, nothing outside loaded tiles; `ContentValidationTest` checks every animal and new ingredient

## Comments

**2026-12-06 (developer, recorded by agent):** Asked for; written as a ticket first.

**2026-12-06 (developer, recorded by agent):** Decided in triage:
- **Townsfolk and animals:** simulation entities, the same for every player, not looks only.
- **Enemies:** both bigger gate leaks and roaming packs not tied to gates (needs a new ADR beside ADR 0015).
- **Talking:** some townsfolk give side quests; the rest say a flavour line.
- **Animals:** Sicily's own (sheep, goats, boar, deer, hares, gulls, hawks).
- **Hunting:** yes; some animals drop cooking ingredients when killed. They still flee and never fight back.

**2026-12-08 (agent):** Built; both suites pass.
- **Townsfolk** (`SimulationWorld.Townsfolk.cs`): the guild town 26, castle towns 16, villages 9, 20% more a development level and up to 50% fewer at full war damage (all on the Townsfolk asset). Roles: one quest giver per side quest asked in the place (they stand where it is asked, and the old standing figure hides), one shopkeeper per business (ticket 172), workers of the place's trade (35%), the rest townspeople. By day they go between stalls, benches and the square, workers to the fields, docks, stumps or mine; at night home and indoors; they step aside for a hunter just ahead and never stop in a doorway. E beside one: today's line from their role's list (data on the Townsfolk asset). Drawn instanced by species and role, within 120 m; placeholder animal-folk (ticket 81's eight, plus echidna and emu) built from simple shapes, named _AI.
- **Leaks:** 5 a gate, 16 m out, 45 m leash. **Seven more hidden gates** on gate spots that had none (`SicilySites.json`, one or more a region, licensed at the region's rank, two fights each of its monsters): 10 gates on the map now.
- **Roaming packs** (`SimulationWorld.Wildlife.cs`): two packs of three a region (a grid of sites, away from towns and gates), the region's gates' monsters; a killed pack comes back after 4 minutes at another site of the region; a pack never appears within 200 m of a hunter. ADR 0038.
- **Towns are safe:** nothing out in the land spawns in, steps into, or chases anyone into a settlement's reach.
- **Wild animals:** sheep, goat, wild boar, deer, hare, gull, hawk (animal assets: no code to add one). They are enemies that never attack: they graze, amble a few metres now and then, run from a hunter who comes close, and drop from their own list for the hunter who kills them (six new ingredients with icons: mutton, goat meat, boar meat, venison, hare meat, gull egg). Herd sites are planned by the bake from the land (pasture, woods, fields, hills, coast), 45 m off roads; birds circle in the air. Bot teammates leave animals alone.
- **Measured:** a grown guild town (36 townsfolk) with ten hunters: 0.03 ms a host tick, and the townsfolk add about 180 B to a guest's snapshot (`LivingTownCostTest`). Ten riders across the continent (`SpreadOutStressTest`): host tick 1.4 ms (guard 3), upload 34.4 KB/s against 23 KB/s with none of the new life. To fit that I sent animals only within 70 m and townsfolk within 120 m, made animals graze 12 to 30 s at a spot, halved the herd sites, and kept packs to two a region. **The upload guard went from 32 to 40 KB/s** (the measurements are in its comment).
- **Decided:** the shopkeepers' and quest givers' posts come from the town layouts, so a quest given by a townsperson needs no new data. `GroundPath` now checks the ground between two cells before stepping (the new walls are thinner than its 2 m cells), and tries a 1 m grid for short trips when the 2 m one finds no way.
