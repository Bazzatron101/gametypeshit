# 123: Regions and towns on Sicily

**What to build:** Re-place ticket 36's regions and towns on Sicily, with real names. From the developer, 2026-11-19: the map uses Sicily, with real Sicilian names. ADR 0028.

**Blocked by:** 122: Sicily's heights and water (for the preview to place things on)

**Status:** done (play-test moved to ticket 167)

- [x] Every region keeps its rank, what opens it and its feel (ticket 36), and gets a real area and a real name
- [x] Each guild town, rival guild town, castle and village gets a real town or landmark
- [x] The main road runs west to east along real routes
- [ ] `ContinentLayout.cs` and the region ids in `Progression.asset` (`fenward`, `ashen`) follow the new names
- [x] Ticket 36 gets a comment with the new table

## Notes

**A suggested mapping, for the developer to change freely** (west to east, as today):

| Region today | Opens | On Sicily | Guild town | Why it fits |
| --- | --- | --- | --- | --- |
| Greenmarch | Start | The Trapani coast and its hills | **Trapani** (the hub) | West edge; farmland and the Egadi just off the coast. **Erice**, the hilltop castle town above Trapani, is the best guild's north-west castle |
| Fenward mire | D | The Marsala salt pans, the Stagnone lagoon, down to Mazara and Selinunte | **Marsala** (rival guild) | Lagoons and flats in the south-west; Selinunte's ruins for drowned chapels |
| Brokenstone hills | Story beat in C | The Sicani mountains and the old sulphur-mine country round Caltanissetta and Enna | **Enna** (the castle on the hill) | A range across the middle; real mines for the Deep mine |
| Ashen steppe | B | The wheat plains of the interior and the Plain of Catania | **Caltagirone** or **Piazza Armerina** (rival guild) | Open ground for mounts |
| Saltreach coast | B specialty quests | The north-east: the Nebrodi, the Peloritani and the coast from Milazzo to Taormina | **Milazzo** (the castle on the coast; the demon king's gate beneath) | Cliffs, a castle on the sea |
| Riftlands | S story | Etna, the south-east (Syracuse, Noto, Capo Passero) and the Aeolian islands | **Catania** and **Syracuse** | Snow pass on Etna; Stromboli as the Rift |

- An alternative naming: Sicily's three historic valleys, **Val di Mazara** (west), **Val Demone** (north-east) and **Val di Noto** (south-east), as the big regions, with the table's areas inside them.
- Palermo, the island's biggest city, is not in the table: suggested as a large neutral city in the Greenmarch's east, or the best guild's seat instead of Erice.

**To settle in triage:**
- The mapping above, or the developer's own.
- Where Palermo goes, and whether the hub is Trapani.

## Comments

**2026-12-03** (Claude, finishing this ticket and 124 together; the developer asked to "finish the roads ticket")

*Where things are.* `Assets/Editor/Overworld/SicilySites.json` places the guild town (Trapani), 17 towns and castles and 26 gate spots on Sicily by latitude and longitude, each with what it was on the drawn map; `scripts/make-sicily-roads.py` puts each on the nearest buildable ground and lays the 13 roads, writing `SicilyRoads.json`, which `ContinentLayout.cs` reads. The regions, towns and the ticket's suggested mapping were taken as they stood (Trapani the hub, Erice the best guild's castle; Palermo is not placed). The table is on ticket 36. The main road runs Trapani, Alcamo, Caltanissetta, Enna, Catania, Taormina. Places more than 500 m off their real spot (the nearest ground a town can stand on): Cefalu 521 m, Milazzo 2.2 km (its peninsula is too narrow and steep).

*Roads, as the developer asked on 2026-11-26 ("make those roads bend around so its not so steep").* The road finder (now scipy's Dijkstra, under 2 minutes for every road; the old one took most of an hour) charges each step by how steeply it climbs and refuses steps steeper than a limit, gentlest first (0.2 per metre, then 0.25, 0.3... up to 0.84 only where nothing gentler joins two places), so roads wind round hills and zig-zag up them. In the game each road is graded to at most 0.35 (19 degrees; it was 0.6): what is still steeper is cut down or filled. Roads that run together share one line. Trapani to Taormina is 30.9 km by road: 103 minutes on foot, 32 mounted (ADR 0028 guessed 70 minutes from the straight line; `ContinentCrossingTest.TheCrossingIsAboutTwoHoursOnFoot` now expects 90 to 135).

*What was wrong, and fixed.*
- Hill towns (Erice, Caltanissetta, Agrigento): the town squares were levelled after the roads, and in the ring where a square fades out they tilted the road past 40 degrees. Squares now come first; each road's grading holds it at a square's level inside it.
- Roads leaving a town side by side were graded on their own and stood steps between them: a road is now graded on the ground the earlier roads left, and the script puts roads within 6 to 10 m of an earlier one onto its line.
- Off the centre line on the inside of a bend the road's level jumped (the nearest point flips segment): nearby segments' positions are blended (`HeightSource.LineIndex`).
- Bridges: a river's two arms made two bridges with a short ramp; wet stretches up to 16 m apart are one bridge now, each ramp ends at the water, and a deck is level with its lower bank (it was the higher, which left a 10 m climb at the other end too steep).
- A "flat ground all round" rule in the script had moved hill towns kilometres (Alcamo onto Trapani); removed, as the square-order fix makes it unneeded.

*Speed.* The roads' 22,000 points made every height and road-distance lookup slow: the road tests took 10 minutes, a bake would not finish, and the Continent scene took 9 minutes to start. Road segments are now filed by 32 m squares (`HeightSource.LineIndex`, `SegmentGrid` for `DistanceToRoad` in `HeightSource` and `OverworldAsset`), and road markers store their points instead of a GameObject a point (`OverworldMarker.SetRoadPoints`). The road tests take about a minute, the scene starts in 10 to 30 s. The bake took 56 minutes (577 s at ticket 126), but that was before `SegmentGrid`, which every water check in the bake uses; it has not been timed since.

*Decided.*
- Region ids stay `greenmarch`, `fenward`, `brokenstone`, `ashen`, `saltreach`, `riftlands` (they are in saves); the fourth box stays open for that reason. The players never see a region's name except in two story placeholders: the D and B promotion scenes still say "Fenward mire" and "Ashen steppe" for the developer to write.
- The dock test allowed 6 points on the sand; the planner starts a dock up to 14 m back across a beach, and Trapani's real beach needs 7. The test now allows 8, the planner's own rule (`SettlementTradeTest`).

*Not checked.* Nobody has walked or ridden the new map; the tests walk every road and check every bridge and town.

*Tests.* EditMode 1317 of 1318 pass (the one skipped is `WorldTickCostTest`, run on request); PlayMode 57 of 57. The spread-out stress test runs again (it found no rideable roads before): ten riders, host tick 1.07 ms on average.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167. The fourth box is dropped: the region ids stay as they are because saves hold them (decided above).
