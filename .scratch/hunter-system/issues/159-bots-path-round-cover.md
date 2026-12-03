# 159: Bot teammates plan a way round cover

**What to build:** Bot teammates slide along a pillar as anyone does (ticket 76), so a wide wall of cover can hold one back from its leader or its target. Give them a planned route round cover, from the ground path code. From the developer, 2026-12-04: make ticket 76's open box a ticket.

**Read first:** `docs/agents/working-a-ticket.md`, ticket 76 (room features), ticket 33 (bot teammates).

**Blocked by:** none

**Status:** ready-for-agent

- [ ] A bot whose straight line to where it wants to go is blocked by cover steers round it by a planned route, not by sliding along it
- [ ] Works for following the leader, closing on a target, and the trap avoidance already in `CompanionBrain.AvoidTraps`
- [ ] Stays deterministic (the same on every machine) and cheap enough for ten bots in a room
- [ ] Tests: a bot behind a wide wall of pillars reaches its leader on the far side in a set time; a bot with a clear line goes straight

## Comments
