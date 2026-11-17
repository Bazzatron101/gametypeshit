# 67: Goblin shaman (healer/buffer)

**What to build:** An enemy that stays back and heals or strengthens nearby allies, so players learn to kill it first. Split from ticket 62.

**Blocked by:** 63: Enemy races as data, with weaknesses

**Status:** ready-for-human (in the test arena, spawn a Goblin Shaman with a few Goblins: hurt one and watch the green cast and "+N" heal, interrupt a cast by hitting it, and see an unhurt goblin pulse red when strengthened)

- [x] A "support" behaviour on the enemy definition: heal amount, buff (for example more damage or speed), range, cast time and cooldown, all data
- [x] The shaman keeps back from players and casts on the most hurt ally in range (or buffs one if none are hurt)
- [x] The cast is telegraphed and can be interrupted by hitting the shaman during it
- [x] Healed and buffed enemies show it clearly (a heal number, a glow while buffed)
- [x] The Goblin Shaman enemy asset, in the Goblins race, with a placeholder look labelled "AI"
- [x] Party scaling, snapshots and co-op work; bot teammates go for shamans first
- [x] Tests cover healing, buffing, interrupting, and snapshots mid-cast

## Comments

**2026-11-17 (agent):** Built.
- **Data:** `EnemyDefinition.Support` (`SupportDefinition`) holds keep distance, cast range, cast seconds, cooldown, heal percent, buff damage percent, buff speed percent and buff seconds. `EnemyDefinitionAsset` has a Support section. The heal is a percentage of the ally's maximum health, so it grows with party scaling without its own rule.
- **Behaviour** (`SimulationWorld.Support.cs`):
  - It backs away from any hunter within its keep distance. Otherwise it drifts towards its allies.
  - When ready, it casts on the most hurt ally within cast range. If nobody is hurt, it casts on the nearest ally that is not strengthened yet. `EnemyCastStarted` announces the cast and when it lands.
  - When the cast lands, a hurt ally is healed (`EnemyHealed`) and a whole one is strengthened (`EnemyBuffed`).
  - Any hit on the shaman mid-cast interrupts it. `DamageDealt.InterruptedCast` says so, and it can try again after half its cooldown.
- **Strength:** a strengthened ally does more damage and moves faster. Every enemy's damage and speed now goes through `HitPercent` and `SpeedOf`, so this reaches melee, archers, wolves, boars and bosses alike.
- **On screen:** the shaman glows green while casting. A strengthened enemy pulses red. Heals show as green "+N" numbers, and an interrupting hit says "Interrupted! N".
- **Co-op and bots:** snapshots carry the support numbers, the cast target, and each enemy's strength and how long it lasts. Companions rank shamans above everything else they hunt (the tank still keeps the boss).
- **Content:** the Goblin Shaman asset (Goblins, labelled AI) has 30 health, 40 XP, a 1.2 s cast every 4 s within 8 m, heals 25%, and strengthens by +30% damage and +25% speed for 6 s. It is in the content list for the arena, but not in a gate.

**Evidence:**
- **Tests:** 7 new `ShamanTest` tests: healing the most hurt by a share of its health, strengthening for harder hits, strengthening for faster movement, interrupting, keeping back, a mid-cast snapshot carried through a heal and a buff, and the content check. The codec test covers the three new events and the interrupt flag.
- **EditMode:** 944 of 944 pass. **PlayMode:** 45 of 45 pass. These runs included the tank session's uncommitted `CompanionBrain.cs` changes (ticket 92).

Not covered: nobody has seen the glows or numbers in the editor; no test covers companions choosing shamans; and nothing places shamans in a gate yet.
