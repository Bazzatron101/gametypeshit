# 135: Meal buffs at camp

**What to build:** At camp the party votes on one meal from its supply; everyone eats it and gets its buff until the next camp. From the developer, 2026-11-19: foods give stat buffs; one meal for the party; the buff lasts until the next camp.

**Read first:** ADR 0030, ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 120: Camping at the stairs; 134: Cooking in town

**Status:** ready-for-human (cook a meal, enter a gate: a "Eat before you go in?" box appears; at the stairs the camp box lists meals under camp or push on; the corner of the screen shows the meal you are under)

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

- [x] Meal choice and vote on the camp screen; resolved like the camp vote
- [x] Buff applied to everyone present, scaled for short servings; healing scaled too
- [x] An entrance meal vote when the party first enters a gate (skippable)
- [x] HUD shows the party's current meal and its buff
- [x] Snapshots carry the buff
- [x] Tests: everyone gets the chosen buff; 3 servings for 4 gives 75% buff and healing; a new camp replaces it; the entrance meal buffs without healing

## Where to work

- Ticket 120's camp code and screen; stats in `Simulation/SimulationWorld.Players.cs`; HUD `Game/SystemHud.cs`

## Comments

**2026-11-24 (agent):** Built. At a camp vote each hunter also picks a meal in the party's supply or plain food (`meal:ID` or `meal:skip` on the sell command's text); the camp, once made, takes the plurality, a tie going to the host's own pick. Everyone present eats a serving as their ration and gets the meal's buff (stored on the player, counted in every stat effect through `EffectiveStat`, and max health follows). Short of servings, the buff and the camp's healing scale by servings over hunters (3 for 4 is 75%), and plain food makes up the rest of the rations. A camp with no meal chosen ends any buff; pushing on keeps it; a new meal replaces it; the buff ends when a run starts or the party leaves the gate; a joiner mid-floor has none until the next camp. Before floor 1, if the party carries any meal, a vote opens on a meal for its buff only (no healing, nothing toward a camp): it settles when every hunter present has voted (a pick or skip) and closes for good when the party takes the stairs. Plain food is now eaten before meals at camp. Snapshots carry the buff, the meal votes and the entrance vote. The camp box lists meals with servings and buffs and marks yours; the entrance vote is a box at the right of the screen; a corner line shows the meal you are under (`CampPanel`).
- Decided: the entrance vote has no timeout, so it stays open until everyone has voted or the party takes stairs (it does not hold anyone back); a hunter who is down or away does not need to vote. The healing scale applies on top of the shortage scale already there.
- Not checked by hand: the three boxes. The HUD line is in the camp panel's code, not the system HUD.
- Tests: `MealBuffTest` (everyone gets the buff and eats a serving, 3 servings for 4 gives 75% buff and healing with plain food filling in, a tie goes to the host and plain food gives no buff, a new meal replaces the old and pushing on keeps it, the entrance meal buffs without healing and skip closes it, no vote without a meal and the buff ends with the run, snapshots, a meal the party does not have is ignored). EditMode 1170 and PlayMode 52 pass.
