# 68: Elite enemies

**What to build:** Now and then a tougher, named version of an ordinary enemy turns up (for example "Grimfang, Pack Leader" for a wolf). Spec story 26 asks for a few smart enemies "with elites and bosses". Split from ticket 62.

**Blocked by:** 63: Enemy races as data, and at least one of 64-67

**Status:** ready-for-human (in the test arena, press F1 and spawn each elite next to an ordinary one: check it is bigger, stands in a pulsing coloured ring and has its name over its head, hits harder and drops loot. Then run Thornwood Hollow a few times: some runs should meet Bonecruncher or Snagtooth (15% per goblin or hobgoblin spawn), never more than one per run)

- [x] An elite is data: which enemy it is based on, a name, and multipliers (health, damage, size), plus extra XP and loot
- [x] Gates say how likely an elite is and how many can appear
- [x] Elites look different (bigger, a coloured outline or aura) and show their name on the nameplate
- [x] Party scaling, snapshots and co-op work
- [x] Tests cover elite stats, spawn odds and snapshots

## Comments

**2026-11-18 (agent):** Built.
- **Data:** an `EliteDefinition` names the enemy it is based on, its name, health, damage and size percentages, bonus XP, a loot list and an aura colour. `EliteDefinition.Enemy` builds the elite's enemy once: the base's behaviour and race with the elite's numbers. `EnemyDefinition.Elite` says which elite an enemy is. Authored as `EliteDefinitionAsset`, listed in GameContent under `elites`.
- **Content** (in `Assets/Data/Enemies/Elites/`, all labelled AI):
  - Grimfang, Pack Leader (Dire Wolf): 300% health, 150% damage, 140% size, +60 XP.
  - Bonecruncher, Warren Brute (Hobgoblin): 250%, 140%, 135%, +70 XP.
  - Snagtooth the Sly (Goblin): 300%, 150%, 150%, +40 XP.
  - Each drops two Ironwall pieces or the Wayfarer's Hat, from Thornwood Hollow's pool.
- **Gates:** a gate lists its possible elites, an elite chance (0-100%) and a most per attempt. When a room fills, each non-boss spawn with an elite version rolls the chance until the limit is reached. The roll is a fixed hash of the tick, room, spawn and attempt. A room that starts over (wipe or restart) gives its elites back.
  - Thornwood Hollow has Bonecruncher and Snagtooth at 15%, at most 1.
  - Goblin Warren has none. Ticket 64 found the warren's companion test sensitive to extra XP before the boss, and gate placement belongs to ticket 69.
- **Loot and XP:** XP is the base's plus the bonus, to everyone, through the usual path. On defeat, each player present draws one item from the elite's loot list, by the clear-reward rules (no repeats until owned, then a duplicate to sell). The draw reuses the clear reward's code.
  - `GateRewardGranted.Source` names the elite (null for the clear). The codec carries it, and the HUD says "Elite's spoils: ...".
  - Elite drops are indexed for selling, and their gear must be in the gear list.
- **Look:** `EnemyView` grows an elite's body from the feet up by its size and puts a pulsing ring in its aura colour round its feet, made from primitives. `Nameplates` now also draws each standing elite's name over its head in its aura colour; ordinary enemies show none. The arena panel has a button per elite.
- **Party scaling, snapshots, co-op:** an elite is an ordinary enemy to scaling, so the tier's health and damage stack on the elite's. Snapshots write the elite id with its enemy definition and each room's elite count. A snapshot naming an elite the world lacks is refused. Guests see elites through snapshots like any enemy.
- **Checks:** the simulation refuses an elite with no id or name, a missing or boss base, a multiplier below 100%, negative XP, a repeated id, and a gate with a chance outside 0-100, a negative limit, or an elite not in the game's list.

**Evidence:**
- **Tests:** 12 new `EliteTest` tests: stats, harder hits and party scaling, bonus XP and loot for everyone, an ordinary enemy dropping nothing, certain chance up to the limit, no chance, odds (25% gives 70-130 of 400 spawns), the same roll on every machine, a wipe giving elites back, snapshots (elite and count carried, bytes equal), an unknown elite refused, the event's source in the codec, and bad content refused.
  - 2 new `ContentValidationTest` tests: every elite is listed, based on a listed enemy, labelled AI, loads, and its drops sell; Thornwood Hollow's elite settings.
  - A new PlayMode `ArenaTest`: an elite is 140% of its wolf, has its aura, and only it has a nameplate.
- **EditMode:** 958 of 958 pass. **PlayMode:** 46 of 46 pass. These runs included the uncommitted ticket 92 and 93 changes from other sessions.

Not verified: nobody has seen the aura, the size or the nameplates in the editor, or played Thornwood Hollow with an elite. The elite assets were written by hand, not by the scene builder. Elites keep their base's guard break damage and attack reach; only health, damage, height and XP change.
