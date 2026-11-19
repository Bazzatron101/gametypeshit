# 114: Scrolls in gates' drop lists

**What to build:** Scrolls drop from gates and their bosses. From the developer, 2026-11-19: scrolls are "in the loot pool for the dungeons". ADR 0026.

**Blocked by:** 113: Skills come from scrolls

**Status:** ready-for-agent

- [ ] Each gate's drop list (ticket 61) can hold scrolls, with rarities like gear
- [ ] A gate drops scrolls for skills of its rank: an E gate drops the skills that used to be learned in E's old levels, and so on
- [ ] Most scrolls dropped are locked to classes; unlocked ones (any class) are rarer
- [ ] A scroll for a class nobody in the party plays can still drop, to be sold; Luck raises scroll odds as it does gear's
- [ ] E-rank gates drop scrolls often enough that a new hunter has a skill within their first gate or two
- [ ] Bosses' clear rewards (ADR 0007) that are skills become scrolls
- [ ] Tests: a gate's scroll drops come from its rank; a content check that every gate's drop list holds at least one scroll

## Notes

**To settle in triage:**
- **How often:** how many scrolls an average clear drops, and whether drops lean toward the classes in the party.
