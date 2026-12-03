# 76: Room features

**What to build:** Reusable things to place in rooms, each its own data piece: cover/pillars, traps/hazards, chests, and ledges/stairs. Split from ticket 71. Build in that order; each can land on its own.

**Read first:** ADR 0025, ADR 0006, ADR 0007. `docs/agents/working-a-ticket.md`.

**Blocked by:** none (parent: 71). Ledges/stairs use the ground model from ticket 37 (done)

**Status:** done (play-test moved to ticket 166)

- [x] A room lists its features with a position (and turn); features are reusable assets
- [x] **Cover/pillars:** block movement, and block enemy shots (pairs with the goblin archer, ticket 64)
- [x] **Traps/hazards:** spikes, fire floors, swinging blades; each telegraphs before it hurts, so it can be dodged; it can hurt enemies too
- [x] **Chests:** opened by a player; each player gets loot from the gate's drop list (ticket 61), personal loot as the spec says
- [x] **Ledges/stairs:** height changes inside a room that players and enemies walk up and down; a jump can reach a low ledge
- [x] Snapshots and co-op carry feature state (a trap mid-swing, an opened chest); the host decides hits and loot
- [ ] Bot teammates walk round cover and avoid live traps
- [x] New looks are placeholders labelled "AI"
- [x] Tests cover each feature, its telegraph, and snapshots

## Where to work

- Room data: `Game/RoomPieceAsset.cs`, `Simulation/Gate.cs`
- Hits and telegraphs: `SimulationWorld.Bosses.cs` (telegraphs), `Game/BossTelegraphView.cs`
- Chest loot: `SimulationWorld.Gate.cs` (`GrantDraw`)
- Bots: `Netcode/BotBrain.cs`, `Simulation/GroundPath.cs`
- Tests: `GateRulesTest`, `ArcherTest` (shots blocked by cover), `SimulationSnapshotTest`

## Comments

**2026-11-18 (agent, from ticket 74):** The gate layout window (Hunter System > Gate Layout) should draw room features too: add them to `GatePicture` and draw them in `GateLayoutWindow`.

## Comments

**2026-11-24 (agent):** Built, except the cover half of the bots' box.
- Data: a room lists `RoomFeature`s (`Simulation/RoomFeatures.cs`; `RoomPieceAsset` has the list for the Inspector): kind, place from the room's centre (turned with the room), and the numbers each kind needs. Pieces are reusable across gates like the rest of the kit.
- Cover: a pillar the ground model treats as blocked, so walking and enemy movement stop at it and slide along its edge, and any line (an archer's or spitter's shot, `ReachAlong`) stops at it. Traps: a cycle of rest, warning, hurting (all seconds, set per trap), damage twice a half second to hunters and enemies alike in its circle; a dodge's invulnerability or being in the air protects hunters; a kill is credited to the nearest hunter. Its phase is a fixed function of the world tick and the trap's place, so every machine agrees and a snapshot needs nothing extra. Chests: E near one opens it once per hunter for that hunter's own draw from the gate's drop list (scrolls come only from clears, as before); refused while any enemy of that room still stands; opened chests are saved per floor in snapshots. Ledges and stairs: `FloorGround` now has raised floors and ramps; a step up of 0.6 m or less is walked (stairs), taller sides stop anyone not already in the air, and a jump (0.9 m) gets onto a ledge up to about 1.5 m. Enemies walk stairs and are stopped by the sheer side.
- Views: `RoomFeatureView` draws placeholder shapes named with the AI suffix (pillars, trap discs that go amber then red, chests that go dark once you have opened them, ledges, stair steps) and says "Press E to open the chest". The gate layout window (Hunter System > Gate Layout) draws features too (`GatePicture`).
- Content check: a feature must lie inside its room, and a trap must warn before it hurts, a pillar or trap needs a radius, a ledge or stairs a size and height (`GateCheck`).
- Bots: teammates step out of a live trap and turn aside to go round one ahead of them (`CompanionBrain.AvoidTraps`). **Open:** they do not plan a way round cover: they slide along a pillar as anyone does, so a wide wall of cover can hold one back. A planned route would come from the ground path code; leave a note if you want it.
- Not done: no room piece in the game uses a feature yet, since where to put them is a design choice; add them to a piece in the Inspector. Not checked by hand: the look of the placeholders in a real gate.
- Tests: `RoomFeatureTest` (pillar blocks and slides, shots stop, a trap's rest/warning/hurt cycle, no harm from a warning or outside, hurts enemies, same phase after a snapshot, chest once per hunter and guarded, chest kept in a snapshot, ledge and jump, tall ledge, stairs up and down, enemies on stairs and ledges, features turn with the room, the content check, bots and traps). EditMode 1229 and PlayMode 55 pass.

**2026-12-04 (developer, recorded by agent):** Yes to the planned route round cover: ticket 159.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166. Its open box (bots go round cover) is ticket 159.
