# 113: Skills come from scrolls

**What to build:** Skills ("spells") are no longer learned by level. They are learned by reading a scroll, a new kind of loot. From the developer, 2026-11-19: players get spells from scrolls "in the loot pool for the dungeons or quests and most of the scrolls will be locked so they can only be used for some classes". ADR 0026.

**Blocked by:** none (112 can land in either order)

**Status:** ready-for-agent

- [ ] A scroll is loot (a `LootDefinition`, like gear and modifiers) that names one skill and a list of classes that can read it; an empty list means any class
- [ ] Reading a scroll learns its skill for good and uses the scroll up; it is a player command, so guests read like the host
- [ ] A scroll locked to other classes, or for a skill the hunter already knows, cannot be read: it is a duplicate and sells at stores (ADR 0016)
- [ ] `SkillDefinition.UnlockLevel` goes, and nothing is learned by level any more
- [ ] No starter skills: a new character knows no skills and fights with its weapon's attacks (ADR 0018) until its first scroll
- [ ] Specialty skills (ADR 0022): their scrolls are locked to the class, and only a hunter with that specialty can read them; picking a specialty no longer teaches its skills
- [ ] A learned skill goes into the first empty bar slot; the bag shows scrolls with who can read them
- [ ] Characters keep the skills they already know; the character save format adds the learned skills (by id) and the scrolls held
- [ ] A scroll asset for every non-weapon skill, made by the builder (placeholder icons labelled "AI")
- [ ] Content checks: the starter-skills check goes; every scroll names a skill and classes that exist; every non-weapon skill has at least one scroll in a drop list or a quest reward (once 114 and 115 land)
- [ ] Tests: learning by reading, refusing a locked scroll, refusing a known skill, a new character with no skills, old saves keeping their skills

## Notes

**To settle in triage:**
- **Who can read a specialty scroll:** locked to the class, with only that specialty able to read it (suggested), or does a scroll list specialties too?
- **Where to read:** only out of a gate (like picking a specialty), or anywhere?
- **Co-op:** each player's own loot (as gear today), or can a hunter hand a scroll to a friend of the right class?
