# 121: The awake timer and fatigue

**What to build:** A timer of how long the party has been awake in the gate. After 20 minutes without camping, hunters are fatigued, a worse penalty than a poor camp. From the developer, 2026-11-19: "add a timer so if they spend a exceeding amount of time awake they will get a worse debuff as it will be the same day and theyre clearing 2 floors".

**Read first:** ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 120: Camping at the stairs

**Status:** ready-for-agent

## Decided

- The timer starts at the gate's entrance and resets at every camp. It counts simulation ticks inside the gate.
- **The limit is 20 minutes awake** (developer, 2026-11-22), a configuration value.
- **Fatigue is one step** (developer, 2026-11-22): 30% less damage and dodge recovery 50% slower, until the next camp. A poor camp's penalties stack on top.
- A camp clears fatigue even when it is a poor camp.
- The timer belongs to the party; a joiner takes the party's time.

## To build

- [ ] Party awake timer in ticks; reset on camp
- [ ] Fatigue status at the limit, cleared on camp
- [ ] HUD: the timer shows in the last 5 minutes before the limit; a fatigue icon after
- [ ] The camp screen shows the timer when voting
- [ ] Snapshots carry the timer
- [ ] Tests: fatigue at exactly the limit; a camp clears it; pushing on keeps the timer running; a joiner shares it

## Where to work

- `Simulation/SimulationWorld.Gate.cs` (beside ticket 120's camp code), `Game/SystemHud.cs`, `Game/GateHud.cs`
