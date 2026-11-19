# 129: Ore and special materials in dungeons

**What to build:** Ore and special materials found only inside gates. From the developer, 2026-11-19: "special materials and ore thats inside the dungeons". ADR 0029.

**Blocked by:** 127: Crafting materials

**Status:** ready-for-agent

- [ ] Ore veins stand in gate rooms (a room feature, ticket 76); press E to mine; the ore is by the gate's rank
- [ ] Enemies drop their race's special materials; elites and bosses drop more and rarer ones
- [ ] Each gate's drop list (ticket 61) can hold materials
- [ ] Materials are personal loot, like gear: each player gets their own
- [ ] Mining is a player command; a vein is mined once per run per player
- [ ] Tests: a vein gives its ore once per run; a race's enemies drop its materials

## Notes

**To settle in triage:** do veins refill when the gate is run again (suggested: yes, every run)?
