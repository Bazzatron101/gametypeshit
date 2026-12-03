# 121: The awake timer and fatigue

**What to build:** A timer of how long the party has been awake in the gate. After 20 minutes without camping, hunters are fatigued, a worse penalty than a poor camp. From the developer, 2026-11-19: "add a timer so if they spend a exceeding amount of time awake they will get a worse debuff as it will be the same day and theyre clearing 2 floors".

**Read first:** ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 120: Camping at the stairs

**Status:** done (play-test moved to ticket 166)

## Decided

- The timer starts at the gate's entrance and resets at every camp. It counts simulation ticks inside the gate.
- **The limit is 20 minutes awake** (developer, 2026-11-22), a configuration value.
- **Fatigue is one step** (developer, 2026-11-22): 30% less damage and dodge recovery 50% slower, until the next camp. A poor camp's penalties stack on top.
- A camp clears fatigue even when it is a poor camp.
- The timer belongs to the party; a joiner takes the party's time.

## To build

- [x] Party awake timer in ticks; reset on camp
- [x] Fatigue status at the limit, cleared on camp
- [x] HUD: the timer shows in the last 5 minutes before the limit; a fatigue icon after
- [x] The camp screen shows the timer when voting
- [x] Snapshots carry the timer
- [x] Tests: fatigue at exactly the limit; a camp clears it; pushing on keeps the timer running; a joiner shares it

## Where to work

- `Simulation/SimulationWorld.Gate.cs` (beside ticket 120's camp code), `Game/SystemHud.cs`, `Game/GateHud.cs`

## Comments

**2026-11-22 (agent):** Built. The party's awake timer is GateRun.AwakeTicks (counts ticks in the gate until it is cleared; carried across floors, snapshots and so shared by joiners); AwakeLimitMinutes (20), FatigueDamagePercent (70) and FatigueDodgeRecoveryPercent (150) are on the tuning asset. Fatigue stacks on a poor camp's penalty in ScaledDamage and stretches a dodge's cooldown; any camp, poor ones too, resets the timer; pushing on does not. The HUD shows a countdown in the last 5 minutes and FATIGUED, and the camp screen shows the timer.
- Tests cover the limit, damage, a camp clearing it, pushing on, and a joiner sharing it. The dodge slowdown is not tested, and none of it was seen in play.


**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166.
