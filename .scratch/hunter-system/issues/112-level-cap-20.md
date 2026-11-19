# 112: The level cap is 20

**What to build:** Bring the level cap down from 95 to 20, like D&D. From the developer, 2026-11-19: "the max level will be 20 like dnd as this will keep the tuning of the enemies easy and it wont be hard to calculate a fair difficulty for the players to go against". ADR 0026.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] `Progression.asset`'s level cap is 20, and its XP curve has 19 entries; the cap is still a configuration value
- [ ] Rank bands (`ranks[].firstLevel`): E 1, D 5, C 9, B 13, A 17, S 20. They no longer promote anything (ticket 109) but say which levels each rank's gates are tuned for
- [ ] Free stat points per level and the class bonuses are retuned so a level-20 hunter ends about as strong as a level-95 one was meant to (today 3 points a level over 94 levels; about 15 a level over 19)
- [ ] The XP curve is retuned so each rank's band takes about as long to climb as the old band did (E's four levels about as long as the old 1 to 15)
- [ ] Charge unlock levels on skills (`chargeUnlockLevel`) are remapped onto 1 to 20 by rank band (an old level 56 is the start of B, so 13)
- [ ] Characters saved above level 20 load at level 20, with their stat points reset to spend again; bot companions are clamped the same way
- [ ] The HUD's "MAX LEVEL" shows at 20
- [ ] Tests: the progression tests and any that level a hunter past 20 are updated; a new test checks a saved level-60 character loads at 20

## Notes

- Skill unlock levels are dropped by ticket 113, not remapped.
- Gate levels and tuning enemies to one number are ticket 116.

**To settle in triage:**
- **Stat points on old saves:** reset and give the new total to spend again (suggested), or scale the spent points down?
