# 137: The full-screen map

**What to build:** A full-screen map of Sicily on a key, showing only what the host's world has revealed. From the developer, 2026-11-19: "we will add a map to the game"; a full-screen map only, with no minimap. ADR 0031.

**Blocked by:** 136: The map is revealed by exploring; 122: Sicily's heights and water (for the map image)

**Status:** ready-for-agent

- [ ] Press M out of a gate to open the map; M or Esc closes it; the game keeps running behind it in co-op
- [ ] The map image is drawn at bake time from the same data as the terrain (heights, water, roads), so it matches the ground
- [ ] Unrevealed ground is dark; revealed ground shows the land, rivers, roads, towns, castles and landmarks with their real names
- [ ] Found gates show with a mark by kind (known, hidden-but-found, story) and rank; hidden gates never show until found
- [ ] Every player in the world shows as a marker, the viewer's own stands out
- [ ] Pan by dragging and zoom with the mouse wheel; it opens centred on the player
- [ ] No minimap on the HUD
- [ ] Placeholder map style and icons labelled "AI"

## Notes

**To settle in triage:**
- **Markers of your own:** can the player pin notes or a waypoint on the map? (Suggested: one waypoint, shown as a marker in the world.)
- **Waystones** (ticket 36): travel from the map by clicking a found waystone, or only at a waystone?
