# 170: Rendering headroom for better visuals

**What to build:** Make the game cheaper to draw, so that better visuals (real art, more detail, richer lighting) fit in the same frame time. Five changes, in order of value. Each can land on its own. Found by looking over the render setup on 2026-12-04, at the developer's request ("is there any optimisation it can have if we increase the visuals").

**Read first:** `docs/agents/working-a-ticket.md`, ticket 80 (lighting and the Low / Medium / High levels), ticket 49 (overworld dressing), ticket 87 (instanced town props).

**Blocked by:** none

**Status:** ready-for-human (Run a development build with the Profiler in a town with many buildings, and in a gate fight, on Low, Medium and High; look for anything that draws wrong with the Resident Drawer or STP; record the numbers on ticket 169)

- [x] **GPU Resident Drawer on.** It is off (`m_GPUResidentDrawerMode: 0`) in every pipeline asset. Turn it on with GPU occlusion culling for Medium and High (and Low if it pays), and set Project Settings > Graphics > BatchRendererGroup variants to Keep All so the build keeps its shaders. The renderers already use Forward+, which it needs. The about 2,400 buildings that `EnvironmentView.PlaceBuildings` makes are one `MeshRenderer` each today; this batches them by mesh. Renderers with a `MaterialPropertyBlock` fall back to the ordinary path: that is fine, but check nothing breaks (characters, enemies, effects, the Legendary glow)
- [x] **Static flag that works, or remove it.** `go.isStatic = true` in `EnvironmentView.PlaceBuildings` is set at runtime, which does nothing for batching. Remove it once the Resident Drawer handles buildings (or use `StaticBatchingUtility.Combine` if the drawer is left off on a level)
- [x] **Buildings get a draw distance and a far version.** Scattered nature stops at each kind's draw distance, but every building is drawn whole out to the camera's 2.5 km far plane. Give each building kind (data on `EnvironmentAsset`) a draw distance and an optional simpler far mesh (a `LODGroup`, or a box-like stand-in from the builder for now, labelled "AI"), and make the cut-off scale with the graphics level. Castles and walls may keep a long reach so towns read from afar
- [x] **Upscaling with STP.** Low draws at 75% and stretches the picture. Use URP's Spatial-Temporal Post-processing (STP) on Low and Medium at about 67 to 75%, with MSAA off where STP is on (STP does its own anti-aliasing). High stays at 100%, with STP as an option if it looks as good as MSAA
- [x] **Shadows spent carefully.** High draws four cascades at 2048 to 90 m. Turn shadow casting off for small dressing kinds (grass, small rocks, small town props: `castShadows` on each kind) and try three cascades on High. Keep shadows on trees, buildings, hunters and enemies
- [x] **No new tint blocks each time.** `EnemyView`, `GearLooks`, `SpeciesLooks` and `TravelLooks` make a `new MaterialPropertyBlock()` each time they tint something. Keep one per object and reuse it, as `BodyTint`, `LegendaryGlow`, `RaidView` and `SkillEffectsView` already do
- [x] Tests: EditMode tests that every pipeline asset has the Resident Drawer setting the ticket picks, that a building kind past its draw distance is not drawn (or its far version is), and that Low and Medium use STP with MSAA off. Both suites still pass

## Notes

- **Measure before and after.** Frame time has never been measured (ticket 169 asks for it). Batch mode has no graphics, so an agent can't measure it. Leave a comment saying where to look: a development build with the Profiler, in a town on the Continent with many buildings in view, and in a full gate fight. The developer records the numbers before and after on ticket 169.
- The far terrain (one coarse mesh per tile, swapped for a detailed one near players) and the instanced trees and town props are already efficient; they are not part of this ticket.
- If the Resident Drawer misbehaves with the overworld's streaming or the gate scenes, leave it off and say why; the other boxes still stand.

## Comments

**2026-12-04 (agent):** Built; both suites pass. Batch mode has no graphics, so none of it was seen or timed.
- **Resident Drawer:** instanced drawing on Low, Medium and High (the `PC_*` pipeline assets), GPU occlusion culling on Medium and High. The Mobile asset is left off (it is not a PC level and its Forward renderer was not checked). Project Settings > Graphics > BatchRendererGroup Variants is set to Keep All (value 2, the same numbering as the instancing variants setting beside it: if the Inspector shows something else, set it to Keep All).
- **Static flag:** `go.isStatic` is gone from `PlaceBuildings`.
- **Buildings' draw distance:** each building kind has `farDistance` (900 m by default; 2500 m for kinds whose role is hall, keep, tower, wall, castle or gate). A building is a `LODGroup` with one level whose height is the cut-off (`EnvironmentView.CullHeight`), worked out for High's LOD bias of 2. The quality levels' LOD bias is now 1 (Low), 1.5 (Medium), 2 (High), so lower levels draw buildings nearer. **No far (simpler) mesh yet**: the ticket made it optional; a box stand-in is the next step if buildings pop in too visibly.
- **STP:** Low at 67% and Medium at 75%, both STP with MSAA off; High stays 100% with 4x MSAA and now has three cascades (not four).
- **Shadows:** bush and rock (small dressing, with grass, flowers and mushrooms already off) and the instanced small town props cast none now; trees, boulders, buildings, hunters and enemies keep theirs.
- **Tint blocks:** `EnemyView` (aura glow and guard plate each frame, bow and aim line once), `GearLooks` and `TravelLooks` reuse one block each; `SetPropertyBlock` copies it, so each use clears and refills it. (`SpeciesLooks` is gone since ticket 155.)
- Tests: `RenderHeadroomTest`. The continent was rebuilt so its buildings carry the LOD groups.
- Where to measure: development build, Profiler, a Continent town with many buildings in view and a full gate fight, before (git stash or the previous commit) and after.
