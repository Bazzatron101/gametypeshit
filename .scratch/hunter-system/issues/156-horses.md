# 156: Every hunter rides a horse

**What to build:** The D-rank mount (ticket 42) is a horse for every hunter. Travel by species (ticket 90: fly, run, bicycle) goes with the species (ticket 155). From the developer, 2026-12-04: "mounts will be different and they are going to be horses".

**Read first:** `docs/agents/working-a-ticket.md`, tickets 42 and 90.

**Blocked by:** 155: Hunters are human

**Status:** ready-for-agent (blocked by 155)

- [ ] One travel style, the horse: it follows the ground and does not climb, at `SimulationConfig.MountSpeed`; a hit, attack, skill or dodge puts the hunter back on foot (ticket 42's rules)
- [ ] Flying goes: `TravelStyle.Fly`, flight height in snapshots and prediction, and the rank `FlightCeiling` heights are removed. Running on foot and the bicycle go too
- [ ] Who gets it is unchanged: the D-rank promotion grants the mount (`GrantMount`); the R prompt and `MountHud` say "Ride"
- [ ] A saved hunter that had a mount keeps it, as a horse
- [ ] Bot teammates ride horses and keep up with their leader
- [ ] Greybox horse until real art (a body, neck, head and legs from basic shapes), labelled "AI" (memory rule)
- [ ] `CONTEXT.md`: **Mount** reads "a horse, ridden to travel fast from D-rank"
- [ ] Tests: every hunter's mount is a horse at the mount speed; a rider stops at a cliff; a hit unseats; the mount survives a save round trip; a guest's ride is predicted with no correction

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
