# 74: Top-down gate view in the editor

**What to build:** An editor window that draws a gate from above while you edit it: rooms, doorways, encounters, checkpoints, the boss, and room features, so you can see a gate's shape without playing it. Split from ticket 71.

**Blocked by:** 73: Gate layouts that turn, branch and loop

**Status:** ready-for-human (in Unity, open Hunter System > Gate Layout and click Goblin Warren in the Project window: it should show its nine rooms in a line, goblins in green, the Warlord, three checkpoint rings and the entrance. Then on Thornwood Hollow try the doorway recipe from ticket 73 and watch the drawing turn as you edit; give a doorway a wrong label to see the red outline and the problem listed underneath. Undo afterwards)

- [x] Pick a gate and see its layout from above, updating as you edit its assets
- [x] Shows rooms, doorways, enemy spawns (coloured by race, ticket 63), checkpoints, the boss and room features (room features do not exist yet; ticket 76 adds them to the drawing)
- [x] Shows the content check's problems on the drawing (for example a red room that can't be reached)
- [ ] For a shuffled farming gate (ticket 78), a button rolls a new layout to preview (moved to ticket 78: there is nothing to shuffle yet)
- [x] Editor-only: nothing ships in the game build

## Comments

**2026-11-18 (agent):** Built.
- **The window:** Hunter System > Gate Layout (`GateLayoutWindow`, editor assembly only).
  - Pick a gate in its field, or select one in the Project window ("Follow selection" is on by default).
  - It redraws ten times a second, so Inspector edits show as you make them, saved or not.
  - +X is right; +Z (away from the entrance) is up. Scroll to zoom, drag to pan, **Fit** to reset.
  - Click a room to highlight its room piece and encounter in the Project window.
- **What it draws:**
  - rooms, labelled with their name and encounter; side rooms in blue; turned rooms marked
  - doorway floors
  - spawns as dots in their race's colour, with a red ring when outside their room
  - the boss, larger and named
  - checkpoint rings at their real radius, and the entrance
- **Problems:** the content check's problems are listed under the drawing, and the rooms they are about are outlined in red. A room that cannot be placed is drawn in dark red, in a row below the gate.
- **How:**
  - `GatePicture` (editor) works out the drawing from the gate's assets. It uses the game's own layout step through a new `GateLayout.Sketch`, which places what it can and never throws for a broken gate.
  - Problems now carry the rooms they are about (`GateProblem`). `GateCheck.Find` and `GateLayout.Find` return them; the string lists are unchanged.
  - The sketch is in the simulation assembly beside the layout step, so the drawing can never disagree with the game. It is a few small methods; the window itself does not ship.
- **Moved on:**
  - Room features don't exist yet: ticket 76 should draw them here.
  - The shuffle preview button belongs with ticket 78. Both tickets have a note.

**Evidence:**
- 5 new `GatePictureTest` tests:
  - a gate that turns: placement, race colour, spawn, checkpoint and entrance
  - a boss drawn apart from the spawns
  - a broken gate: overlap, an unreachable room lined up below, a spawn outside its room, and problem rooms marked
  - a gate with no rooms
  - every gate in the game draws with no problems
- **EditMode:** 997 of 997 pass. **PlayMode:** 46 of 46 pass.

Not verified: nobody has opened the window. Tests run without graphics, so how it looks (colours, labels, zoom and pan) is unchecked.
