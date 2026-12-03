# 122: Sicily's heights and water from real data

**What to build:** Replace the painted heights and water maps with ones made from Sicily's real elevation and coastline, scaled down 1:15. From the developer, 2026-11-19: the map is "a real place just scaled down ... I have chosen Sicily so we can use its map and topological data to develop the map".

**Read first:** ADR 0028, ADR 0020 (tiles). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 167)

## Decided

- Scale 1:15 across the map. Box: the main island plus the Egadi (west) and Aeolian (north) islands; everything else is sea.
- **Heights stretched ×4** after the 1:15 scale (developer, 2026-11-22): Etna's 3,357 m becomes about 895 m. The factor is a configuration value. Expect many slopes too steep to walk; that suits "mountains are crossed through passes" (ticket 36).
- **Rivers: the big and medium ones** (developer, 2026-11-22): every OpenStreetMap way tagged `waterway=river` (not `stream`, `canal` or `ditch`), plus lakes (`natural=water`). Rivers are drawn at least 3 m wide in the game so they read.
- Shallows: a band 15 m wide along every coast, wadeable (ticket 36's "shallows only").
- Sources: heights from **Copernicus DEM GLO-30** (free, attribution required); coast, rivers and lakes from **OpenStreetMap** (ODbL, attribution required).
- Downloads go into an ignored folder (`Data/Source/`, add it to `.gitignore`); never commit source data.

## To build

- [x] A script `scripts/make-sicily-maps.py` that downloads (or reads already-downloaded) source files, reprojects to a flat metre grid centred on the box, and writes the 16-bit heights PNG and the water PNG the pipeline reads today
- [x] It records the source files, dates and versions in `docs/maps/sicily-sources.md`
- [x] Outputs replace `overworld-heights-ai.png` and `overworld-water-ai.png` (labelled "AI" in Unity, per the art rule)
- [x] `ContinentSetup.cs`: the new map size (about 21 × 16 km) and `HeightScale` for the ×4 stretch
- [x] A credits text `docs/maps/CREDITS.md` with the two attributions, and the same lines in the game's credits (if there is no credits screen yet, add them to the build's `HOW TO PLAY.txt`)
- [x] A low-detail preview `docs/maps/sicily-preview.png` (land, water, a 1 km grid, real place names for the 20 largest towns) for tickets 123 and 124
- [x] `ContinentMapsTest` updated to the new size; a test that a few known points read as land or sea (Etna's summit high land, Palermo's harbour sea)

- [x] Rivers (`waterway=river`) and lakes (`natural=water`) from OpenStreetMap on the water map (from the Geofabrik extract, see the second comment)

## Where to work

- Today's script: `scripts/make-overworld-heights.py` (copy its output format exactly)
- Pipeline: `Assets/Editor/Overworld/ContinentSetup.cs`, `OverworldSourceAsset.cs`
- Tests: `Assets/Tests/EditMode/ContinentMapsTest.cs`, `TerrainPipelineTest.cs`

## Heads-up

Downloading needs network access. If the script can't download, have it print the exact files and URLs to fetch by hand and read them from `Data/Source/`; set the ticket to `ready-for-human` with that list.

## Out of scope

- Baking the tiles (ticket 126). Placing regions, towns and gates (123, 124).

## Comments

**2026-11-25** (Claude)

*Built.* `scripts/make-sicily-maps.py` downloaded the 12 Copernicus GLO-30 tiles (two of them, N36 E013 and one more, do not exist: open sea; about 50 MB in `Data/Source/dem/`, now git-ignored) and made the maps at 5 m a pixel, 4200 x 3200, north up:
- `docs/maps/overworld-heights-ai.png` (16 bit, 900 m for white) and `overworld-water-ai.png`, copied by `ContinentSetup` into `Assets/Art/Maps` (labelled AI as before). Real heights x 4/15, land at least 5 m, sea level 4 m, shallows 15 m wide at 2.5 m along every coast, then the floor falls to 0. Etna comes out at 882 m (the smoothed model's 3,309 m).
- `ContinentSetup`: 84 x 64 tiles of 250 m (21 x 16 km), `HeightScale` 900, `HeightStretch` 4, `maxHeight` 920, and `GeoToWorld(lat, lon)`, the same projection as the script (a flat metre grid, true along each row, centre lon 13.95, lat 37.75).
- `docs/maps/sicily-preview.png` (land, a 1 km grid, 24 real place names: the 20 largest towns plus Etna, Favignana, Lipari and Stromboli), `docs/maps/sicily-sources.md`, `docs/maps/CREDITS.md`, and the same credits in the build's `HOW TO PLAY.txt` (the `Builds` folder is not in Git).
- `ContinentMapsTest` reads the new size and checks Etna (high land), Palermo (low land) and its harbour (sea), Agrigento (land), the sea off the south-west, Favignana and Stromboli (land) and the far corner (sea). It passes.

*Not done: rivers and lakes.* The public Overpass servers (overpass-api.de, kumi, private.coffee, mail.ru, openstreetmap.fr) refused or timed out from here, so nothing was fetched from OpenStreetMap. The coast comes from the elevation model instead (land where the model is above the sea, specks under about a hectare dropped), and the water map is empty. The script still has the OpenStreetMap path (coast, rivers, lakes, fetched in 12 pieces), untried; run it with no `--dem-only` once `Data/Source/osm/{coast,rivers,lakes}.json` exist. Two ways to get them: fetch the three queries from the error text by hand at overpass-turbo.eu, or allow me to download the Geofabrik Sicily extract (roughly 100 MB, a different source from the one you approved) and read it with a PBF reader.

*Left failing for 123, 124 and 126.* Sites in `ContinentLayout` still sit where the drawn map put them, so these existing tests fail on the new map: `ContinentCrossingTest` (towns and gate spots on land: 22 are in the sea; the crossing is now 100 minutes, not 40, as the new map is three times the land), `SettlementTradeTest` (two: Peninsula castle's forest share and Southport's mine) and `SpreadOutStressTest` (1.56 ms against 1 ms, the known speed flake, here on the bigger map). Ticket 126 moves the sites onto land and rebakes.

**2026-11-25, later** (Claude): rivers and lakes done. With your OK I downloaded the Geofabrik extract `isole-latest.osm.pbf` (https://download.geofabrik.de/europe/italy/isole/, Sicily and Sardinia, 217 MB, snapshot of 23 November 2026, in `Data/Source/osm/`, git-ignored) and the script reads the coast (`natural=coastline`), rivers (`waterway=river`) and lakes (`natural=water` that are not rivers, canals, streams or ditches) out of it with `pyosmium` (`pip install osmium`). The maps are made again: the coast is now OpenStreetMap's (726 ways), 201 river ways are drawn one pixel (5 m) wide, 32 lakes of 0.3 km2 or more are filled, and the water map holds them (32,768 pixels). The script no longer needs Overpass; the `--dem-only` switch stays for a run without OpenStreetMap. `docs/maps/sicily-sources.md` records the extract. Not read: multipolygon relations (a few big lakes), and a thin strip of mainland Italy on the box's east edge is not drawn.

The earlier comment's list of tests left failing is superseded by ticket 126's comment.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167.
