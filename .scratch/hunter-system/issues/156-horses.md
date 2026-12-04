# 156: Every hunter rides a horse

**What to build:** The D-rank mount (ticket 42) is a horse for every hunter. Travel by species (ticket 90: fly, run, bicycle) goes with the species (ticket 155). From the developer, 2026-12-04: "mounts will be different and they are going to be horses".

**Read first:** `docs/agents/working-a-ticket.md`, tickets 42 and 90.

**Blocked by:** 155: Hunters are human

**Status:** ready-for-human (get the D-rank mount with F2, ride, pick a coat; check the greybox horse and that no place is reachable only by flying)

- [x] One travel style, the horse: it follows the ground and does not climb, at `SimulationConfig.MountSpeed`; a hit, attack, skill or dodge puts the hunter back on foot (ticket 42's rules)
- [x] Flying goes: `TravelStyle.Fly`, flight height in snapshots and prediction, and the rank `FlightCeiling` heights are removed. Running on foot and the bicycle go too
- [x] Who gets it is unchanged: the D-rank promotion grants the mount (`GrantMount`); the R prompt and `MountHud` say "Ride"
- [x] A saved hunter that had a mount keeps it, as a horse
- [x] Bot teammates ride horses and keep up with their leader
- [x] Greybox horse until real art (a body, neck, head and legs from basic shapes), labelled "AI" (memory rule)
- [x] `CONTEXT.md`: **Mount** reads "a horse, ridden to travel fast from D-rank"
- [x] Tests: every hunter's mount is a horse at the mount speed; a rider stops at a cliff; a hit unseats; the mount survives a save round trip; a guest's ride is predicted with no correction

## Notes

**To settle in triage:**
- **One horse or a choice of horses?** Colours or breeds to pick from, or later horses as rewards? Speed stays the same for everyone either way, so co-op players stay together (ticket 90).
- **Water:** flyers crossed rivers and the sea; horses cannot. Check no gate site or settlement is now only reachable by flying.
- **Does a pet (ticket 157) run beside the horse,** or ride along?

## Comments

**2026-12-04 (developer, recorded by agent):** Mounts are horses (see ticket 155).

**2026-12-04 (developer, recorded by agent):** Settled:
- **Colours:** every horse rides the same. The hunter picks its coat colour when the D-rank promotion grants it, and it is saved with the hunter and sent in snapshots so others see it. The greybox horse takes the colour as a tint.
- **Pets:** a hunter's pet rides along on the horse (or is hidden while riding) and comes down on dismount (ticket 157).
- **Water:** still for the builder to check. Nothing should be reachable only by flying; the Egadi and Aeolian islands are reached by ferry (ticket 125).

**2026-12-04 (agent):** Built.

- Gone: `TravelStyle`, flying (`FlightHeight`, `FlightCeiling` on ranks, `FlightSkimHeight`/`FlightClimbSpeed`, `PlayerCommand.Climb` and its wire bits, the C-to-dive key), the bicycle and the species `Travel`. A hit, attack, skill or dodge still puts the rider on foot, and a horse still does not climb.
- Horse coat: `ActionKind.HorseCoat` (23, `PlayerAction.ChooseHorseCoat`), `PlayerState.HorseCoat`, saved in character format 20, in snapshots. 1 to `SimulationConfig.HorseCoatCount` (6); 0 means not chosen yet. Chosen once, only with a horse, and only a valid coat; anything else is ignored. A `HorsePicker` asks once, in the hub or overworld, after the horse is granted (Escape puts it off); a hunter saved with a mount before coats is asked once too. Six coats (bay, chestnut, black, grey, palomino, white) in `HorseCoats`.
- The greybox horse (`TravelLooks.Horse`, parts named `_AI`, made in code so no asset to label) takes the coat as a tint. `MountHud` says "horse" and "ride".
- Bot teammates already rode and kept up (ticket 43); they now pick a coat of their own.
- `HorsePicker` re-uses `LookChanged` to get the coat autosaved (no new event). `SimulationWorld.SetPerkSpecies` from ticket 155 is kept for pets.
- Tests: `TravelTest` is now about horses (speed, cliff and water, map edge, hit unseats, gate, coat once, save and snapshot, an older save, a guest's predicted ride); `PlayerActionTest` has the new action; a PlayMode test covers the picker and the tint. Both suites pass (EditMode 1330, PlayMode 60).

Not done: the "no gate site or settlement is reachable only by flying" check: not run (needs the continent's walkable map; try walking to each region by hand, or ask for a reachability test). Horses on the ferry belong to ticket 125, the pet riding along to ticket 157. Not tried by hand in the game.
