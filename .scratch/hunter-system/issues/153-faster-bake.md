# 153: Bake the overworld on every core

**What to build:** Make the continent's bake fast enough to run without planning around it. Found in a code review on 2026-12-03. The tiles are not in git on purpose (`.gitignore`, ticket 45), so every fresh copy of the project needs a bake, and so does every change to the map. The last full bake (tickets 123 and 124) took 56 minutes of tile work on one core of twelve (`OverworldTools.Bake` handles one tile after another); ticket 126's took under 10 minutes before the roads were graded.

**Read first:** ADR 0020 (tiles), ticket 126's comment, `docs/measurements/overworld-streaming.md`.

**Blocked by:** none

**Status:** done

- [x] Time a full bake today, step by step (town planning, tiles, the coarse map, the asset), since `SegmentGrid` (ticket 124) sped up the road lookups the bake uses; record it in `docs/measurements/`
- [x] Bake tiles on all cores: the work per tile (sampling heights, classifying cells, marking buildings, encoding) is independent; anything that must stay on Unity's main thread (sculpted `Terrain` tiles, `AssetDatabase`, the progress bar) stays there
- [x] `HeightSource` is safe to read from several threads during a bake (its prepared data built once before; its road profiles already take a lock)
- [x] The same bake gives byte-for-byte the same tiles as before, one core or many (a test on a small area)
- [x] Town planning (about 20 minutes on its own last time) is timed and, if it is a large share, sped up the same way or by its own fix
- [x] The time before and after is in the measurements and the ticket

## Notes

- 2,072 tiles of 257 × 257 height samples each is about 137 million samples; at the last bake's speed that is about 25 µs a sample.

## Comments

**2026-12-03** (Claude)

*Measured, then fixed.* The bake now logs each step ("Bake timing"). A full rebuild before the change: the bake took 3,418 s, of which **planning the towns 3,054 s**, the tiles 345 s (already on every core by then), the coarse map 16.5 s, the asset 2.4 s. So the hour was the towns, not the tiles, as this ticket had guessed. After: **the bake 331 s** (towns 15 s, tiles 307 s on 12 threads, coarse map 6.9 s, asset 1.7 s); the whole rebuild 8 minutes instead of 58. `docs/measurements/overworld-bake.md` has the table.

*What it was.*
- **Towns:** `PlanTowns` had its own "distance to the nearest road", which looked at all 22,000 road points for every spot a building might stand on (the copies in `HeightSource` and `OverworldAsset` were indexed in ticket 124; this third one was missed). It now uses `SegmentGrid`, reaching the road clearance plus a metre: every caller only asks whether a spot is on a road, within half a metre, or inside the clearance, so the answers are the same.
- **Tiles:** `OverworldTools.BakeTiles` bakes them with `Parallel.For`, each thread with its own buffers; tiles sculpted in Unity's Terrain are read on the main thread first; the deep-sea list keeps row order; the editor's progress bar and Cancel stay on the main thread while the work runs. On 35 tiles round Trapani: 17.1 s on one thread, 3.8 s on twelve (4.5 times; the PC has 10 physical cores, some of them efficiency cores, and 12 logical).
- **`HeightSource`** prepares under a lock on first use (on the main thread: it reads the painted maps' textures), and its road profiles are published with `Volatile`, so many threads read it safely. `Mathf.PerlinNoise` turned out to be safe off the main thread.

*Checked.* `BakeTilesTest`: 29 baked tiles round Trapani are byte-for-byte the same on one thread and on twelve, and the same as the files the bake before the change wrote. The rebuild after the change wrote a `Continent.asset` byte-for-byte the same as the rebuild before it. EditMode 1325 of 1326, PlayMode 57 of 58 (the skips are `WorldTickCostTest` and the UI probe, as before).

*One thing found on the way.* Against the bake committed with tickets 123 and 124, the one before this change differs at a single town, Gela (34 decorations and buildings placed differently; every other town the same). That bake read the road points from child GameObjects (a tiny rounding in each), these from the exact stored points (ticket 124's last change), and a building spot at Gela evidently sat on the edge of the road clearance. Not proven, but nothing else differs, and two bakes since agree exactly. The new layout goes in with this ticket.

