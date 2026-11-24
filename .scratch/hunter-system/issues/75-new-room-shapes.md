# 75: New room shapes

**What to build:** Room pieces in more shapes than plain rectangles: for example L-shapes, round chambers, and long halls with side alcoves. Split from ticket 71.

**Read first:** ADR 0025, ADR 0006. `docs/agents/working-a-ticket.md`.

**Blocked by:** 73: Gate layouts that turn, branch and loop

**Status:** ready-for-human (open Hunter System > Gate Layout and add the L Room, Round Chamber, Alcove Hall and T Junction pieces to a gate to see them; walk one in a run)

- [x] A room's floor can be made of several rectangles (L-shapes, alcoves) or a circle, as data
- [x] A room says where its doorways are, so the layout step (ticket 73) can join it
- [x] The simulation's ground (ticket 37) keeps players and enemies inside the shape
- [x] At least four new pieces: an L-room, a round chamber, a hall with alcoves, and a T-junction for branches
- [x] Gate geometry is still built from data at run time; new looks are placeholders labelled "AI"
- [x] Tests cover containment in each shape and doorways lining up

## Where to work

- Room pieces: `Game/RoomPieceAsset.cs`, `Simulation/Gate.cs`, `Simulation/GateLayout.cs` (doorways and placement)
- Containment: `Simulation/Ground.cs`, `SimulationWorld.Ground.cs`
- Editor view: `Assets/Editor/GateLayoutWindow.cs`, `GatePicture.cs`
- Tests: `GateLayoutTest`, `GroundTest`

## Comments

**2026-11-24 (agent):** Built. A room's box (`Width` by `Length`) is still what the layout places and joins; inside it, `RoomDefinition.Shape` says what floor there is: the whole box (as before), a circle as wide as the box's shorter side (`Round`), or the union of `Parts`, rectangles from the room's centre that turn with it (`Parts`). Floors are as data on a room piece (`RoomPieceAsset` shape and parts). `GateLayout.Floors` holds each room's floor in the world, and `FloorGround` is built from them (rectangles plus circles), so players and enemies are kept inside the shape and shots stop at its walls; `GateLayout.WallPieces(room)` gives the room's walls (the outline of the union, a ring of 24 short pieces for a circle) with the doorways' openings cut out, and `GateView` draws a shaped room's floors and those walls from it. A round room gets a thin apron of floor at each doorway so the curve leaves no gap at the way in.
- A room says where its doorways are: the gate's doorways (ticket 73) stay as they are, and the content check now refuses one that opens onto bare wall (its opening not on the shape's floor), a part that sticks out of its box, a Parts room with no parts, and a part with no size.
- Four new pieces, made by the builder: L Room (16 by 16: a bar along the south and a column up the west end), Round Chamber (14 across), Alcove Hall (18 by 20: a hall 10 wide with four alcoves), T Junction (18 by 16: a bar across the north and a stem going south, for branches). They are unused by any gate until you put them in one. No art: floors and walls are the same flat boxes (and a disc) as the other rooms.
- Decided: a doorway into a Round room is on a side's middle; shifted far off the middle it would meet the curve too far from the wall and the content check does not catch that yet. Spawns, checkpoints and features are placed from the box's centre and kept in the box, not on the shape's floor, so keep them on the floor yourself; the ground pushes anyone off the void to the nearest floor.
- Editor view: the Gate Layout window draws a shaped room's floor over a dimmed box.
- Tests: `RoomShapeTest` (floor and no floor in the L, round, alcove and T; the walls push people back inside; a doorway on the floor lines up and one over the L's empty corner is refused; parts that stick out or are missing; walking through a doorway into a round chamber with no gap; the outline's length; a turned room turns its shape; the four pieces exist). EditMode 1240 and PlayMode 55 pass.
