# 162: The places you helped change, and later scenes say so

**What to build:** Doing a side quest changes the world: later story scenes change their lines, and the people helped and their towns change. Not doing it leaves them as they were. Split from ticket 53; its 2026-11-17 comments hold the developer's decisions.

**Read first:** `docs/agents/working-a-ticket.md`, tickets 53, 161 and 91 (town development), ADR 0009.

**Blocked by:** 161: Side quests, and the first one

**Status:** ready-for-agent

- [ ] A text scene's line can depend on whether a side quest was done (data on the scene: a line for done, a line for not done, or a line shown only if done). Scenes with no such lines are unchanged
- [ ] A side quest can change its town or person when done (data): for example the person it helped stands somewhere new and says something else, or the town gains development points (ticket 91's `AddTownDevelopment`) or a prepared change
- [ ] The first side quest (ticket 161) uses both: one later scene changes a line, and its village shows it was helped
- [ ] Guests see the changes in the host's world (snapshots)
- [ ] Never said outright: nothing tells the player what they skipped (ticket 53)
- [ ] Words are blank "write me" markers for the developer (ADR 0009)
- [ ] Tests: a scene shows the done line only after the quest; the village changes after the quest and not before; both survive a world save and reach a guest

## Comments
