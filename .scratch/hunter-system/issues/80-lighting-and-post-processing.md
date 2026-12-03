# 80: Lighting and post-processing pass

**What to build:** Make today's greybox look intentional without new models. Do it with lighting, post-processing and material tuning only, so every scene (hub, overworld, gates, the raid) has a mood instead of flat default lighting. This is the free first step before buying or making real art. It stays inside the flat-shaded low-poly style (ADR 0002) on URP. The overall mood is **warm and moody**.

**Read first:** ADR 0002. `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 169)

- [x] One shared post-processing look on a global Volume: tonemapping, warm colour grading, gentle bloom, light vignette. Motion blur, film grain, lens distortion and chromatic aberration stay off.
- [x] Ambient occlusion (URP SSAO renderer feature) on `PC_Renderer`, so the bases of shapes sit on the ground
- [x] Shadow tuning in `PC_RPAsset`: distance, cascades and soft shadows sized to the camera, with no shimmer when the camera moves
- [x] Anti-aliasing on (MSAA or SMAA); edges are clean on the hard facets
- [ ] Hub and overworld: golden low sun, soft warm ambient, light distance fog (the warm ambient and the fog are done; the sun is still the day-night clock's, see the comment)
- [x] A gate names a lighting mood asset (sun, ambient, fog, Volume overrides) as data; changing it is one field, with no scene editing. Ticket 77's theme kits can reuse these moods later.
- [x] A mood for each gate now, all within the warm and moody look: Goblin Warren, Thornwood Hollow, the class trials (one shared mood is fine) and the Goblin King raid. Gates feel darker and closer than the hub and overworld, and fights stay easy to read.
- [x] Materials tuned so the flat colours read well under the new lighting: smoothness and metallic set on purpose, not left at default
- [x] Glow where it helps gameplay: skill effects, Legendary gear (`LegendaryGlow`) and gate portals use emission so bloom picks them up
- [x] A Graphics Quality option (Low / Medium / High) in the settings menu, saved between sessions:
  - High: everything above
  - Medium: SSAO off, shorter and lower-resolution shadows
  - Low: also bloom off and lower render scale
  - The default is High on PC and Low on mobile, and changing it takes effect without a restart
- [x] ~~`Mobile_RPAsset` still runs~~ not needed: it is a PC game (developer, 2026-11-25); the asset is left as it was and no level uses it
- [ ] No large frame-time cost on High: compare before and after in the arena with a full party and many enemies, and record the numbers in a comment
- [ ] Before/after screenshots of the hub, the overworld, each gate and the raid in a comment

## Where to work

- Render settings: `Assets/Settings/` (`PC_RPAsset`, `PC_Renderer`, `DefaultVolumeProfile`)
- Scene setup: `Assets/Editor/GreyboxSceneBuilder.cs`, `Assets/Editor/Overworld/GreyboxSceneBuilder.Continent.cs`
- Materials made in code: `Game/GreyboxVisuals.cs`, `Game/GearLooks.cs`, `Game/PlayerView.cs`, `Game/LegendaryGlow.cs`
- There is no settings menu yet: put the Graphics Quality option in the Escape menu (`Game/EscapeMenu.cs`) and keep it in `PlayerPrefs`

## Notes

Context: `Assets/Settings/` holds `PC_RPAsset` (HDR on, MSAA off, 2048 shadow map, 50 m shadow distance), `DefaultVolumeProfile` and the template's `SampleSceneProfile`. Visuals are built from primitives in code (`GreyboxVisuals`, `GearLooks`, `PlayerView` and others), so material changes may land in code as well as in the material assets under `Assets/Art/`.

## Comments

**2026-11-17 (developer, recorded by agent):** Decided in triage:
- **Mood:** warm and moody.
- **Per-gate lighting:** each gate gets its own lighting mood now, not after the theme kits.
- **Quality setting:** add a Low / Medium / High graphics option to the settings menu.

**2026-11-25** (Claude)

*Built.*
- **Shared look:** `Resources/WarmMoodyLook` (a Volume Profile): ACES tonemapping, a warm colour filter with a little more contrast and saturation, gentle bloom (0.4, threshold 1), a light vignette (0.22). Nothing else is in it, and a test checks that motion blur, film grain, lens distortion and chromatic aberration are not. `LightingDirector` (installs itself in every scene, nothing to add to a scene) keeps one global Volume with a copy of it.
- **Render settings** (made by `Hunter System > Rendering > Set Up Warm Look`, `RenderLookSetup`): High (`PC_RPAsset`) has 4x MSAA (it had none), 90 m of soft shadows in four cascades (50 m before) and SSAO on `PC_Renderer` (it was already there; strengthened to intensity 0.5, radius 0.4). The template's cascade splits and enclosing-sphere cascades are kept (they are what stops shimmer as the camera moves).
- **Moods as data:** `LightingMoodAsset` (sun, ambient, fog, and nudges to exposure, saturation, bloom and vignette), `GateDefinitionAsset.LightingMood` (one field), `GateDefinition.MoodId`, `GameContentAsset.LightingMoods`. Five moods in `Assets/Data/LightingMoods`: Overworld (soft warm ambient, a light haze), Goblin Warren and Thornwood Hollow (dark, close fog, torchlight and green-grey), Class Trial (shared by the 16 trials) and Battlefield (a low red sun). Each gate got its mood once. In a gate the mood sets the sun, ambient and fog; outside, the day-night clock keeps the sun and the overworld mood sets the ambient and fog (`DayNightLight` takes the ambient light again when you come out of a gate).
- **Materials:** every greybox material has smoothness 0.15 (0.08 for floors and walls) and metallic 0, set by `RenderLookSetup.ApplyMaterialLook` (also in the builder's material helper). The skill effect, portal and active-checkpoint materials emit in their own colour (x1.6); skill effects add that glow to their per-effect tint; a worn Legendary piece pulses gold with its light.
- **Graphics Quality:** `Escape > Graphics: High (click for Low)` cycles Low, Medium, High at once, kept in PlayerPrefs, High by default. Low, Medium and High are now the project's three Unity quality levels (the old Mobile and PC ones are gone: it is a PC game), each with its own pipeline asset: Medium has SSAO off, 35 m of shadows in two cascades at 1024; Low also has no MSAA, render scale 0.75, 20 m of one cascade at 512, and the director turns bloom off. The `URP` assets are `PC_Medium_RPAsset`, `PC_Low_RPAsset` and `PC_Medium_Renderer`.

*Found by a test.* Copying a Volume Profile with `Instantiate` shares its effects with the asset, so a mood's nudges would have written into the saved look; the director now copies each effect.

*Not done, and why.*
- **Golden low sun:** outside a gate the sun is the day-night clock's (ticket 141): its colour is white-warm at noon and orange only at dawn and dusk. A golden low sun all day would change that ticket's design, so I left it; the hub and overworld get the warm ambient and haze. Say if you want the clock's colours warmed.
- **Frame time** on High (before and after, in the arena with a full party): not measured. Batch mode has no graphics, and I could not run the editor's Game view.
- **Before and after screenshots** of the hub, overworld, each gate and the raid: none. Same reason. Everything above is tested as settings and values (`LightingTest`, 11 tests), not looked at, so how the look reads (bloom strength, the fog colours, how dark the warren is) needs your eyes, and the numbers are all in the mood assets and the look to tune.

*Tests.* New `LightingTest` (11). EditMode and PlayMode pass.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 169. Its open boxes (the frame time, the screenshots, and whether to warm the day clock's sun) need a person at the editor and are part of the play-test.
