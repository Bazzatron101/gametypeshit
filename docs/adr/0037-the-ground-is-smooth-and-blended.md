# 0037: The ground is smooth-shaded and blended; everything else stays flat

**Status:** Accepted (2026-12-07). Changes ADR 0002 for the overworld's ground only.

## Context

Ticket 173 asked for finer ground (1 m cells near, 4 m far) and a more natural look: blended ground, ground cover,
varied nature and softer shading. ADR 0002 made every face flat: the ground was a mesh where every triangle had its own
three vertices and one face normal, coloured by one material per surface kind (grass, rock, sand, road). At 1 m cells a
faceted ground reads as noise, and a hard edge between two materials draws a jagged line across every slope.

## Decision

- **The overworld's ground is smooth-shaded.** `GroundMesh` builds one vertex per sample with a normal from the heights
  round it, so light falls across the hills in gradients.
- **Its colour is blended per vertex.** Grass, dry grass, dirt, rock, sand, mud, road and the trodden ground under a
  building blend by slope, height above the sea, distance to a river or lake, roads and the region (a tint per region,
  faded between them), with a little colour noise. The look is data: `EnvironmentAsset.GroundLook`.
- **Two placeholder shaders of our own** (`Assets/Art/Shaders`, labelled AI): `Ground_AI` (vertex colour, lit) and
  `Foliage_AI` (a base colour that varies a little per plant, and wind sway by height). Both have forward, shadow, depth
  and depth-normals passes. Rivers and lakes keep the water material.
- **What stays flat-shaded (ADR 0002 unchanged):** characters, enemies, pets, buildings and their interiors, town props,
  trees, rocks, ground cover and every model under `Assets/Art/Models/`. The trees, grass and crops use the foliage shader
  but keep their flat facets (their meshes have split vertices).
- **The ground's tiles are not drawn by the GPU Resident Drawer** (ticket 173's see-through bug): each carries a property
  block, which the drawer leaves out. Buildings and nature keep the drawer.

## Consequences

- A custom shader now needs keeping in step with URP: a URP upgrade must be checked against `HunterLitPasses_AI.hlsl`
  (its forward pass uses `UniversalFragmentPBR`, its shadow pass `ApplyShadowBias` and `ApplyShadowClamping`).
- The per-surface materials (`Overworld_Grass` and the rest) are only a fallback when a scene has no ground material.
- Swapping in real ground textures later means a new ground shader that blends textures by the same weights; the
  weights' rules stay in `GroundMesh.ColourAt`.
