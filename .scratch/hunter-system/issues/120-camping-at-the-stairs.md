# 120: Camping at the stairs

**What to build:** At the stairs between floors, the party chooses to camp or push on. Camping spends shared food and wears camping gear to heal and refill mana. Too little food or worn gear makes a poor camp, with a warning first. From the developer, 2026-11-19: "if they dont have enough food or their camping equipment is not in good shape they will get negative effects like reduced damage or they wont heal to full ... (we will give the player a warning about the negative effects if they chose to camp with bad equipment or not enough food)". ADR 0027.

**Blocked by:** 117: Gates have floors; 118: Mana; 119: Food and camping gear

**Status:** ready-for-agent

- [ ] At the stairs the party is offered **Camp** or **Push on**
- [ ] A camp needs one ration per hunter present from the shared supply, and the best camping gear in the party
- [ ] **A good camp** (enough food, gear above a condition threshold): everyone heals to full, refills mana, and the awake timer (ticket 121) resets
- [ ] **A poor camp:** short of food, hunters heal and refill only part way (in proportion to the rations there were); with worn gear, everyone carries a penalty (for example 15% less damage) through the next floor. Both can happen at once
- [ ] **The warning:** before a poor camp, the camp screen says what is short and the penalties it will bring; the party can still camp or push on
- [ ] A camp plays a short rest (fade, campfire) and then the party goes down
- [ ] Penalties and how much a camp restores are configuration values
- [ ] Snapshots carry the penalties; guests see the camp screen and the warning
- [ ] Tests: a good camp restores fully and resets the timer; short food restores part way; worn gear gives the penalty; pushing on spends nothing

## Notes

**To settle in triage:**
- **Who decides:** the host (suggested, as with the gate board), or a party vote?
- **Penalty sizes:** suggested first pass: worn gear (below 30%), 15% less damage; no gear at all, 30% less damage and half healing.
