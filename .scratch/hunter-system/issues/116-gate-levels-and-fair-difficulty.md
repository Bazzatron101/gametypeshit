# 116: Every gate has a level

**What to build:** Each gate is tuned to one level in its rank's band, so a fair difficulty is one number to work out. From the developer, 2026-11-19: a cap of 20 "will keep the tuning of the enemies easy and it wont be hard to calculate a fair difficulty for the players to go against". ADR 0026.

**Blocked by:** 112: The level cap is 20

**Status:** ready-for-agent

- [ ] Each gate has a level (`GateDefinition.Level`) within its rank's band (E 1 to 4, D 5 to 8, C 9 to 12, B 13 to 16, A 17 to 19, S 20)
- [ ] Enemies' and bosses' health and damage come from a per-level table in configuration, times each enemy's own multiplier, so retuning one level retunes every gate at it
- [ ] The gate board shows each gate's level next to its rank
- [ ] Party-size scaling (ADR 0010) stays on top; power is still never scaled down for over-levelled hunters
- [ ] Content check: every gate's level is inside its rank's band
- [ ] Tests: an enemy's health at two gate levels follows the table

## Notes

**To settle in triage:**
- **What "fair" means:** suggested, a party at the gate's level clears it with real risk of a death or two, and two levels over it coasts.
