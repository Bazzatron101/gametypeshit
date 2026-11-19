# 121: The awake timer and fatigue

**What to build:** A timer of how long the party has been awake in the gate. Pushing on past the stairs without camping keeps it running, and past a limit hunters are fatigued, a worse penalty than a poor camp. From the developer, 2026-11-19: "add a timer so if they spend a exceeding amount of time awake they will get a worse debuff as it will be the same day and theyre clearing 2 floors". ADR 0027.

**Blocked by:** 120: Camping at the stairs

**Status:** ready-for-agent

- [ ] The awake timer starts at the gate's entrance and resets at every camp; it counts only time inside the gate
- [ ] Past the limit (a configuration value, about one floor's worth of play), every hunter is **fatigued**: a penalty worse than a poor camp's (for example 30% less damage and slower dodge recovery), shown on the HUD
- [ ] Fatigue lasts until the next camp; a camp clears it even when it is a poor one
- [ ] The HUD shows the timer as it nears the limit, and the camp screen shows it when choosing to push on
- [ ] In co-op the timer is the party's, and a joiner takes the party's time
- [ ] Snapshots carry the timer; tests cover reaching the limit, a camp clearing it, and pushing on keeping it running

## Notes

**To settle in triage:**
- **The limit:** a fixed time (suggested: 20 minutes), or a count of floors without camping (a second floor in a row is always fatigued)?
- **Does it grow worse** the longer they stay awake, or one step only? (Suggested: one step for now.)
