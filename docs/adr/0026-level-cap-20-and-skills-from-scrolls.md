# 0026: The level cap is 20, and skills are learned from scrolls

**Status:** Accepted (2026-11-19)

## Context

The spec set a main-game cap of 95 (100 with the S story), with level bands per rank (E 1 to 15, D 16 to 35,
and so on). Skills are learned by level: each skill asset has an `UnlockLevel`, and every class starts
with its level-1 skills. Ticket 109 already took rank promotions away from levels: the world is promoted
only by clearing a rank-up quest.

The developer (2026-11-19):
- "the max level will be 20 like dnd as this will keep the tuning of the enemies easy and it wont be hard
  to calculate a fair difficulty for the players to go against"
- Skills ("spells") come from scrolls in the loot pools of gates and quests. Most scrolls are locked to
  some classes, and quests give class-specific rewards so players are not left waiting on luck.

The developer chose:
- reading a scroll **learns the skill for good** and uses the scroll up;
- **no starter skills**: a new character has only its weapon's attacks (ADR 0018) until its first scroll;
- **about four levels per rank:** E 1 to 4, D 5 to 8, C 9 to 12, B 13 to 16, A 17 to 19, S 20;
- a locked scroll lists **the classes** that can learn it (one or several); an unlocked scroll lists none
  and anyone can learn it.

## Decision

- **The level cap is 20.** It stays a configuration value (`ProgressionAsset.levelCap`), so the S story or
  DLC can still raise it. The XP curve, free stat points per level and class bonuses are retuned for 20
  levels, so a level-20 hunter ends about as strong as a level-95 one was meant to.
- **Each rank covers a band of levels:** E 1 to 4, D 5 to 8, C 9 to 12, B 13 to 16, A 17 to 19, S 20. The
  bands no longer promote (ticket 109); they say which levels a rank's gates and enemies are tuned for.
  Every gate has one level, and its enemies are tuned to a party of that level, so a fair fight is one
  number to work out.
- **Skills are learned from scrolls, not levels.** A scroll is loot (a `LootDefinition`, like gear and
  modifiers) that names one skill and, if locked, the classes that can learn it. Reading it out of a gate
  teaches the skill for good. A hunter cannot read a scroll locked to other classes, or one whose skill
  they already know: those are duplicates and sell at stores (ADR 0016).
- **No skill is learned by level.** `SkillDefinition.UnlockLevel` goes. A new character knows no skills and
  fights with its weapon's attacks. Specialty skills (ADR 0022) are still only for hunters with that
  specialty; their scrolls are locked to the class.
- **Where scrolls come from:** gates' drop lists (by the gate's rank), and quest rewards. A quest's reward
  can be class-specific: each hunter who clears it gets the scroll for their own class.

## Consequences

- The spec's level bands and cap of 95 are replaced. Story 28 ("new skills as I level") becomes new
  skills as I find and earn scrolls; levels still bring stats.
- Every skill asset's unlock level is dropped, and charge unlock levels are remapped onto 1 to 20.
- Characters saved at a level above 20 load at 20. Skills a character already knows stay known.
- The content check that every class has starter skills goes. A new content check holds every non-weapon
  skill to having at least one scroll somewhere (a drop list or a quest reward), so no skill is unreachable.
- Early gates get harder for a hunter with no skills, so E-rank gates need to drop scrolls often, or the
  first quest needs to give one.

## Update (2026-11-22, developer's answers for tickets 112–116)

- **Old saves above level 20** load at 20 with their stat points refunded to spend again.
- **Scroll locks** list classes and/or specialties; a hunter reads a scroll if either matches.
- **Scrolls can be read anywhere,** inside gates too.
- **A scroll can be handed to a party member** who can read it. This is a narrow exception to the spec's non-goal "trading between players": scrolls only, within a party, no market.
- **Drops:** each gate's drop list is fixed (no leaning to the party's classes); about one scroll per player every three clears. The guild shows a gate's full reward list after five clears (ticket 143).
- **Quest scrolls** are picked by the developer, quest by quest and class by class, and given once per character.
- **Fair difficulty:** a party at a gate's level clears it with a real risk of a death or two; two levels above, it coasts.
