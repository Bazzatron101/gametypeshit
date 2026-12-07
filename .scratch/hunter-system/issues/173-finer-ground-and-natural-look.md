# 173: Finer ground, a more natural look, and see-through mountains on Medium and High

**What to build:** Three things for the overworld's look, from the developer, 2026-12-06: "lets reduce the size of the tiles to get more details and also add make the environment look more natural and for the medium and high graphics the tiles disappear if you are below them like the mountains are see-through".

1. **Bug first:** on Medium and High, ground tiles vanish when the hunter is below them, so mountains look see-through.
2. **Finer ground:** the ground's triangles get smaller, for more detail.
3. **A more natural look:** blended ground, ground cover, varied nature and softer shading.

**Read first:** `docs/agents/working-a-ticket.md`; ADR 0002 (flat shading via import normals); ticket 40 (tile streaming), ticket 49 (overworld dressing), ticket 80 (lighting and the Low / Medium / High levels), ticket 122 (heights and water), ticket 126 (bake and stream), ticket 170 (rendering headroom: GPU Resident Drawer and occlusion culling).

**Blocked by:** none

**Status:** ready-for-human (on Medium and High, stand at a mountain's foot and look up: the slopes stay drawn; walk past buildings, trees and castle walls looking for anything else that vanishes; then judge the new ground, cover and swaying plants by eye)

## 1. See-through mountains (Medium and High)

**Likely cause:** ticket 170 turned on the GPU Resident Drawer with **GPU occlusion culling on Medium and High only** (`m_GPUResidentDrawerEnableOcclusionCullingInCameras: 1` in `PC_Medium_RPAsset` and `PC_RPAsset`, `0` in `PC_Low_RPAsset`). That matches the bug showing on Medium and High and not Low. The terrain tiles are meshes built at runtime (`FlatTerrainMesh`, `OverworldScene.cs` around lines 271 and 317); occlusion culling is probably dropping tiles it wrongly thinks are hidden, most likely when the camera looks up at a slope from its foot.

- [ ] Reproduce on Medium: stand at the foot of a mountain and look up. Then switch occlusion culling off on Medium and check the bug goes
- [x] Fix it at the cause, in order of preference: the terrain tiles opt out of GPU occlusion culling (or of the Resident Drawer), keeping it for buildings and nature; else correct whatever the tiles give the culler (bounds, a mesh changed after it was registered); else turn occlusion culling off on Medium and High and record the frame-time cost on ticket 170
- [ ] No other renderer vanishes either: buildings, trees, rocks, town props, castle walls, water. Check each when below and beside it
- [x] A PlayMode test: with the Medium asset, a camera at a slope's foot looking up has the slope's tile drawn (renderer visible / not culled)

## 2. Finer ground (1 m near, 4 m far)

Today the ground is drawn in 4 m quads near the camera (`meshCellSize: 4`) and 16 m far off (`farMeshCellSize: 16`) in `Assets/Data/Overworld/Continent.asset`. Streaming tiles are 250 m (`tileSize`); that stays, since it is the streaming unit, not the detail.

- [x] `meshCellSize` 1 m and `farMeshCellSize` 4 m, as configuration values on the overworld asset
- [x] The heights behind them are fine enough to show it: check the baked height grid's resolution and the source data's (ticket 122). Where the source is coarser than 1 m, add natural detail between samples (small noise on slopes, softened riverbanks) so the extra triangles show something; the same on every machine, and the ground the simulation walks on (`HeightmapGround`) matches what is drawn to within a few centimetres
- [x] A 1 m, 250 m tile is about 125,000 triangles: use 32-bit indices, and add a middle distance ring (for example 1 m within about 150 m, 2 m, then 4 m) if the near ring alone is too heavy. Seams between rings have no cracks
- [x] Building the meshes stays off the main thread or spread over frames, so streaming does not hitch when riding at mount speed (16 m/s) or flying
- [ ] Measure frame time, tile build time and memory on Low, Medium and High before and after, and record them here. If Low cannot hold it, Low may keep a coarser near cell (configuration per level); note it

## 3. A more natural look

- [x] **Blended ground:** grass, dirt, rock, sand and the regions' own ground blend by slope, height and wetness instead of hard colour edges; bare rock on cliffs and steep faces, sand at the shore, mud by rivers and the mire
- [x] **Ground cover:** grass tufts, flowers, small bushes and pebbles scattered thickly near the camera, fading out with distance, drawn instanced (ticket 87's way); never on streets, in buildings, in fields' crop rows or on water
- [x] **Varied nature:** trees and rocks vary in size, tilt, turn and colour; they grow in clumps with clearings and woodland edges, not an even scatter; trees, grass and crops sway in the wind
- [x] **Softer shading:** the ground is smooth-shaded with gentle colour noise, instead of flat facets. This changes ADR 0002 for the ground: write a new ADR saying what stays flat-shaded (characters, buildings, props?) and what goes smooth
- [x] All new meshes, textures and materials are placeholders labelled AI with an `_AI` suffix
- [x] Every density and distance is a configuration value, with lower settings on Low
- [x] Rebake the continent and test patch (`BuildContinent`, `BuildOpenWorld`)

## Tests

- [x] EditMode: meshes at 1 m and 4 m have the right cell counts and no cracks where rings meet; drawn height matches `HeightmapGround` within tolerance; ground cover is never on a street, building, field row or water; the same scatter every time
- [x] PlayMode: the see-through test above; a tile streams in at 1 m without errors
- [ ] Before and after screenshots of the same spots (a mountain from its foot, a town edge, a forest, a coast) attached here

## Comments

**2026-12-06 (developer, recorded by agent):** Decided:
- **Ground detail:** 1 m cells near, 4 m far.
- **Natural look:** all four: blended ground, ground cover, varied nature, softer shading.

**2026-12-06 (agent):** The see-through bug shows only on Medium and High, the two levels where ticket 170 turned GPU occlusion culling on, so that is the first thing to check. That setting is committed (e9b8249); the render assets also have uncommitted SSAO shader-filter changes in the working tree, which are unrelated.

**2026-12-08 (agent):** Built; EditMode 1414 of 1415 pass (1 skipped, as before) and PlayMode 70 of 73 (3 skipped: the two picture tests, run by name, and an older UI test).
- **See-through mountains:** the ground's tiles no longer go through the GPU Resident Drawer, so its GPU occlusion culling (Medium and High) cannot drop them. `Renderer.allowGPUDrivenRendering` is internal in this Unity, so each tile carries a property block instead, which the drawer leaves out (Unity's documented rule; this package counts it as "Excl: Custom MaterialPropertyBlock"): `OverworldScene.OptOutOfGpuDrivenDrawing`. Buildings, nature and props keep the drawer. **Not reproduced:** batch mode draws no on-screen frames, and an off-screen render at Etna's foot on Medium showed no missing ground either with the fix or with the tiles handed back to the drawer (`screenshots/173/seethrough.txt`), so the cause is by elimination, as the ticket guessed. Two boxes stay open for that: try Medium in a real build, and look for anything else vanishing.
- **Finer ground:** 1 m near (it snaps to the baked grid's own 256 cells a tile, 0.977 m, so every vertex is a ground sample and drawn height matches `HeightmapGround` within 5 cm), 2 m in a middle ring, 4 m on loaded tiles further off; rings at 150 m and 350 m with 20 m of hysteresis, new meshes built off the main thread, at most two at once and one swapped in a frame. Low keeps a 2 m near cell (`nearCellByLevel` on the overworld asset). **Decided:** tiles not loaded at all (past 600 m) keep a 16 m horizon mesh from the coarse map: 4 m for all 5,376 tiles would be about 42 million triangles. The coarse map has its own cell size now (`coarseCellSize`, 16 m). Skirts hang from every tile's edge to below the lowest ground within 16 m, so rings meet without cracks. A 1 m tile has 67,077 vertices, so it uses 32-bit indices (switched automatically).
- **Detail between samples:** the recipe bake adds 0.2 m bumps 7 m across, more on slopes, and smooths river and lake banks; shared edges match (tested). The test patch is sculpted, so it has none.
- **Measured** (`GroundLookTest`, one 250 m tile): 1 m builds in 51 ms, 67 k vertices, 3.3 MB; 2 m 11 ms, 0.65 MB; 4 m 3 ms, 0.17 MB; the old flat 4 m mesh 2 ms, 0.57 MB. Views and drawing per frame, batch mode off-screen 1280×720 (`screenshots/173/timings.csv`): Low 4 to 9 ms, Medium 7 to 14 ms, High 9 to 19 ms, depending on the spot. **Not measured:** frame time and memory before the change, and real frame time in a build: that box stays open.
- **Natural look:** colours blended per vertex (grass, dry grass, dirt, rock by slope, sand at the sea, mud by rivers, roads, a tint per region faded between regions), smooth normals, a little colour noise: `GroundMesh`, tuned on the environment asset's Ground Look. Two placeholder shaders (`Assets/Art/Shaders`, labelled AI): `Ground_AI` and `Foliage_AI` (wind sway by height, and a little colour per plant), with forward, shadow, depth and depth-normals passes. Ground cover (tufts, clover, two kinds of flowers, small bushes, pebbles) in 16 m chunks round the camera, thinning to nothing at its distance, never on roads, buildings, fields or water; Low 5 to 10 k pieces, Medium 22 to 32 k, High 40 to 54 k. Nature leans, stretches, thins at woodland edges and leaves clearings. ADR 0037 says what is smooth now (the ground) and what stays flat. The lamp post got its own glass material: it shared the yellow flowers', which now sway.
- **Pictures:** after only, Low/Medium/High at a mountain's foot, the guild town's edge, a forest and a coast, in `.scratch/hunter-system/screenshots/173/` (`LookCaptureTest`, run by name with graphics). There are no "before" pictures: that needs the old build baked again, so that box stays open.
- Both overworlds rebaked; the continent bakes in about a minute.
