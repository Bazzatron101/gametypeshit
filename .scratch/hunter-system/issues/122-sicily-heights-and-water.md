# 122: Sicily's heights and water from real data

**What to build:** Replace the painted heights and water maps with ones made from Sicily's real elevation and coastline, scaled down 1:15. From the developer, 2026-11-19: the map is "a real place just scaled down ... I have chosen Sicily so we can use its map and topological data to develop the map". ADR 0028.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] A script (beside `scripts/make-overworld-heights.py`, or replacing it) turns a real elevation model and coastline into the two maps the continent pipeline already reads: 16-bit heights and water
- [ ] The source data is downloaded by the script into an ignored folder, not committed; the script records which files and versions it used
- [ ] Scale 1:15 across the map; heights scaled by 1:15 then stretched by a configurable factor (start at ×2, so Etna stands about 450 m)
- [ ] The map covers the main island, the Egadi and the Aeolian islands; everything else in the box is sea
- [ ] Water: the sea from the coastline, the larger rivers and lakes; shallows along the shore (ticket 36's "shallows only") from the sea-floor depth or a fixed band
- [ ] The maps are labelled "AI" in Unity (memory rule) and replace `overworld-heights-ai.png` and `overworld-water-ai.png`; `ContinentSetup`'s size and height scale follow
- [ ] A credits note beside the maps and in the game's credits for the elevation model and OpenStreetMap
- [ ] A low-detail preview image of the result in `docs/maps` for laying out regions and gates (tickets 123, 124)

## Notes

- Suggested sources: **Copernicus DEM GLO-30** (30 m, free with attribution) or **TINITALY** (10 m, Italy only, CC BY 4.0) for heights; **OpenStreetMap** (ODbL, attribution) for the coast, rivers and lakes. At 1:15, a 30 m sample is 2 m in the game, finer than needed for the 16 m coarse map, and fine detail can be filled with noise as today.
- Baking and streaming the bigger map is ticket 126.

**To settle in triage:**
- **Height stretch:** ×2 (suggested), or more so the Madonie and Nebrodi read as real mountains?
- **Which rivers:** only the big ones (Simeto, Salso, Belice, Platani, suggested), or more?
