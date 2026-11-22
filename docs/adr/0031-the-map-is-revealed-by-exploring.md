# 0031: A full-screen map, revealed by exploring

**Status:** Accepted (2026-11-19)

## Context

The overworld is Sicily at 1:15, about 21 × 16 km (ADR 0028). Gates are hidden until found by walking to
them, and found gates belong to the host's world (ADR 0015, `WorldRecord`). There is no map screen yet.

The developer (2026-11-19): the game gets a map. It reveals more as the player walks around, and finding
towns and castles gives a bigger reveal radius.

The developer chose:
- **the host's world owns the revealed map,** like found gates and story (spec story 71);
- **a full-screen map only,** with no minimap;
- **revealed areas show the land, rivers, roads, towns, castles and landmarks;** hidden gates still show
  only once found.

## Decision

- **The map starts dark.** Only the guild town's surroundings are revealed at the start.
- **Walking reveals a circle** around each player (suggested: 150 m), everyone in the host's world adding to
  one shared map. Mounted players reveal the same radius.
- **Finding a town or castle reveals a bigger circle** around it (suggested: a village 400 m, a town 700 m,
  a castle 1 km), so reaching one opens up the country round it. A place is found when a player first
  comes within its edge.
- **What shows:** inside revealed ground, the land (heights and water), roads, towns, castles and
  landmarks, with their real names (ADR 0028). Found gates show with their marks; hidden gates don't, even
  in revealed ground. Players in the world show as markers.
- **The map is a full-screen view** on a key (M), out of gates only. There is no minimap.
- **Saved with the host's world:** a coarse grid of revealed cells (suggested: 32 m cells, about 330,000
  bits, ~40 KB) and the list of found places. Guests see the host's map while in their world.

## Consequences

- The map's image comes from the same Sicily data as the terrain (ticket 122), drawn once at bake time, so
  map and ground can't disagree.
- A guest who explores reveals the host's map, not their own; in their own world they start from what they
  have revealed there.
- Story 45 ("the world map opens up as my rank and the story progress") gains exploration as the main way
  the map opens; rank and story still open regions (the guild's work), not the map.
- Snapshots carry the revealed cells near each player and new reveals, not the whole grid (ticket 41's
  interest management).

## Update (2026-11-22, developer's answers for tickets 136 and 137)

- **Radii are smaller:** walking 100 m; a village 300 m, a town 500 m, a castle 800 m.
- **Gates the guild already knows** reveal a 100 m circle at the start.
- **One waypoint** per player, shown on the map and in the world. **Fast travel only at waystones.**
