# Overworld bake time (ticket 153)

The continent's tiles are not in git (`.gitignore`, ticket 45), so every fresh copy of the project, and every change to the map, needs a
rebuild: **Hunter System > Overworld > Rebuild Continent Scene**, or in batch mode
`-executeMethod HunterSystem.Editor.GreyboxSceneBuilder.BuildContinent`. The bake logs each step's time ("Bake timing").

Measured on the developer's PC (10 physical cores, 12 logical), 2026-12-03, on Sicily with the roads of tickets 123 and 124: 2,072 tiles baked,
3,304 deep sea, 2,362 buildings.

| Step | Before | After |
| --- | --- | --- |
| Planning the towns (buildings, trades, farms, walls, docks) | 3,054 s | 15 s |
| Tiles | 345 s on 12 threads (about 20 minutes on one, worked out from the 35-tile run below) | 307 s on 12 threads |
| The coarse map | 16.5 s | 6.9 s |
| The overworld asset | 2.4 s | 1.7 s |
| **The bake** | **3,418 s** (57 minutes) | **331 s** (5.5 minutes) |
| The whole rebuild (scene, environment, bake) | 58 minutes | 8 minutes |

The "before" column already had the tiles on every core; the bake of tickets 123 and 124 took 3,362 s with them on one.

## What it was

- **Planning the towns** asked "how far is the nearest road?" for every spot a building might stand on, and each answer looked at all
  22,000 of Sicily's road points. It now looks only at the road segments filed under that spot's 32 m square (`SegmentGrid`), and the
  planners only ever ask whether a spot is on a road, within half a metre, or inside the road clearance, so the answers are the same.
- **The tiles** are baked on every core (`OverworldTools.BakeTiles`): each tile's bytes depend on that tile alone. On 35 tiles round
  Trapani one thread took 17.1 s and twelve 3.8 s (4.5 times faster; the PC has 10 physical cores, some of them efficiency cores, and 12 logical).

## Checked

- `BakeTilesTest`: the tiles round Trapani are byte-for-byte the same on one thread and on twelve, and the same as the files the bake
  before this ticket wrote.
- The rebuild after the change wrote an overworld asset byte-for-byte the same as the one before it (every building, road, dock).
