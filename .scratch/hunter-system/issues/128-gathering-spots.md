# 128: Gathering spots in the overworld

**What to build:** Spots in the overworld where hunters gather materials; they regrow after a while. From the developer, 2026-11-19: materials "collected in the overworld"; gathering spots that regrow. ADR 0029.

**Blocked by:** 127: Crafting materials

**Status:** ready-for-agent

- [ ] A gathering spot gives one material kind (a tree for wood, a rock for stone, a bush for herbs); walk up and press E to gather a few
- [ ] After gathering, the spot is empty for that player for a regrow time (a configuration value per kind); each player gathers their own, so a friend's gathering doesn't empty it for you
- [ ] Spots are placed by kind of ground and region (woods for wood, hills for stone), with higher-tier materials in higher-rank regions
- [ ] Spots are in the per-tile data so they stream with the tile (ADR 0020)
- [ ] An empty spot looks empty; a full one has a small cue that it can be gathered
- [ ] Gathering is a player command, so the host decides; snapshots carry each player's empty spots near them
- [ ] Tests: gathering gives the material; a spot stays empty until it regrows; two players gather the same spot

## Notes

**To settle in triage:**
- **Regrow time:** real time, or time in the game world (ticket 121's day)? Suggested: about 10 minutes of play.
- **Danger:** do the best spots sit in leak zones, so gathering carries risk?
