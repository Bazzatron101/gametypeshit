# 66: Armoured boar (shielded brute)

**What to build:** A slow, tough enemy whose armoured front blocks hits. Players flank it or break its guard with heavy attacks. The second Beast enemy. Split from ticket 62.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** done (play-test moved to ticket 165)

- [x] A "guard" on the enemy definition: the arc it blocks from the front, how much damage it blocks, and how much heavy damage breaks the guard (and for how long), all data
- [x] Hits into its front are blocked (shown clearly, for example a spark and "Blocked"); hits from the side or back land in full
- [x] Heavy attacks wear down the guard; a broken guard leaves it open for a few seconds
- [x] It charges or gores with a long, readable windup
- [x] The Armoured Boar enemy asset, in the Beasts race, with a placeholder look labelled "AI"
- [x] Party scaling, snapshots and co-op work; bot teammates try to get behind it
- [x] Tests cover blocking from the front, landing from behind, the guard breaking, and snapshots

## Comments

**2026-11-17 (developer, recorded by agent):** From ticket 81's triage: hunters are now Australian animal-folk, so gate creatures should read clearly as monsters (for example dire, corrupted or crystal-grown), not ordinary animals.

**2026-11-17 (agent):** Built.
- **Data:** `EnemyDefinition.Guard` (`GuardDefinition`) holds the guarded arc, the block percentage, the heavy damage that breaks it, how long it stays broken, and the turn rate. `EnemyDefinitionAsset` has a Guard section.
- **Blocking** (the one enemy-damage path, `DamageEnemy`):
  - A hit coming from inside the guarded arc has its block percentage stopped. "Where it comes from" is the attacker's position, a summon's position, or a bolt's position.
  - From the side or back, or while the guard is broken, a hit lands in full.
  - Only heavy-attack swings wear the guard. Light hits, skills and bolts are blocked but do not wear it. The heavy hit that breaks it lands in full and opens the boar for the broken time.
  - `DamageDealt` carries `Blocked` and `BrokeGuard`, and a fully blocked hit is still announced, so "Blocked" shows.
- **Its own fight:** a plain melee brute that turns slowly towards its target (as bosses do). It starts its gore only on someone in its front arc, holds that facing through the long windup, and the gore misses anyone who got round it.
- **On screen:** a placeholder armour plate across its front sparks on a block and is gone while the guard is broken. Damage numbers say "Blocked" (grey, with what got through) or "Guard broken! N" (large and orange).
- **Co-op and bots:** snapshots carry the guard numbers, its wear and when it is whole again. Companions other than the tank flank a guarded enemy while its guard holds; the tank keeps its attention.
- **Content:** the Armoured Boar asset (Beasts, labelled AI) has 140 health, 24 damage, a 1.2 s windup and 70 XP. Its guard is 140 degrees, blocks 80%, breaks at 60 heavy damage, stays broken 4 s, and it turns 90 degrees a second. It is in the content list for the arena; gates come in ticket 69.

**Evidence:**
- **Tests:** 9 new `BoarTest` tests: blocking from the front, landing from behind, the slow turn, heavies breaking the guard (then open, then whole again), light hits not wearing it, the gore's windup and hit, getting round the gore, snapshots of a worn guard through to the break, and the content check. The codec test covers the two new flags.
- **EditMode:** 937 of 937 pass. **PlayMode:** 45 of 45 pass.

Not covered:
- The guard's break damage is not scaled for party size; health is.
- The netcode test bot (`BotBrain`) still just walks at its nearest enemy.
- Nobody has seen the plate or the "Blocked" numbers in the editor.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 165.
