# 153: Bake the overworld on every core

**What to build:** Make the continent's bake fast enough to run without planning around it. Found in a code review on 2026-12-03. The tiles are not in git on purpose (`.gitignore`, ticket 45), so every fresh copy of the project needs a bake, and so does every change to the map. The last full bake (tickets 123 and 124) took 56 minutes of tile work on one core of twelve (`OverworldTools.Bake` handles one tile after another); ticket 126's took under 10 minutes before the roads were graded.

**Read first:** ADR 0020 (tiles), ticket 126's comment, `docs/measurements/overworld-streaming.md`.

**Blocked by:** none

**Status:** needs-triage

- [ ] Time a full bake today, step by step (town planning, tiles, the coarse map, the asset), since `SegmentGrid` (ticket 124) sped up the road lookups the bake uses; record it in `docs/measurements/`
- [ ] Bake tiles on all cores: the work per tile (sampling heights, classifying cells, marking buildings, encoding) is independent; anything that must stay on Unity's main thread (sculpted `Terrain` tiles, `AssetDatabase`, the progress bar) stays there
- [ ] `HeightSource` is safe to read from several threads during a bake (its prepared data built once before; its road profiles already take a lock)
- [ ] The same bake gives byte-for-byte the same tiles as before, one core or many (a test on a small area)
- [ ] Town planning (about 20 minutes on its own last time) is timed and, if it is a large share, sped up the same way or by its own fix
- [ ] The time before and after is in the measurements and the ticket

## Notes

- 2,072 tiles of 257 × 257 height samples each is about 137 million samples; at the last bake's speed that is about 25 µs a sample.

## Comments
