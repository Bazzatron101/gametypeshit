# 64: Goblin archer (ranged enemy)

**What to build:** The first enemy that fights from range. The goblin archer keeps its distance from its target, backs away if a player gets close, and fires a telegraphed shot the player can dodge, jump or step out of. Split from ticket 62.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** done (play-test moved to ticket 165)

- [x] A "ranged" behaviour on the enemy definition: preferred distance, shot speed, damage, windup, cooldown, all data
- [x] The archer keeps to its preferred distance and backs off when a player closes in
- [x] The shot is telegraphed (windup glow plus a line or marker toward its target) and travels as a projectile, reusing the player projectile code where it fits
- [x] A dodge, jump or sidestep avoids it; the shot can hit summons (ticket 57)
- [x] The Goblin Archer enemy asset, in the Goblins race, with a placeholder look labelled "AI"
- [x] Party scaling (ticket 27), snapshots and co-op (host decides hits; snapshots carry shots in flight) all work
- [x] Bot teammates go after archers rather than ignore them
- [x] Tests cover keeping distance, the shot hitting, the shot being dodged, and snapshots mid-shot

## Comments

**2026-11-17 (agent):** Built.
- **Data:** `EnemyDefinition.Ranged` (`RangedAttackDefinition`) holds preferred distance, retreat distance, shot speed, shot range, shot radius and jump clearance. Damage, windup, cooldown and shooting range are the enemy's usual attack fields. `EnemyDefinitionAsset` has a Ranged section.
- **Behaviour** (`SimulationWorld.Archers.cs`): it walks in to its preferred distance and no closer. When it is ready and its target is in range, it draws, aiming at where the target stands. While reloading, it backs away from anyone closer than its retreat distance; a wall stops it.
  - One change from the ticket's wording: it shoots whenever it is ready, even up close. If it only backed away, a melee player chasing it would never be shot.
- **The shot:** a separate enemy shot, not the player projectile code, which is tied to player skills. It flies from the tick after it is loosed, stops at walls, and hits the first player or summon in its way.
  - A player high enough in a jump lets it pass under (`AttackJumped`).
  - A dodging player lets it through (`AttackDodged`, and a perfect dodge counters).
  - Damage is party-scaled when it is loosed.
- **Telegraph:** the body glows during the windup as before, and a line on the floor shows the shot's path while it draws. Shots in flight are drawn as red darts. A ranged enemy has a placeholder bow.
- **Co-op:** the host decides hits. Snapshots carry the ranged numbers and shots in flight. Shots are cleared when a gate starts, restarts or ends.
- **Bots:** they time their dodge for when the shot arrives (`SimulationWorld.HitArrivesAtTick`). Companions rank archers higher as targets, apart from the tank, which keeps the boss.
- **Content:** the Goblin Archer asset (Goblins race, 24 health, 12 damage, 35 XP) is labelled AI and in the content list, so the test arena can spawn it. It is not in any gate yet: see below.

**Evidence:**
- **Tests:** 12 new `ArcherTest` tests: the distance it keeps, backing off, a point-blank shot, the telegraph, flight and hit, sidestep, dodge and jump, summons, a mid-flight snapshot, the definition in snapshots, walls, and the content check.
- **EditMode:** 920 of 920 pass.
- **PlayMode:** 45 of 45 pass.

**Not placed in the Goblin Warren, and why:** I first put one archer in the Great Hall. That made `CompanionTest.TeammatesPlayTheirRoles` fail: the tank was nearest the boss 183 of 432 ticks, against a bar of over half.
- Probing 8 seeds: with the archer, the tank held the boss over half the time in 1 of 8 runs. Without it, 5 of 8. With the archer giving 0 XP, 6 of 8. The archer was always dead before the boss.
- So the cause is the archer's 35 XP shifting the party's levels going into the boss, not anything the archer does. That points to the companion tank holding the boss less well with a bit more XP, which is a separate weakness.
- Where archers go is left for a decision, along with that tank finding.

Not verified: nobody has seen the aim line, the darts or the bow in the editor, and no test covers bots choosing archers.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 165.
