# 132: Fuse scrolls at the scribe

**What to build:** A scribe in towns fuses two particular scrolls into a scroll for a new, stronger skill. Pairs are hidden and found by trying. From the developer, 2026-11-19: "players can combine selected scrolls together to make a more powerful scroll"; different skills fuse.

**Read first:** ADR 0029, ADR 0026. `docs/agents/working-a-ticket.md`.

**Blocked by:** 113: Skills come from scrolls; 129: Ore and special materials in dungeons

**Status:** ready-for-human (in the hub, find the scribe beside the chest (left of the store); press E; give yourself scrolls in the arena and try Rending Slash + Ground Slam + Iron Ore)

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

- [x] `FusionDefinition` (scroll A, scroll B, catalyst material, result scroll); asset, content list, config
- [x] Scribe NPC in guild towns (placeholder look labelled "AI"), press E to open
- [x] A fuse command; the host checks the items; success and failure as above; deterministic
- [x] Each character keeps found fusion ids; save it
- [x] The scribe screen: pick two scrolls and a material, Fuse; a list of found fusions
- [x] First fusions: two per class (16), each with a new skill in the builder's skill data and its scroll
- [x] Tests: a listed pair fuses and is recorded; an unlisted try loses the catalyst only; order of the two scrolls doesn't matter

## Where to work

- Scrolls: ticket 113's `ScrollDefinition`; skills in `Assets/Editor/GreyboxSceneBuilder.cs` (`SkillData`)
- NPCs and towns: `Game/Overworld/TownPlanner.cs`, `Assets/Editor/Overworld/ContinentLayout.cs`
- Screen: model on `Game/ShopPanel.cs`

## Comments

**2026-11-24 (agent):** Built. `FusionDefinition` (scroll A, scroll B, catalyst material, result scroll) and `ScribeDefinition` (`Simulation/Fusions.cs`), assets `FusionAsset` and `ScribeAsset`, lists on the content asset and config. A fuse command (`fuse:A:B:catalyst`, on the sell command's text like the chest) is checked by the host: at a scribe, out of a gate, both scrolls in the bag (two copies if the same) and one catalyst. A listed pair (either order) with its catalyst uses both scrolls and one catalyst, gives the result scroll and records the fusion; any other combination loses the catalyst only. Event `FusionAttempted`; found fusions are in the character save (version 16) and snapshots. The scribe's screen (E, `ScribePanel`): pick two scrolls and a material, Fuse, plus the found list. The world refuses a fusion naming an unknown scroll or material, or the same trio twice.
- Content: 16 fusions, two per class, each a new skill (`fused-...`) made by the builder from its two parents (first parent's shape, better numbers raised 40 %, both parents' tags, a longer cooldown; first guesses). The result scroll is locked to the fusion's classes (the Shadow Volley is the rogue's and archer's), is Epic and is never in a drop list. Catalysts are dungeon materials (iron, steel, starmetal, wolf pelt, boar tusk, bone dust, rotten ichor, goblin trinket, mermaid pearl, fish scale, dragon scale). Bot teammates do not learn fused skills.
- Decided: the scribe stands in the hub's guild town beside the chest, drawn as a placeholder pillar with an existing material (no new art). The overworld's guild towns do not exist yet (ticket 89), so they get a scribe when it lands. "Hail of Arrows" was taken by a specialty skill, so that fusion is "Arrow Deluge".
- Tests: `FusionTest` (a listed pair fuses and is recorded, order does not matter, an unlisted try and a wrong catalyst lose the catalyst only, missing items or away from the scribe do nothing, saves and snapshots, bad data refused); the codec test covers the event; the content check allows a scroll that only a fusion makes. Not checked by hand: the scribe's screen.
- EditMode 1147 and PlayMode 52 pass, except `SpreadOutStressTest`'s speed limit (1.1 ms against 1.0), which also fails at the commit before this work on this machine.
