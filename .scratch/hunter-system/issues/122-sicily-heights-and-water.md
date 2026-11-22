# 122: Sicily's heights and water from real data

**What to build:** Replace the painted heights and water maps with ones made from Sicily's real elevation and coastline, scaled down 1:15. From the developer, 2026-11-19: the map is "a real place just scaled down ... I have chosen Sicily so we can use its map and topological data to develop the map".

**Read first:** ADR 0028, ADR 0020 (tiles). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

## Decided

- Scale 1:15 across the map. Box: the main island plus the Egadi (west) and Aeolian (north) islands; everything else is sea.
- **Heights stretched ×4** after the 1:15 scale (developer, 2026-11-22): Etna's 3,357 m becomes about 895 m. The factor is a configuration value. Expect many slopes too steep to walk; that suits "mountains are crossed through passes" (ticket 36).
- **Rivers: the big and medium ones** (developer, 2026-11-22): every OpenStreetMap way tagged `waterway=river` (not `stream`, `canal` or `ditch`), plus lakes (`natural=water`). Rivers are drawn at least 3 m wide in the game so they read.
- Shallows: a band 15 m wide along every coast, wadeable (ticket 36's "shallows only").
- Sources: heights from **Copernicus DEM GLO-30** (free, attribution required); coast, rivers and lakes from **OpenStreetMap** (ODbL, attribution required).
- Downloads go into an ignored folder (`Data/Source/`, add it to `.gitignore`); never commit source data.

## To build

- [ ] A script `scripts/make-sicily-maps.py` that downloads (or reads already-downloaded) source files, reprojects to a flat metre grid centred on the box, and writes the 16-bit heights PNG and the water PNG the pipeline reads today
- [ ] It records the source files, dates and versions in `docs/maps/sicily-sources.md`
- [ ] Outputs replace `overworld-heights-ai.png` and `overworld-water-ai.png` (labelled "AI" in Unity, per the art rule)
- [ ] `ContinentSetup.cs`: the new map size (about 21 × 16 km) and `HeightScale` for the ×4 stretch
- [ ] A credits text `docs/maps/CREDITS.md` with the two attributions, and the same lines in the game's credits (if there is no credits screen yet, add them to the build's `HOW TO PLAY.txt`)
- [ ] A low-detail preview `docs/maps/sicily-preview.png` (land, water, a 1 km grid, real place names for the 20 largest towns) for tickets 123 and 124
- [ ] `ContinentMapsTest` updated to the new size; a test that a few known points read as land or sea (Etna's summit high land, Palermo's harbour sea)

## Where to work

- Today's script: `scripts/make-overworld-heights.py` (copy its output format exactly)
- Pipeline: `Assets/Editor/Overworld/ContinentSetup.cs`, `OverworldSourceAsset.cs`
- Tests: `Assets/Tests/EditMode/ContinentMapsTest.cs`, `TerrainPipelineTest.cs`

## Heads-up

Downloading needs network access. If the script can't download, have it print the exact files and URLs to fetch by hand and read them from `Data/Source/`; set the ticket to `ready-for-human` with that list.

## Out of scope

- Baking the tiles (ticket 126). Placing regions, towns and gates (123, 124).
