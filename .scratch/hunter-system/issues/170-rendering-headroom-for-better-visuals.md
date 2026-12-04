# 170: Rendering headroom for better visuals

**What to build:** Make the game cheaper to draw, so that better visuals (real art, more detail, richer lighting) fit in the same frame time. Five changes, in order of value. Each can land on its own. Found by looking over the render setup on 2026-12-04, at the developer's request ("is there any optimisation it can have if we increase the visuals").

**Read first:** `docs/agents/working-a-ticket.md`, ticket 80 (lighting and the Low / Medium / High levels), ticket 49 (overworld dressing), ticket 87 (instanced town props).

**Blocked by:** none

**Status:** ready-for-agent

- [ ] **GPU Resident Drawer on.** It is off (`m_GPUResidentDrawerMode: 0`) in every pipeline asset. Turn it on with GPU occlusion culling for Medium and High (and Low if it pays), and set Project Settings > Graphics > BatchRendererGroup variants to Keep All so the build keeps its shaders. The renderers already use Forward+, which it needs. The about 2,400 buildings that `EnvironmentView.PlaceBuildings` makes are one `MeshRenderer` each today; this batches them by mesh. Renderers with a `MaterialPropertyBlock` fall back to the ordinary path: that is fine, but check nothing breaks (characters, enemies, effects, the Legendary glow)
- [ ] **Static flag that works, or remove it.** `go.isStatic = true` in `EnvironmentView.PlaceBuildings` is set at runtime, which does nothing for batching. Remove it once the Resident Drawer handles buildings (or use `StaticBatchingUtility.Combine` if the drawer is left off on a level)
- [ ] **Buildings get a draw distance and a far version.** Scattered nature stops at each kind's draw distance, but every building is drawn whole out to the camera's 2.5 km far plane. Give each building kind (data on `EnvironmentAsset`) a draw distance and an optional simpler far mesh (a `LODGroup`, or a box-like stand-in from the builder for now, labelled "AI"), and make the cut-off scale with the graphics level. Castles and walls may keep a long reach so towns read from afar
- [ ] **Upscaling with STP.** Low draws at 75% and stretches the picture. Use URP's Spatial-Temporal Post-processing (STP) on Low and Medium at about 67 to 75%, with MSAA off where STP is on (STP does its own anti-aliasing). High stays at 100%, with STP as an option if it looks as good as MSAA
- [ ] **Shadows spent carefully.** High draws four cascades at 2048 to 90 m. Turn shadow casting off for small dressing kinds (grass, small rocks, small town props: `castShadows` on each kind) and try three cascades on High. Keep shadows on trees, buildings, hunters and enemies
- [ ] **No new tint blocks each time.** `EnemyView`, `GearLooks`, `SpeciesLooks` and `TravelLooks` make a `new MaterialPropertyBlock()` each time they tint something. Keep one per object and reuse it, as `BodyTint`, `LegendaryGlow`, `RaidView` and `SkillEffectsView` already do
- [ ] Tests: EditMode tests that every pipeline asset has the Resident Drawer setting the ticket picks, that a building kind past its draw distance is not drawn (or its far version is), and that Low and Medium use STP with MSAA off. Both suites still pass

## Notes

- **Measure before and after.** Frame time has never been measured (ticket 169 asks for it). Batch mode has no graphics, so an agent can't measure it. Leave a comment saying where to look: a development build with the Profiler, in a town on the Continent with many buildings in view, and in a full gate fight. The developer records the numbers before and after on ticket 169.
- The far terrain (one coarse mesh per tile, swapped for a detailed one near players) and the instanced trees and town props are already efficient; they are not part of this ticket.
- If the Resident Drawer misbehaves with the overworld's streaming or the gate scenes, leave it off and say why; the other boxes still stand.

## Comments
