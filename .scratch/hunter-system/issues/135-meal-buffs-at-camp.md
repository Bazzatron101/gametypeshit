# 135: Meal buffs at camp

**What to build:** At camp the party picks one meal from its supply; everyone eats it and gets its stat buff until the next camp. From the developer, 2026-11-19: foods give stat buffs; one meal for the party; the buff lasts until the next camp. ADR 0030.

**Blocked by:** 120: Camping at the stairs; 134: Cooking in town

**Status:** ready-for-agent

- [ ] The camp screen (ticket 120) lists the meals in the party's supply with their buffs and servings, plus "plain food"
- [ ] The party picks one meal; every hunter present eats a serving of it (as their ration) and gets its buff
- [ ] A meal can be picked only if it has a serving for everyone present; otherwise it is shown greyed with the number short
- [ ] The buff lasts through the next floor until the next camp; a new meal replaces it; pushing on keeps it
- [ ] A poor camp's penalties (ticket 120) and fatigue (ticket 121) still apply on top of the buff
- [ ] The HUD shows the party's current meal and its buff
- [ ] Snapshots carry the buff; a joiner mid-floor gets no buff until the next camp
- [ ] Tests: everyone gets the chosen buff; a new camp replaces it; a meal short of servings can't be picked

## Notes

**To settle in triage:**
- **Who picks:** the host (suggested, like the camp itself), or a vote?
- **A meal before the first floor:** can the party eat at the gate's entrance, so the first floor has a buff too? (Suggested: yes, one meal at the entrance, without healing.)
- **Mixing:** if a meal is one serving short, can plain food fill the gap with everyone still buffed? (Suggested: no.)
