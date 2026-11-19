# 136: The map is revealed by exploring

**What to build:** The host's world keeps a revealed map: walking uncovers the ground round each player, and finding a town or castle uncovers a wider circle. From the developer, 2026-11-19: "have the map reveal more of the map when the player walks around and finds towns and castles give a bigger reveal radius". ADR 0031.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] The host's world (`WorldRecord`) keeps a grid of revealed cells (suggested 32 m) and a list of found places
- [ ] At the start only the guild town's surroundings are revealed
- [ ] Each player in the overworld reveals a circle round them as they move (suggested 150 m); every player in the host's world adds to the same map
- [ ] Coming within a place's edge for the first time finds it and reveals a bigger circle round it: village, town and castle radii are configuration values (suggested 400 m, 700 m, 1 km)
- [ ] Guests reveal the host's map, never their own save's; a guest's discoveries stay in the host's world
- [ ] Saves keep the grid compactly (a bit per cell, compressed); old world saves load with only the start revealed
- [ ] Snapshots send new reveals and the revealed cells near each player, not the whole grid
- [ ] Tests: walking reveals a circle; finding a castle reveals its larger circle; a guest's walk reveals the host's map; save and load keep it

## Notes

**To settle in triage:**
- **Gates already known to the guild** (ADR 0015): do they reveal a small circle round them at the start, so the way to them is visible? (Suggested: no; they show as marks on dark ground.)
- **Radii:** the suggested numbers, at 1:15 scale.
