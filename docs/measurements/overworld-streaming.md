# Overworld streaming: memory and load times

Ticket 40, ADR 0020. Measured 2026-11-15 in the editor (EditMode tests in `OverworldStreamingTest`),
on the developer's PC, with the 1 km test patch (ticket 39) and the full map's tile grid (ADR 0015).

## Setup

- Tiles of 250 m, 257 × 257 height samples (about 1 m), so 256 × 256 ground kinds.
- Load radius 600 m, unload radius 800 m (`OverworldScene`'s defaults). A tile loads when its square comes
  within 600 m of a player, and is dropped once it is more than 800 m from every player.
- Full map: 42 × 30 = 1,260 tiles (about 10.5 × 7.5 km).

## Memory (the simulation's ground)

| | Tiles | Ground in memory |
| --- | --- | --- |
| One tile | 1 | 328 KB |
| One player | 32 | 10.2 MB |
| Ten players spread apart (host) | 320 | 102.4 MB |
| The whole map, if all loaded | 1,260 | about 400 MB |

A client holds one player's tiles (about 10 MB of ground). The host holds every player's, so ten players
spread across the map cost it about 100 MB, a quarter of loading everything. The coarse map (16 m) for
the whole map is about 1.5 MB more on every machine.

The shown meshes of loaded tiles add to this on clients (about 24,000 vertices per near tile at 4 m
facets). The host draws them too when it is also a player; a dedicated host would not need them.

## Load times (one tile)

| Step | Where | Worst of three tiles |
| --- | --- | --- |
| Read and decode the file | Worker thread | 4.9 ms |
| Build the shown mesh's contents | Worker thread | 31.0 ms |
| Make the Mesh | Main thread | 0.7 ms |

The main thread spends under a millisecond per tile, and at most two tiles go in per frame, so loading
does not cause a hitch. A tile is ready about 36 ms after it is asked for.

## Fast enough for a mount

`LoadingKeepsAheadOfAMountAt16MetresASecond` rides 5 km at 16 m/s while every tile takes a full second
to arrive, about 28 times the measured time, and is never held up. A tile is asked for 600 m ahead,
about 37 s of riding. With the next tile only asked for at its edge, the same ride is held up at every tile.

## Not measured

- A standalone build, rather than the editor.
- A slow hard disk; these numbers are from the developer's PC.
- Ten real players on a full-size map: that is ticket 44's stress test, once the full map exists (ticket 45).

## The Sicily map (ticket 126, ADR 0028)

Measured 2026-11-25 in the editor, on the developer's PC, after baking the continent from Sicily's real heights (ticket 122).

- The box is 21 x 16 km: 84 x 64 = 5,376 tiles of 250 m. A tile that is all open sea (nowhere above 1.6 m, which is 24 m or more
  from any coast) is not baked: **2,071 tiles are baked and 3,305 are deep sea**. A deep-sea tile has no file; ground there answers
  as deep water (nobody walks there, nothing waits for it) and its height comes from the coarse map, which still covers the whole box.
  Deep-sea tiles are never asked for by the streamer.
- On disk: **651 MB** of tiles (about 314 KB a tile; not in git, see `.gitignore`) plus the coarse map. The bake took about 10 minutes
  (578 s for the tiles) in batch mode at ticket 126; see `overworld-bake.md` for today's (ticket 153).
- Memory: a player's 32 tiles are still about 10 MB; ten players spread apart still cost the host about 100 MB (fewer on the coast,
  where some of the tiles round them are sea). The whole map, if everything were loaded, is now 2,071 tiles, about 650 MB.
- Float precision at the corners (about 13 km from the origin): a float's step there is about a millimetre. `DeepSeaAndCornersTest`
  walks and rides at three corners of the box: every step of a 60 Hz tick is 5/60 m walking and 16/60 m riding, and the steps
  differ by under 4 mm; the same moves from the same start give the same place twice (so prediction agrees with the host).
- Streaming keeps ahead of a mount at 16 m/s as before (`LoadingKeepsAheadOfAMountAt16MetresASecond`, unchanged: the radii did not change).
- The spread-out stress test (ticket 44) runs on the new map: ten riders start at the ten places on the roads that are furthest
  apart and can be ridden for a kilometre. Host tick 4.6 to 4.9 ms on average (the old guard was 1.0 ms; it measured 1.0 to 4 ms
  on the drawn map as the game grew, so the guard is now 15 ms; inside the whole suite it measured 7.6 to 11.9 ms), streaming 0.09 to 0.12 ms a tick, 45 to 119 tile loads on the clients,
  longest client load 38 to 83 ms, no rider ever waited for ground, largest client correction 0 m, upload about 2.4 KB/s a client.
  All ten riders rode 949 to 955 m of the 960 m possible (they start on ground the bake made walkable). The test takes about 11 minutes: a world tick costs about 8 ms with ten players (see ticket 126).

Not measured: a standalone build; a slow disk; load times of the 651 MB from a cold cache.
