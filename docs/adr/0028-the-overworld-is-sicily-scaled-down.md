# 0028: The overworld is Sicily, scaled down 1:15

**Status:** Accepted (2026-11-19)

_Replaces the drawn map (`docs/maps/overworld-reference.webp`) and the size in ADR 0015 (about 10.5 × 7.5 km).
Every rule in ADR 0015 still holds: no walls, regions open by rank and story, gates found by walking, light
danger that follows the gates._

## Context

The continent is built from a hand-drawn map. Its heights and water are painted images
(`docs/maps/overworld-heights-ai.png`, `overworld-water-ai.png`, made by `scripts/make-overworld-heights.py`),
and the layout of regions, towns and gates (ticket 36, `ContinentLayout.cs`) is placed on that drawing.

The developer (2026-11-19): the map becomes "a real place just scaled down so it is easier to map out and
work on", and the place is **Sicily**, "so we can use its map and topological data to develop the map".

The developer chose:
- **1:15**, a bigger world than today's;
- **heights exaggerated**, so the hills and Etna read clearly once scaled down;
- **real Sicilian names** for regions, towns and places; gates renamed to fit;
- the main island **plus the Egadi and Aeolian islands**.

## Decision

- **The land is Sicily at 1:15.** One metre in the game is 15 m of the real island. The main island
  (about 280 × 190 km) becomes about 19 × 12.5 km; with the Egadi (west) and Aeolian (north) islands, the
  map's box is about 21 × 16 km. The world's origin stays at the box's centre (ADR 0015), so nothing is more
  than about 13 km out, where float precision is still a couple of millimetres.
- **Heights come from a real elevation model,** scaled down by the same 1:15 and then stretched by a
  configurable factor (suggested ×2: Etna's 3,357 m becomes about 450 m instead of 224 m). Real slopes come out
  about twice as steep, which suits "most mountains are crossed through passes" (ticket 36).
- **Coast, rivers and lakes come from map data** (OpenStreetMap), at the same scale.
- **Real names.** Regions, towns, castles and landmarks use real Sicilian names. A gate keeps what it is (a
  drowned chapel, a deep mine) and is named after the real place it stands at.
- **West to east still holds.** The guild town is on the west coast (Trapani is suggested), and the world
  unrolls east towards Etna and Messina. The S-rank ground is suggested to be Etna, the south-east and the
  Aeolian islands (Stromboli as the Rift).
- **The data is credited.** The elevation model and OpenStreetMap need attribution: a credits entry in the
  game and a note beside the source files.

## Consequences

- The continent is rebuilt. Its source images, the region and gate layout (ticket 36), the towns
  (tickets 82 to 91), the roads, rivers and bridges, and every site in `ContinentLayout.cs` are re-placed on
  Sicily. The rules decided on the drawn map stay; only where things stand changes.
- **About three times the land.** The main island is about 114 km² of land at 1:15, against about 50 km² on
  the drawing. A crossing west to east is about 70 minutes walking and 20 mounted (16 m/s). More gaps between
  places, filled the way ticket 36 planned (carts, leaks, camps, shrines, viewpoints), or with more places.
- **Streaming:** the box is about 5,400 tiles of 250 m, but much of it is sea. Tiles that are all deep sea are
  not baked; that leaves about 2,000 tiles, roughly 650 MB of ground data (against 1,260 tiles and 400 MB
  today). Git LFS is needed before the bake.
- **Islands need a way across.** ADR 0015 and ticket 36 have the sea as shallows only, with a single ship. The
  Egadi and Aeolian islands are reached by ferry or ship from a port (to settle in ticket 125).
- **Real places as dungeons.** Gates named after real towns and churches are fiction about a real place; the
  credits can say so.
- The drawn map and its painted images are kept in git history and removed from `docs/maps` once Sicily's
  images replace them.

## Update (2026-11-22)

- **Heights are stretched ×4,** not ×2: Etna stands about 895 m. Many slopes become too steep to walk, crossed by passes.
- **Rivers:** every OpenStreetMap `waterway=river` (big and medium rivers), plus lakes; no streams or canals.
