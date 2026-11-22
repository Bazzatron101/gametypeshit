# 120: Camping at the stairs

**What to build:** At any stairs, the party votes to camp or push on. Camping spends shared food and wears the best camping gear to heal and refill mana. Too little food or worn gear makes a poor camp, with a warning first. From the developer, 2026-11-19: "if they dont have enough food or their camping equipment is not in good shape they will get negative effects like reduced damage or they wont heal to full ... (we will give the player a warning ...)".

**Read first:** ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 117: Gates have floors; 118: Mana; 119: Food and camping gear

**Status:** ready-for-agent

## Decided

- **Camping is offered at every stairs, up or down** (developer, 2026-11-22).
- **The party votes** Camp or Push on; a tie goes to the host (developer, 2026-11-22). Votes close when everyone present has voted.
- A camp needs one ration per hunter present and uses the best gear in the party (ticket 119).
- **Good camp** (enough rations, gear at 30% or more): everyone heals to full, refills mana, and the awake timer (ticket 121) resets.
- **Short of food:** hunters heal and refill in proportion to the rations there were (3 rations for 4 hunters = 75%).
- **Penalties, first pass** (developer, 2026-11-22), all configuration values, lasting through the next floor:
  - gear below 30%: 15% less damage;
  - no camping gear at all: 30% less damage and healing halved (after the food proportion).
- **The warning:** before a poor camp, the camp screen says what is short and the penalties it brings. The party can still vote either way.
- A camp plays a short rest (fade to a campfire), then the party takes the stairs.
- Pushing on spends nothing.

## To build

- [ ] Reaching stairs with everyone present opens the camp screen for everyone: food in the supply, gear condition, the warning if any, Camp / Push on vote buttons, and each player's vote
- [ ] Vote resolution (tie → host) as a simulation operation, so host and guests agree
- [ ] Good camp, short food and gear penalties as above; penalty as a status on each hunter until the next camp
- [ ] Rest fade, then the stairs move (ticket 117)
- [ ] Penalties and thresholds in configuration
- [ ] Snapshots carry votes and penalties; guests see the screen and warning
- [ ] Tests: good camp restores fully; 3 rations for 4 restores 75%; worn gear gives −15% damage; no gear −30% and half healing; tie goes to host; push on spends nothing

## Where to work

- Stairs and party moves: ticket 117's code in `Simulation/SimulationWorld.Gate.cs`
- Votes: model on the ready check in `Simulation/SimulationWorld.Hub.cs` (`TrySetReady`)
- Damage changes: `Simulation/SimulationWorld.Modifiers.cs`
- Screen: a new IMGUI panel in `Game/`, like `GateBoard.cs`
