# World tick cost (ticket 148)

Ten riders on Sicily, host and nine clients in one process over a simulated network (100 ms each way), 600 ticks timed after
120 to settle. The first three riders circle the three gates that have gate content (their monsters leak round them); the other
seven circle the named places furthest from those and each other. Measured by `WorldTickCostTest`, which times each part of
`SimulationWorld.Step` through `SimulationWorld.StepObserver` (the simulation reads no clock):

```powershell
$env:HUNTER_MEASURE = '1'; powershell -ExecutionPolicy Bypass -File scripts/test.ps1 -Filter WorldTickCostTest
```

It writes `TestResults/world-tick-cost.md`. Taken 2026-11-26 on the developer's PC, at commit `05c5b3c` with the
working tree's uncommitted Sicily road work (tickets 123 and 124) present; the Continent's baked tiles as ticket 126 left them.

## Before and after

| | Before | After |
|---|---|---|
| Host tick (step, snapshots, the rest) | 4.42 to 4.52 ms | 0.79 to 0.85 ms |
| of which the world step | 2.27 to 2.31 ms | 0.26 ms |
| of which snapshots and the rest | 2.15 to 2.20 ms | 0.53 to 0.59 ms |
| A client tick (4.7 steps: its own and the replays) | 0.74 ms | 0.14 to 0.15 ms |
| A client's step | 0.122 ms | 0.016 ms |

Host step, part by part (ms a step):

| Part | Before | After |
|---|---|---|
| ground (settling everyone on it) | 1.418 | 0.039 |
| enemies | 0.762 | 0.190 |
| leaks | 0.054 | 0.007 |
| everything else together | 0.034 | 0.028 |

## What it was

- **Bridge decks.** A ground lookup on any tile near a bridge looked at every bridge on the map, and at each of its segments
  when the point fell inside that bridge's box. Most of the map near a river is near a bridge, and a long winding bridge's box
  is large. One `HeightAt` plus `KindAt` cost 27 µs at the riders' and monsters' places against 0.44 µs without bridges, and a
  monster's way-finding asks hundreds of them. Now `TiledGround` keeps, per tile, each bridge's segments that can reach that
  tile, and a lookup looks at those alone: 0.73 µs. The answer is the same (`BridgeDeckTest.LookingOnlyAtTheSegmentsNearATile...`
  compares it with asking every bridge at 85,000 places).
- **The map's fog in every snapshot.** Sicily's fog is 656 × 500 cells of 32 m, 41 KB of bits: 41,063 of a client snapshot's
  42,011 bytes. The host captured it, XORed it against the last and compressed it for each client every 3 ticks (0.05 ms
  to capture and 0.26 ms to compress, each time). Now a snapshot carries the fog only when it has changed since that client was
  last sent it, and then at most once a second (`HostSession.MapFogEveryTicks`, 60); the rest leave it out (948 bytes, 0.023 ms
  to capture, 0.029 ms to compress) and the guest keeps its own fog, which it also uncovers itself as it predicts. A welcome
  always carries it.
- **Leaks** built a list of each gate's monsters and its monster kinds for every gate site every tick; they now reuse one list
  and work each gate's kinds out once.

## What is left

- Enemies cost about 0.02 ms each on the host, mostly way-finding round blocked ground (`GroundPath`); fine at today's counts.
- The rest of the host tick (0.55 ms) is snapshots for nine clients and receiving commands.
- `SpreadOutStressTest`'s host-tick guard is 3 ms again (it was 15 ms). The stress test could not be run for this: with the
  uncommitted road work in the tree, it finds fewer than ten rideable places on the roads and is skipped.
