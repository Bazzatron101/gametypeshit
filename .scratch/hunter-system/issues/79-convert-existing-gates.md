# 79: Rebuild today's gates from the new pieces

**What to build:** Convert today's 19 gates (Goblin Warren, Thornwood Hollow, the 16 class trials, the Goblin King raid) to the new pieces: rooms plus encounters, the new layout, shapes, features and theme kits. Split from ticket 71.

**Read first:** ADR 0025, ADR 0023. `docs/agents/working-a-ticket.md`.

**Blocked by:** 72, 73, 75 (and 76, 77 for features and looks)

**Status:** ready-for-agent

- [ ] Every gate uses encounters and the new layout description; the straight-line-only code path is removed once none use it
- [ ] Goblin Warren and Thornwood Hollow get turns, a side room and features; the class trials stay short and simple
- [ ] The Goblin King raid keeps its crystal and shelter phases (ADR 0023) working in the new layout
- [ ] Each gate gets a theme kit
- [ ] Every gate passes the content check; existing gate tests still pass
- [ ] A playtest note for each changed story gate

**Heads-up:** the Goblin King raid is now the Battlefield, a normal gate (ticket 111). Convert it as the Battlefield if 111 has landed; otherwise convert it as it is and note that in your closing comment.

## Where to work

- Gate data: builder gate data in `Assets/Editor/GreyboxSceneBuilder.cs`, `Assets/Data/Gates`, `Assets/Data/Rooms`, `Assets/Data/Encounters`
- Layout code: `Simulation/GateLayout.cs`
- Tests: `GatePlaythroughTest`, `GateLayoutTest`, `RaidTest`
