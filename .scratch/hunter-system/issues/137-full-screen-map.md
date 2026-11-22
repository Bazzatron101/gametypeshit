# 137: The full-screen map

**What to build:** A full-screen map on M, showing only what the host's world has revealed, with one waypoint. From the developer, 2026-11-19: "we will add a map to the game"; a full-screen map only, no minimap.

**Read first:** ADR 0031. `docs/agents/working-a-ticket.md`.

**Blocked by:** 136: The map is revealed by exploring

**Status:** ready-for-agent

## Decided

- M opens and closes the map, out of gates only; Esc closes it. In co-op the game keeps running behind it.
- The map image is drawn at bake time from the same data as the terrain (heights, water, roads), so map and ground agree. It works with today's continent and with Sicily (ticket 122) unchanged.
- Unrevealed ground is dark. Revealed ground shows land, rivers, roads, towns, castles and landmarks with their names.
- Found gates show with a mark by kind (guild-known, found, story) and rank. Hidden gates never show until found.
- Every player shows as a marker; the viewer's own stands out.
- **One waypoint per player** (developer, 2026-11-22): click to set, click it again to clear. It also shows in the world as a marker with distance.
- **Fast travel only at waystones** (developer, 2026-11-22); the map just shows found waystones.
- Pan by dragging, zoom with the wheel; opens centred on the player. No minimap.

## To build

- [ ] Bake step writing the map image (a texture beside the tiles)
- [ ] The map screen with fog from the revealed grid, place names, gate marks, player markers
- [ ] Waypoint: per player, kept in the player's settings (not the world), shown on the map and in the world
- [ ] Placeholder map style and icons labelled "AI"
- [ ] PlayMode test: the map opens on M, shows a revealed place's name and hides an unrevealed one; setting a waypoint shows the world marker

## Where to work

- Bake: `Assets/Editor/Overworld/OverworldTools.cs`
- Screen: a new IMGUI panel in `Game/Overworld/`, opened like `Game/GearPanel.cs`
- Revealed grid: ticket 136
- Place names: `Game/Overworld/PlaceNameHud.cs`
