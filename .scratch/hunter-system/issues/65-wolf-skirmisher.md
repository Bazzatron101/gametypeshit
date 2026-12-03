# 65: Wolf (fast skirmisher)

**What to build:** A fast enemy that darts in, bites, and backs off before the player can answer, and hunts in packs. The first Beast enemy. Split from ticket 62.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** done (play-test moved to ticket 165)

- [x] A "skirmisher" behaviour on the enemy definition: lunge distance and speed, how far it backs off, how long it circles before the next lunge, all data
- [x] The lunge is telegraphed (a crouch or glow before it springs) so a player can dodge it
- [x] Wolves spread around their target rather than all lunging from the same side
- [x] The Wolf enemy asset, in the Beasts race, with a placeholder look labelled "AI"
- [x] Party scaling, snapshots and co-op work; bot teammates can fight it
- [x] Tests cover the lunge, the back-off, the dodge, and snapshots mid-lunge

## Comments

**2026-11-17 (developer, recorded by agent):** From ticket 81's triage: hunters are now Australian animal-folk, so gate creatures should read clearly as monsters (for example dire, corrupted or crystal-grown), not ordinary animals.

**2026-11-17 (agent):** Built.
- **Data:** `EnemyDefinition.Skirmisher` (`SkirmisherDefinition`) holds circle distance, lunge distance, lunge speed, back-off distance and circle seconds. The bite's damage, reach (attack range) and the crouch (windup) are the enemy's usual attack fields. `EnemyDefinitionAsset` has a Skirmisher section.
- **Behaviour** (`SimulationWorld.Skirmishers.cs`):
  - A pack spreads evenly round its target. Each wolf takes its own place, in id order, starting from where the first wolf stands.
  - A wolf waits until it is at its place in the circle and ready, then crouches, aimed at where its target stands. It holds still for the windup, then lunges along that line at lunge speed.
  - It bites the first player within its bite reach, once per lunge. A dodging player it passes (`AttackDodged`, and a perfect dodge counters).
  - Then it backs straight off for the back-off distance and circles for circle seconds before it can crouch again. Walls stop the lunge and the back-off.
  - The bite is party-scaled.
- **Telegraph:** the body glows during the crouch as before, and now also squats low and wide.
- **Look:** the Beasts race's low, long, brown body.
- **Co-op and bots:** snapshots carry the skirmisher numbers and the lunge and back-off state. `HitArrivesAtTick` now also covers lunges, so bots and companions time their dodge for the bite.
- **Content:** the asset is the **Dire Wolf**, following the note that gate creatures should read as monsters (40 health, 10 damage, 30 XP, Beasts, labelled AI). It is in the content list, so the arena can spawn it. Gates come in ticket 69.

**Evidence:**
- **Tests:** 8 new `WolfTest` tests: crouch, lunge and bite with the timing bots expect, backing off then circling for 1.5 s, sidestep, dodge, the pack springing from sides at least 60 degrees apart, snapshots mid-lunge and while backing off, and the content check.
- **EditMode:** 930 of 930 pass. **PlayMode:** 45 of 45 pass.

Not verified: nobody has watched a pack in the editor. No test covers a wolf and a summon (wolves go for hunters only), or companions fighting wolves; they use the same dodge timing as other enemies.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 165.
