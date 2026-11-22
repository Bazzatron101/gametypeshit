# 120: Camping at the stairs

**What to build:** At any stairs, the party votes to camp or push on. Camping spends shared food and wears the best camping gear to heal and refill mana. Too little food or worn gear makes a poor camp, with a warning first. From the developer, 2026-11-19: "if they dont have enough food or their camping equipment is not in good shape they will get negative effects like reduced damage or they wont heal to full ... (we will give the player a warning ...)".

**Read first:** ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 117: Gates have floors; 118: Mana; 119: Food and camping gear

**Status:** ready-for-human (in Cellar Warren, clear the den and stand everyone on the stairs: the camp screen opens; buy food and a kit first to see a good camp, go without to see the warning)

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

- [x] Reaching stairs with everyone present opens the camp screen for everyone: food in the supply, gear condition, the warning if any, Camp / Push on vote buttons, and each player's vote
- [x] Vote resolution (tie → host) as a simulation operation, so host and guests agree
- [x] Good camp, short food and gear penalties as above; penalty as a status on each hunter until the next camp
- [x] Rest fade, then the stairs move (ticket 117)
- [x] Penalties and thresholds in configuration
- [x] Snapshots carry votes and penalties; guests see the screen and warning
- [x] Tests: good camp restores fully; 3 rations for 4 restores 75%; worn gear gives −15% damage; no gear −30% and half healing; tie goes to host; push on spends nothing

## Where to work

- Stairs and party moves: ticket 117's code in `Simulation/SimulationWorld.Gate.cs`
- Votes: model on the ready check in `Simulation/SimulationWorld.Hub.cs` (`TrySetReady`)
- Damage changes: `Simulation/SimulationWorld.Modifiers.cs`
- Screen: a new IMGUI panel in `Game/`, like `GateBoard.cs`

## Comments

**2026-11-22 (agent):** Built on 117, 118 and 119. When every living present hunter stands on a staircase, a vote opens (`GateRun.Camp`): Camp or Push on, sent as the command text `camp:yes` or `camp:no`; it closes when everyone present has voted, the majority wins and a tie goes to the host (the world's owner). `ForecastCamp()` gives the warning (rations against hunters, best kit's condition, restore share, damage left). A camp takes one ration per hunter (or all there are), wears the best kit, and heals and refills mana by the restore share; short of food is the proportion, no kit halves it, and a worn kit (under 30%) or none leaves 85% or 70% damage (`CampDamagePercent`, applied in `ScaledDamage`) until the next camp or a new gate run. Then the party takes the stairs (117's move). Stepping off the stairs cancels the vote. Thresholds and penalties are on the tuning asset. `CampMade` event, snapshots carry the vote and each hunter's penalty. `CampPanel` shows the screen and a 2.5 s fade on a camp.
- Decided: "healing halved" (no kit) is applied to the camp's restore, not to healing skills. The awake timer (121) has no hook yet: it will reset where `MakeCamp` runs. Votes are open to the living only; Away hunters need not vote.
- Not seen in play (IMGUI screen and fade).
