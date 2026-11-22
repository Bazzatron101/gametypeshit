# 132: Fuse scrolls at the scribe

**What to build:** A scribe in towns fuses two particular scrolls into a scroll for a new, stronger skill. Pairs are hidden and found by trying. From the developer, 2026-11-19: "players can combine selected scrolls together to make a more powerful scroll"; different skills fuse.

**Read first:** ADR 0029, ADR 0026. `docs/agents/working-a-ticket.md`.

**Blocked by:** 113: Skills come from scrolls; 129: Ore and special materials in dungeons

**Status:** ready-for-agent

## Decided

- **A scribe in each guild town** does fusions (developer, 2026-11-22): a new NPC.
- Only **scrolls in the bag** can be fused, never known skills (developer, 2026-11-22).
- Fusions are data: two scroll ids, the result scroll, **a dungeon material as catalyst** (developer, 2026-11-22), and the result's **own lock, set per fusion** (developer, 2026-11-22).
- **Pairs are hidden and found by trying** (developer, 2026-11-22). The player picks two scrolls and a catalyst:
  - on a listed pair with its catalyst: both scrolls and the catalyst are used, the result scroll is given, and the fusion is recorded as found;
  - on any other combination: **the catalyst is lost, the scrolls are kept** (developer, 2026-11-22).
- Found fusions are listed at the scribe afterwards, with what they need.
- A fused skill is a normal skill asset, stronger than either part, usually mixing their tags.

## To build

- [ ] `FusionDefinition` (scroll A, scroll B, catalyst material, result scroll); asset, content list, config
- [ ] Scribe NPC in guild towns (placeholder look labelled "AI"), press E to open
- [ ] A fuse command; the host checks the items; success and failure as above; deterministic
- [ ] Each character keeps found fusion ids; save it
- [ ] The scribe screen: pick two scrolls and a material, Fuse; a list of found fusions
- [ ] First fusions: two per class (16), each with a new skill in the builder's skill data and its scroll
- [ ] Tests: a listed pair fuses and is recorded; an unlisted try loses the catalyst only; order of the two scrolls doesn't matter

## Where to work

- Scrolls: ticket 113's `ScrollDefinition`; skills in `Assets/Editor/GreyboxSceneBuilder.cs` (`SkillData`)
- NPCs and towns: `Game/Overworld/TownPlanner.cs`, `Assets/Editor/Overworld/ContinentLayout.cs`
- Screen: model on `Game/ShopPanel.cs`
