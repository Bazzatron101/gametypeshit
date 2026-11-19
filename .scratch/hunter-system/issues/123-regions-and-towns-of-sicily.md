# 123: Regions and towns on Sicily

**What to build:** Re-place ticket 36's regions and towns on Sicily, with real names. From the developer, 2026-11-19: the map uses Sicily, with real Sicilian names. ADR 0028.

**Blocked by:** 122: Sicily's heights and water (for the preview to place things on)

**Status:** needs-triage

- [ ] Every region keeps its rank, what opens it and its feel (ticket 36), and gets a real area and a real name
- [ ] Each guild town, rival guild town, castle and village gets a real town or landmark
- [ ] The main road runs west to east along real routes
- [ ] `ContinentLayout.cs` and the region ids in `Progression.asset` (`fenward`, `ashen`) follow the new names
- [ ] Ticket 36 gets a comment with the new table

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
