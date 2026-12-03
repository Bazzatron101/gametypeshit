# 79: Rebuild today's gates from the new pieces

**What to build:** Convert today's 19 gates (Goblin Warren, Thornwood Hollow, the 16 class trials, the Goblin King raid) to the new pieces: rooms plus encounters, the new layout, shapes, features and theme kits. Split from ticket 71.

**Read first:** ADR 0025, ADR 0023. `docs/agents/working-a-ticket.md`.

**Blocked by:** 72, 73, 75 (and 76, 77 for features and looks)

**Status:** done (play-test moved to ticket 166)

- [ ] Every gate uses encounters and the new layout description; the straight-line-only code path is removed once none use it
- [x] Goblin Warren and Thornwood Hollow get turns, a side room and features; the class trials stay short and simple
- [x] The Goblin King raid keeps its crystal and shelter phases (ADR 0023) working in the new layout
- [x] Each gate gets a theme kit
- [x] Every gate passes the content check; existing gate tests still pass
- [ ] A playtest note for each changed story gate

**Heads-up:** the Goblin King raid is now the Battlefield, a normal gate (ticket 111). Convert it as the Battlefield if 111 has landed; otherwise convert it as it is and note that in your closing comment.

## Where to work

- Gate data: builder gate data in `Assets/Editor/GreyboxSceneBuilder.cs`, `Assets/Data/Gates`, `Assets/Data/Rooms`, `Assets/Data/Encounters`
- Layout code: `Simulation/GateLayout.cs`
- Tests: `GatePlaythroughTest`, `GateLayoutTest`, `RaidTest`

## Comments

**2026-11-24** (Claude)

*Built.* The Goblin Warren and Thornwood Hollow are now doorway layouts, rebuilt once by `GreyboxSceneBuilder.GateRebuild.cs` (a gate that already has doorways is left to the Inspector).
- Warren: entrance, corridor, den (pillars), a turn east through a corridor lying east-west to the guard room (a spike trap), north through a corridor to the great hall (two pillars), the antechamber and the Warlord. A larder with a chest is a side room off the hall's west side. Room numbers 0-8 are unchanged; the larder is room 9.
- Thornwood Hollow: entrance, a turn east through a lying corridor into the hollow den (two pillars, a spike trap), and a root cellar with a chest off its north side.
- The class trials stay short and straight, as the ticket asks. The Battlefield (the old raid) was not touched; `RaidTest` and the Battlefield playthrough still pass, so its crystal and shelter phases work.
- Every gate now has a theme kit: Thornwood Hollow the beast cave, all others (warren, cellar warren, battlefield and the 16 trials, which fight goblins) the goblin warren.

*Decided.* The new rooms are warren-specific copies (`Warren Den`, `Warren Guard Room`, `Warren Great Hall`, `Hollow Den` and so on), so the shared rooms the trials use keep no features. The copies carry the ore veins their old versions had, so every gate keeps its two or three. The den's pillars sit off the line between its two doorways: bots got pinned on pillars that stood on it (found by `ExperiencedTeammatesPlayBetterThanRookies`). Tests that assumed the boss room is last (`GateSceneTest`, `HubSceneTest`) now look it up, and `TheKitChainsIntoTheFirstGate` checks reachability instead of a straight line once a gate has doorways.

*Not done.* The first box stays open: the straight-line path in `GateLayout` (`PlaceInALine`) is still used by many tests and tools that build gates without doorways, so removing it is a separate clean-up. The playtest box is open too: bots clear both gates in the tests, but nobody has walked them. Things to look at: whether the turn east at the den reads as a turn, whether the trap is fair in the guard room, and whether the larder is easy to find.

*Tests.* EditMode 1252 and PlayMode 56 pass.

**2026-12-03** (Claude, from ticket 150's code review): the first box's "straight-line-only code path is removed once none use it" will not come true as things stand. The 16 class trials, the Cellar Warren and the Battlefield have no doorways on purpose (this ticket kept the trials short and straight), so `GateLayout`'s straight line (`PlaceInALine`, `IsStraightLine`) is in use and stays; many tests build gates that way too. If the trials should also get doorway layouts, that is a new ticket; otherwise the box can be dropped.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166. The first box is dropped, as the 2026-12-03 comment suggests: the class trials, Cellar Warren and the Battlefield stay straight on purpose, so the straight-line path stays. If the trials should get doorway layouts, that is a new ticket.
