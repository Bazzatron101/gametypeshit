# 93: Two PlayMode tests that passed and failed between runs

**What to build:** Make `ContinentSceneTest.TheRoadReachesSaltreachOnTheEastCoast` and `GreyboxFightTest.GoblinChasesInAndIsDefeatedByLightAttacks` give the same result every run, without weakening what they check. Both came up while building enemy tickets 63-67, which did not touch either area (the continent one failed on a clean `main`).

**Blocked by:** none

**Status:** done

- [x] Find why each test is unreliable
- [x] Fix each test (the code under test was not at fault)
- [x] Each passes 5 runs in a row, and the full PlayMode suite passes

## Comments

**2026-11-17 (agent):** Found and fixed. Only the two test files changed.

**1. The goblin test picked a random goblin.**
- The test was written in ticket 03, when Greybox had one goblin, 8 m in front of the player. Ticket 06 added two more, at (±4, 0, 10), 10.8 m away.
- The test still found "the" goblin with `FindAnyObjectByType<EnemyView>()`. That returns any of the three, in no set order, so the goblin it checked changed between runs.
- The fight itself is deterministic: the attack is held from tick 0, and the class sword (`sword-slash`, reach 3.2 m) swings every 21 ticks. Logging every swing and hit showed the same ticks on every run:
  - Goblin 1, the 8 m one, always dies at tick 148, 3.05 m from the player. That is **4.95 m** from its start: the failing number.
  - Goblins 2 and 3 always die together at tick 211, having moved **8.1 m**: the passing runs.
- It was not render interpolation. The view and the simulation agreed to the centimetre, because a defeated goblin stops moving.
- The 5 m threshold was right for ticket 03's 2 m light attack. The class weapons (ticket 61) reach 3.2 m, so the 8 m goblin can now be cut down after walking only 4.8 m. The check had only been passing because it was measuring a different goblin.

**Fix.** The test now takes the goblin nearest the player, and asserts that it starts 8 m out. That is the one the message ("it chased in from 8 m") describes. "Chased in" is now checked directly, rather than with a fixed distance that goes stale when weapon reach changes:
- The test reads the swing's reach from the `AttackPerformed` events. That reach must end more than 4 m short of the goblin's start.
- At defeat, the goblin must be within that reach of the player, who never moved.
- Together these mean the goblin walked at least 4.8 m toward the player.

**2. The continent test gave tile streaming one second.**
- The test teleports the player about 7 km east, then waits a fixed `WaitForSeconds(1f)` before asserting that the tile under the player is loaded. The failure ("Expected: True, But was: False") is that `IsLoaded` assert.
- After a teleport, `TileStreamer` asks for every tile within the 600 m load radius at once. Worker threads decode them and build their meshes. Finished tiles are then put in two per frame, in dictionary order, not nearest-first. So the tile under the player can wait behind farther ones.
- On a quiet machine the road's tile (36, 20) took 0.69 s, leaving 0.3 s of margin. During a full suite, an asset import or another Unity process, it can easily take longer.
- `AHunterStandsOnABridgeDeckAboveTheWater` had the same one-second wait. It passes today only because its bridge tile is already loaded near the town, so it got the same fix.

**Fix.** A helper, `TileStreamsIn`, waits until the tile under the player is loaded (giving up after 30 s), then waits 10 more ticks for the player to settle on it. It logs how long the load took. All the original assertions are unchanged. How fast tiles stream is not what these tests check.

**Verified.** The two test classes (4 tests) passed 5 runs in a row. The road tile took 0.55 to 0.72 s each time. The full PlayMode suite then passed: 45 of 45.

**Possible follow-up (not done):** `TileStreamer.ApplyFinished` puts finished tiles in two per frame in `Dictionary` order. After a teleport (fast travel, a gate exit), the tile under the player could show up after farther ones. Applying the finished tiles nearest-first would fix that. It is a gameplay change, so it is left for a ticket of its own.
