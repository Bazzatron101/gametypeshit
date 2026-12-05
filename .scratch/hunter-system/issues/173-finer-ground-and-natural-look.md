# 173: Finer ground, a more natural look, and see-through mountains on Medium and High

**What to build:** Three things for the overworld's look, from the developer, 2026-12-06: "lets reduce the size of the tiles to get more details and also add make the environment look more natural and for the medium and high graphics the tiles disappear if you are below them like the mountains are see-through".

1. **Bug first:** on Medium and High, ground tiles vanish when the hunter is below them, so mountains look see-through.
2. **Finer ground:** the ground's triangles get smaller, for more detail.
3. **A more natural look:** blended ground, ground cover, varied nature and softer shading.

**Read first:** `docs/agents/working-a-ticket.md`; ADR 0002 (flat shading via import normals); ticket 40 (tile streaming), ticket 49 (overworld dressing), ticket 80 (lighting and the Low / Medium / High levels), ticket 122 (heights and water), ticket 126 (bake and stream), ticket 170 (rendering headroom: GPU Resident Drawer and occlusion culling).

**Blocked by:** none

**Status:** ready-for-agent

## 1. See-through mountains (Medium and High)

**Likely cause:** ticket 170 turned on the GPU Resident Drawer with **GPU occlusion culling on Medium and High only** (`m_GPUResidentDrawerEnableOcclusionCullingInCameras: 1` in `PC_Medium_RPAsset` and `PC_RPAsset`, `0` in `PC_Low_RPAsset`). That matches the bug showing on Medium and High and not Low. The terrain tiles are meshes built at runtime (`FlatTerrainMesh`, `OverworldScene.cs` around lines 271 and 317); occlusion culling is probably dropping tiles it wrongly thinks are hidden, most likely when the camera looks up at a slope from its foot.

- [ ] Reproduce on Medium: stand at the foot of a mountain and look up. Then switch occlusion culling off on Medium and check the bug goes
- [ ] Fix it at the cause, in order of preference: the terrain tiles opt out of GPU occlusion culling (or of the Resident Drawer), keeping it for buildings and nature; else correct whatever the tiles give the culler (bounds, a mesh changed after it was registered); else turn occlusion culling off on Medium and High and record the frame-time cost on ticket 170
- [ ] No other renderer vanishes either: buildings, trees, rocks, town props, castle walls, water. Check each when below and beside it
- [ ] A PlayMode test: with the Medium asset, a camera at a slope's foot looking up has the slope's tile drawn (renderer visible / not culled)

## 2. Finer ground (1 m near, 4 m far)

Today the ground is drawn in 4 m quads near the camera (`meshCellSize: 4`) and 16 m far off (`farMeshCellSize: 16`) in `Assets/Data/Overworld/Continent.asset`. Streaming tiles are 250 m (`tileSize`); that stays, since it is the streaming unit, not the detail.

- [ ] `meshCellSize` 1 m and `farMeshCellSize` 4 m, as configuration values on the overworld asset
- [ ] The heights behind them are fine enough to show it: check the baked height grid's resolution and the source data's (ticket 122). Where the source is coarser than 1 m, add natural detail between samples (small noise on slopes, softened riverbanks) so the extra triangles show something; the same on every machine, and the ground the simulation walks on (`HeightmapGround`) matches what is drawn to within a few centimetres
- [ ] A 1 m, 250 m tile is about 125,000 triangles: use 32-bit indices, and add a middle distance ring (for example 1 m within about 150 m, 2 m, then 4 m) if the near ring alone is too heavy. Seams between rings have no cracks
- [ ] Building the meshes stays off the main thread or spread over frames, so streaming does not hitch when riding at mount speed (16 m/s) or flying
- [ ] Measure frame time, tile build time and memory on Low, Medium and High before and after, and record them here. If Low cannot hold it, Low may keep a coarser near cell (configuration per level); note it

## 3. A more natural look

- [ ] **Blended ground:** grass, dirt, rock, sand and the regions' own ground blend by slope, height and wetness instead of hard colour edges; bare rock on cliffs and steep faces, sand at the shore, mud by rivers and the mire
- [ ] **Ground cover:** grass tufts, flowers, small bushes and pebbles scattered thickly near the camera, fading out with distance, drawn instanced (ticket 87's way); never on streets, in buildings, in fields' crop rows or on water
- [ ] **Varied nature:** trees and rocks vary in size, tilt, turn and colour; they grow in clumps with clearings and woodland edges, not an even scatter; trees, grass and crops sway in the wind
- [ ] **Softer shading:** the ground is smooth-shaded with gentle colour noise, instead of flat facets. This changes ADR 0002 for the ground: write a new ADR saying what stays flat-shaded (characters, buildings, props?) and what goes smooth
- [ ] All new meshes, textures and materials are placeholders labelled AI with an `_AI` suffix
- [ ] Every density and distance is a configuration value, with lower settings on Low
- [ ] Rebake the continent and test patch (`BuildContinent`, `BuildOpenWorld`)

## Tests

- [ ] EditMode: meshes at 1 m and 4 m have the right cell counts and no cracks where rings meet; drawn height matches `HeightmapGround` within tolerance; ground cover is never on a street, building, field row or water; the same scatter every time
- [ ] PlayMode: the see-through test above; a tile streams in at 1 m without errors
- [ ] Before and after screenshots of the same spots (a mountain from its foot, a town edge, a forest, a coast) attached here

## Comments

**2026-12-06 (developer, recorded by agent):** Decided:
- **Ground detail:** 1 m cells near, 4 m far.
- **Natural look:** all four: blended ground, ground cover, varied nature, softer shading.

**2026-12-06 (agent):** The see-through bug shows only on Medium and High, the two levels where ticket 170 turned GPU occlusion culling on, so that is the first thing to check. That setting is committed (e9b8249); the render assets also have uncommitted SSAO shader-filter changes in the working tree, which are unrelated.
