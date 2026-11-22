# 135: Meal buffs at camp

**What to build:** At camp the party votes on one meal from its supply; everyone eats it and gets its buff until the next camp. From the developer, 2026-11-19: foods give stat buffs; one meal for the party; the buff lasts until the next camp.

**Read first:** ADR 0030, ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 120: Camping at the stairs; 134: Cooking in town

**Status:** ready-for-agent

## Decided

- The camp screen (ticket 120) lists the meals in the party's supply with their buffs and servings, plus "plain food".
- **The party votes on the meal** like camp or push on; a tie goes to the host (developer, 2026-11-22).
- Every hunter present eats a serving of it as their ration and gets its buff.
- **Short of servings** (developer, 2026-11-22): the meal can still be chosen. Everyone's buff and the camp's healing scale by servings ÷ hunters present (3 servings for 4 hunters = 75% buff and 75% healing). The rest of the rations come from plain food.
- The buff lasts through the next floor until the next camp; a new meal replaces it; pushing on keeps it.
- **A meal at the gate's entrance** (developer, 2026-11-22): before floor 1, the party can vote to eat a meal for its buff only (no healing, no ration counting toward a camp).
- A poor camp's penalties and fatigue still apply on top of the buff.
- A joiner mid-floor has no buff until the next camp.

## To build

- [ ] Meal choice and vote on the camp screen; resolved like the camp vote
- [ ] Buff applied to everyone present, scaled for short servings; healing scaled too
- [ ] An entrance meal vote when the party first enters a gate (skippable)
- [ ] HUD shows the party's current meal and its buff
- [ ] Snapshots carry the buff
- [ ] Tests: everyone gets the chosen buff; 3 servings for 4 gives 75% buff and healing; a new camp replaces it; the entrance meal buffs without healing

## Where to work

- Ticket 120's camp code and screen; stats in `Simulation/SimulationWorld.Players.cs`; HUD `Game/SystemHud.cs`
