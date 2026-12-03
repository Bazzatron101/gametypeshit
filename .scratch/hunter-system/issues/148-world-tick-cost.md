# 148: Find why a world tick got 30 times slower, and bring it back down

**What to build:** Profile a world tick on the Sicily map, fix the biggest costs, and put the host-tick guard back to a value that catches regressions. Found in a code review on 2026-11-26, from ticket 126's closing comment.

What ticket 126 measured, with ten players:
- A world tick costs about **8 ms** on Sicily, against 1.6 ms on the drawn map and **0.25 ms** at ticket 44. At 60 ticks a second that is about half of the host's frame budget, and every guest pays it too, more than once per snapshot when it replays its own commands.
- The host-tick guard in `SpreadOutStressTest` was raised from 1 ms to **15 ms** so it would pass; it no longer guards much.
- The stress test now takes about 11 minutes (about 2 before), with a 20-minute timeout.
- Ruled out by ticket 126: bridge decks, the stuck rider, deep-sea tiles.

The cost grew before Sicily too (0.25 to 1.6 ms), so it is likely several things added since ticket 44, made worse by the bigger map.

**Read first:** ADR 0004 (prediction replays), ADR 0020 (streaming), `docs/measurements/overworld-streaming.md`. `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 167)

- [x] A repeatable measurement: an EditMode test or editor tool that runs a world with ten players spread over Sicily for a fixed number of ticks and prints the time per step of `SimulationWorld.Step` (operations, players, projectiles, enemies, ground, gates, leaks, map, story...)
- [x] The numbers before and after go in `docs/measurements/` with the commit they were taken at
- [x] The biggest costs are fixed without changing any rule (the full EditMode and PlayMode suites pass unchanged)
- [ ] `Step` makes no per-tick allocations from LINQ or new lists in its hot paths
- [ ] The host-tick guard in `SpreadOutStressTest` goes back down to about twice the new measured cost, and the test's run time is recorded
- [x] A world tick with ten players on Sicily costs under 2 ms on the developer's PC (or the comment says what is left and why)

## Where to look first (suspects, not findings)

- `UpdateLeaks` (`SimulationWorld.Leaks.cs`): for each of about 40 gate sites, every tick, `_config.Gates.FirstOrDefault(...)` and `_enemies.Where(...).ToList()`: a linear search and a new list per site per tick.
- `UpdateMap` (`SimulationWorld.Map.cs`): every reveal tick, every player against every place in `o.Places`.
- `FindGates`: every gate site against every player, every tick.
- `SettleOnGround` and `Ground.Confine`/`Slide` on `TiledGround`, called for every player and enemy every tick.
- `CaptureSnapshot` per guest, and the guest's replay of unacknowledged commands (a slow tick costs a guest several times over).
- LINQ elsewhere in per-tick code: `SimulationWorld.Gate.cs` (19 uses), `Specialties` (13), `Characters` (11).

## Notes

- Use the Unity Profiler in the editor, or a `Stopwatch` around each step in a test; the simulation itself must not read a clock (the measurement wraps it from outside).
- Cache what does not change during a session (gate id to definition, sites by tile) on the world, built once when the config is set.

## Comments

**2026-11-26** (Claude)

*Measured.* `WorldTickCostTest` (EditMode, skipped unless `HUNTER_MEASURE=1`) runs ten riders on Sicily, host and nine clients, and times each part of `Step` through a new `SimulationWorld.StepObserver` (`IStepObserver`; the simulation still reads no clock, and the observer is null in play). It does not use the roads: the first three riders circle the three gates that have content, the rest named places. Numbers are in `docs/measurements/world-tick-cost.md`. Host tick **4.4 to 4.5 ms before, 0.79 to 0.85 ms after**; world step 2.3 to 0.26 ms; a client tick 0.74 to 0.14 ms.

*What it was, and the fixes (no rule changed).*
- **Bridge decks** (1.4 ms of ground and most of the 0.76 ms of enemies). On any tile near a bridge, every height and kind lookup looked at every bridge's segments: 27 µs a lookup against 0.44 µs without bridges, and a monster's way-finding makes hundreds. `TiledGround` now indexes each bridge's segments by the tiles they can reach and looks only at those (`BridgeDeck.HeightAt(x, z, segments)`, `SegmentBounds`): 0.73 µs, the same answer. New test `BridgeDeckTest.LookingOnlyAtTheSegmentsNearATileGivesTheSameDeckAsLookingAtAll` compares it with asking every bridge at about 85,000 points. Ticket 126's comment ruled bridges out because its tile check already skipped most of the map; the cost was where a deck does reach.
- **The map's fog in every snapshot** (most of the 2.2 ms of host snapshots). Sicily's fog is 41 KB of a 42 KB client snapshot, captured and compressed for each client every 3 ticks. `SnapshotInterest.WithoutMapFog()` leaves its bits out (the restoring world keeps its own; the places found still come), and the host sends the fog to a client only when it has changed since that client last had it, at most once a second (`HostSession.MapFogEveryTicks` = 60; `MapFogVersion` on the world, `MapFogSends` on the host). A welcome always carries it. Tests: `MapRevealTest.ASnapshotWithoutTheFogKeepsTheGuestsOwnFogButBringsThePlacesFound`, `TheHostSendsTheFogOnlyWhenItChangesAndAtMostOnceASecond`.
- **Leaks:** no more lists built per gate site per tick (a reused list; each gate's monster kinds worked out once).

*Decided.* A guest's map can now lag the host's by up to a second (plus latency) for places other hunters uncover; its own uncovering still shows at once. I judged that invisible in play; say if not. The measurement starts riders at gates and places instead of on roads, so it works whatever state the roads are in.

*Not done or not clean.*
- **Suites:** EditMode 1302 of 1307 pass, PlayMode 55 of 56. Every failure is in a test your uncommitted Sicily road work changed or depends on, none in code this ticket touched: `ContinentCrossingTest` (three tests whose ticket-126 `Ignore` the working tree removes; the bridge-ramp one reads the source heightmap, not the ground code changed here), `SettlementTradeTest` (two: the source map changed without a rebake), and PlayMode `ContinentSceneTest.TheRoadReachesTaorminaOnTheEastCoast` (new in the working tree). So box 3 stays open until those pass.
- **Allocations:** only the leaks were cleaned up. Other parts of `Step` still use LINQ (`UpdateStory`'s `Any`, parts of the gate code); together they cost about 0.03 ms a step now, so I left them. Box 4 stays open.
- **Stress test:** its host-tick guard is back to 3 ms (from 15), set from this measurement, but I could not run it: with the working tree's roads it finds fewer than ten rideable road spots and is skipped. Its run time is not recorded. Box 5 stays open.
- What is left of the host tick: enemies about 0.02 ms each (way-finding), and 0.55 ms of snapshots and command handling for nine clients.

**2026-12-03** (Claude): with Sicily's roads laid (tickets 123 and 124) both suites pass in full (EditMode 1317 of 1318, the skipped one being the measurement; PlayMode 57 of 57), so the third box is ticked. `SpreadOutStressTest` runs again: host tick 1.07 ms mean, 9.2 ms p99, under the 3 ms guard; the whole EditMode suite with it takes 6 minutes.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167. The allocations box is dropped: what LINQ is left in `Step` costs about 0.03 ms a step. The stress test's run time is recorded in the 2026-12-03 comment.
