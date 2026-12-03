# 124: The gates on Sicily

**What to build:** Give every gate a real site on Sicily and a name from that place. From the developer, 2026-11-19: real Sicilian names, with gates renamed to fit. ADR 0028.

**Blocked by:** 123: Regions and towns on Sicily

**Status:** done (play-test moved to ticket 167)

- [x] Every gate (ticket 36's list, tickets 69 and 100 to 111) keeps its rank, race, boss, kind (known, hidden, story-appearing) and quests, and gets a real site in its region
- [x] A gate's name is the real place plus what it is (for example "Selinunte's drowned temple"); its id stays, so saves still work
- [x] Leak zones and the roads to each gate are re-placed with it
- [x] The rank-up quests stay on the same gates (ticket 109): E to D Thornwood hollow, D to C Deep mine, C to B the Battlefield, B to A the Drowned chapel, A to S Snow pass
- [x] `ContinentLayout.cs` sites follow; the gate board shows the new names

## Notes

**First suggestions, to change freely:**
- **Snow pass** (A, dragon kin, the A to S raid): on Etna's summit.
- **Deep mine** (D, the D to C rank-up): a sulphur mine near Caltanissetta.
- **Drowned chapel** (B, mermaids, the B to A rank-up): Selinunte's temples by the sea, or the Stagnone lagoon.
- **Lighthouse:** Capo Peloro, Sicily's north-east tip at the Strait of Messina.
- **Great quarry:** the Latomie of Syracuse, or the Cusa quarries near Selinunte.
- **Battlefield** (C to B): the plain below Enna, or Himera, the site of a famous battle on the north coast.
- **The Rift:** Stromboli.

**To settle in triage:** each gate's site, gate by gate; the developer may prefer to mark them on ticket 122's preview map, as with the drawn map.

## Comments

**2026-12-03** (Claude; built with ticket 123, see its comment for the roads)

All 26 gate spots of ticket 36 have a real site in their region (`SicilySites.json`, `gates`), with names after the tickets' suggestions: Selinunte's drowned temple, Floristella deep mine (sulphur mines by Enna), Gessolungo great quarry, Piazza Armerina battlefield, Capo Peloro lighthouse, Etna snow pass, Valle del Bove rift and so on. The three gates with content are renamed on their assets by the continent build (`GateDefinitionAsset.SetDisplayName`); their ids (`goblin-warren`, `thornwood-hollow`, `battlefield`) are unchanged, so saves, rank-up quests and the board keep working. Leaks follow each gate's entrance, so they moved with it; gates sit off the roads as before (no road is laid to a gate). Spots more than 500 m off their real place: Capo Peloro lighthouse 3.8 km and the Capo Milazzo coast quest 2.3 km (narrow, steep capes).

Ticket 126's three ignored road tests (`ContinentCrossingTest`) and `ContinentSceneTest.TheRoadReachesTaorminaOnTheEastCoast` (it was Saltreach) run again and pass.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167.
