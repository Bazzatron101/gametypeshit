# Sicily map sources

Made by `scripts/make-sicily-maps.py` (ticket 122, ADR 0028) on 2026-11-25.

## Scale and box

- 1:15 (a game metre is 15 real metres), then heights stretched x4 (Etna's 3,357 m is about 895 m); `HEIGHT_STRETCH` in the script, `HeightScale` 900 m for white in the PNG.
- Box 21000 x 16000 game metres (315 x 240 real km), centred on lon 13.95, lat 37.75; 4200 x 3200 pixels of 5 m, north up.
- Overpass bounding box (south, west, north, east): `36.6699,12.1338,38.8301,15.7662`.
- Flat metre grid, true along each row: lat = 37.75 + y / 111100; lon = 13.95 + x / (111320 * cos(lat)); x and y real metres from the centre. `ContinentSetup.GeoToWorld` is the same formula.
- Sea level 4 m; land is at least 5 m; a band of shallows 15 m wide at 2.5 m runs along every coast, then the floor falls to 0.
- Rivers are one pixel (5 m) wide; lakes under 0.3 km2 real are left out.

## Sources (not committed: `Data/Source/` is ignored)

- **Copernicus DEM GLO-30**, 30 m, from the public bucket `copernicus-dem-30m` (AWS Open Data). Tiles:
  - `Copernicus_DSM_COG_10_N36_00_E012_00_DEM.tif` (301417 bytes, ETag "cf3949378779f145ceaec90b975773ef", last modified Mon, 09 May 2022 14:18:25 GMT, fetched 2026-11-24)
  - N36 E13: no tile (open sea)
  - `Copernicus_DSM_COG_10_N36_00_E014_00_DEM.tif` (7404386 bytes, ETag "e75b5d164a6823fff60f1f6eec461327", last modified Mon, 09 May 2022 14:18:25 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N36_00_E015_00_DEM.tif` (2479961 bytes, ETag "0943baeacd5cbf032e982e296a2d651f", last modified Mon, 09 May 2022 14:18:25 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N37_00_E012_00_DEM.tif` (10445476 bytes, ETag "6f0247bb3341e85f486e9b92e338f35f", last modified Mon, 09 May 2022 14:19:05 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N37_00_E013_00_DEM.tif` (31793282 bytes, ETag "b5c1b6070d3c029fb880dfb706a55498", last modified Mon, 09 May 2022 14:19:05 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N37_00_E014_00_DEM.tif` (43328063 bytes, ETag "f3c9933dc39d8f84c70549c545d32eb5", last modified Mon, 09 May 2022 14:19:05 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N37_00_E015_00_DEM.tif` (11547146 bytes, ETag "1c2a1a040e56b3d4e975b247fa5c63da", last modified Mon, 09 May 2022 14:19:06 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N38_00_E012_00_DEM.tif` (1961924 bytes, ETag "7c952d9acfd9ef687050e846fc93cbda", last modified Mon, 09 May 2022 14:19:45 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N38_00_E013_00_DEM.tif` (4258102 bytes, ETag "396c5d67e9b76e3a7f3f6b5b6babf555", last modified Mon, 09 May 2022 14:19:45 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N38_00_E014_00_DEM.tif` (4262301 bytes, ETag "67d62b5a6ac811fa299f62312207b9a9", last modified Mon, 09 May 2022 14:19:45 GMT, fetched 2026-11-24)
  - `Copernicus_DSM_COG_10_N38_00_E015_00_DEM.tif` (12625449 bytes, ETag "e8bbeb3f125f60b182d9322b48561c78", last modified Mon, 09 May 2022 14:19:45 GMT, fetched 2026-11-24)
- **OpenStreetMap**, through the Overpass API (`natural=coastline` ways, `waterway=river` ways, `natural=water` ways that are not rivers, canals, streams or ditches); read from the Geofabrik extract `isole-latest.osm.pbf` (https://download.geofabrik.de/europe/italy/isole.html; Sicily and Sardinia, snapshot 2026-11-24T23:17:27Z, ~217 MB) because the public Overpass servers refused requests. Multipolygon relations (a few large lakes) are not read.

Credits for both are in `docs/maps/CREDITS.md`.
