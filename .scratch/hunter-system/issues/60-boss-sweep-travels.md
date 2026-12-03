# 60: The Warlord's sweep travels around its arc

**What to build:** Make the Goblin Warlord's sweep move. Today the whole marked arc is hit at once. Instead, the hit should travel around the boss through 180°, from one end of the arc to the other, so a player at the far end sees it coming and can still dodge, jump or move out before it reaches them. From the developer's playtest, 2026-11-17: the boss "felt fun to play but I think we need some sweeping attacks".

**Blocked by:** 18: Boss and clear reward (done)

**Status:** done (play-test moved to ticket 164)

- [x] The sweep covers 180° round the boss, and its hit travels from one end of the arc to the other over time
- [x] A player is hit only when the travelling hit passes where they stand; one at the far end can dodge or step out before it arrives (jumping does not clear it)
- [x] The floor marking shows where the sweep starts, which way it goes, and where the hit is now
- [x] The sweep's speed and arc are data on the boss (`BossDefinition`), not code constants
- [x] It works in co-op (host decides the hits; snapshots carry the sweep's progress) and still hits summons (ticket 57)
- [x] Tests cover the travelling hit, the dodge at the far end, and snapshots mid-sweep

## Notes

The developer: "have the damage point move around the boss in 180 degrees so you can still dodge the move if you're at the end of the arc".

## Comments

**2026-11-17 (developer, recorded by agent):** Decided in triage:
- **Speed:** the hit takes **1 second** to travel the full 180° (starting value, as data on the boss).
- **Direction:** **always the same way** round the boss, so it can be learned. Which way is data on the boss.
- **Jumping does not clear it:** it is a high swing. Only the dodge's invulnerability or getting out of the arc avoids it. (The slam's shockwave stays jumpable.)

**2026-11-17 (agent):** Built.
- **Simulation:** when the windup ends, the sweep's hit sets off from one end of the arc and moves round to the other over `SweepSeconds`, hitting each player and summon once as it passes. Jumping does not clear it; the dodge's invulnerability does. Enrage does not speed the sweep up, so it stays learnable. Code: `ContinueSweep` in `SimulationWorld.Bosses.cs`; geometry on `BossAttackDefinition` in `Boss.cs`.
- **Data:** two new fields on each boss attack: `sweepSeconds` (0 keeps the old hit-all-at-once) and `sweepClockwise`. The Warlord's sweep is now 180°, 1 s, clockwise, both in `GoblinWarlord.asset` and in the scene builder. The Goblin King is unchanged.
- **Co-op:** snapshots carry the sweep's progress, who it has hit, and the two new fields. `EnemyState` gives `IsSweeping`, `SweepProgress` and `HitsAtTick(point)`.
- **Floor marking:** a bright blade with an arrowhead sits at the starting end during the windup, pointing the way it will go. Then it moves round with the hit, and the ground it has passed fills in behind it. The colour is `Greybox_TelegraphEdge`. A scene built before this uses a yellow copy of the fill material.
- **Bots:** bots and companions now time their dodge for when the hit reaches them, not for when it starts.

**Evidence:**
- **Tests:** 8 new `BossTest` tests: the hit travels in order, the state reports timing, stepping out at the far end, dodging at the far end, a dodge timed for the start is spent too early, jumping does not clear it, summons are hit, and a snapshot taken mid-sweep carries on the same.
- **EditMode:** 892 of 894 passed on the full run. The 2 failures were bugs in the new tests, now fixed, and `BossTest` then passed 40 of 40.
- **PlayMode:** 44 of 45 pass. The one failure, `ContinentSceneTest.TheRoadReachesSaltreachOnTheEastCoast`, fails on main without this change too.

Not verified: nobody has looked at the floor marking or fought the Warlord in the editor. The 1 s speed is the triage starting value and may need tuning once it has been played.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 164.
