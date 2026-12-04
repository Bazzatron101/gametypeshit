# 162: The places you helped change, and later scenes say so

**What to build:** Doing a side quest changes the world: later story scenes change their lines, and the people helped and their towns change. Not doing it leaves them as they were. Split from ticket 53; its 2026-11-17 comments hold the developer's decisions.

**Read first:** `docs/agents/working-a-ticket.md`, tickets 53, 161 and 91 (town development), ADR 0009.

**Blocked by:** 161: Side quests, and the first one

**Status:** ready-for-human (Do the first side quest, then reach D rank: the promotion scene has an extra line only a helped world hears, and the village by the Hollow has grown and its person stands elsewhere)

- [x] A text scene's line can depend on whether a side quest was done (data on the scene: a line for done, a line for not done, or a line shown only if done). Scenes with no such lines are unchanged
- [x] A side quest can change its town or person when done (data): for example the person it helped stands somewhere new and says something else, or the town gains development points (ticket 91's `AddTownDevelopment`) or a prepared change
- [x] The first side quest (ticket 161) uses both: one later scene changes a line, and its village shows it was helped
- [x] Guests see the changes in the host's world (snapshots)
- [x] Never said outright: nothing tells the player what they skipped (ticket 53)
- [x] Words are blank "write me" markers for the developer (ADR 0009)
- [x] Tests: a scene shows the done line only after the quest; the village changes after the quest and not before; both survive a world save and reach a guest

## Comments

**2026-12-04 (agent):** Built (ADR 0035 covers it with 161). Both suites pass.
- **Scenes:** a text scene line has two optional fields, `ifQuestDone` and `ifQuestNotDone` (a side quest id); `TextScenePlayer.ReadLines` leaves out a line whose condition is not met. Scenes with no such fields read as before. The D-rank promotion scene gained one line, heard only by a world that did the first quest (a blank marker). Which later scene carries the first quest's line is my pick; the developer can move it.
- **Places and people:** a quest helps the village it names or, by default, the village nearest the gate its giver is near. When done: that village gets `rewardTownPoints` development points (6 for the first, enough for its first growth step by the town levels in ticket 91, so it shows the way any grown town does), and the giver stands somewhere new (in the village's heart rather than at its edge) with a different thing to say (its thanks text, a blank marker, shown when the hunter walks up). Not done: nothing changes.
- **Guests** see all of it: the quest states and town points are in snapshots, and the scene lines read the guest's copy of the world.
- Not checked by hand: how the grown village looks, and where the figure stands in the real continent.
