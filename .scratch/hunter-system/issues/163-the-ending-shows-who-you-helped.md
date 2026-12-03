# 163: The ending changes with how much the player helped

**What to build:** The campaign's ending (beating the S-rank dungeon, ticket 16) changes with how many side quests the player did: a player who helped people sees a world that is better for it; one who skipped them has only helped themselves. Split from ticket 53; its 2026-11-17 comments hold the developer's decisions.

**Read first:** `docs/agents/working-a-ticket.md`, tickets 16, 53, 161 and 162, ADR 0009.

**Blocked by:** 161: Side quests, and the first one; the campaign's ending scenes (they do not exist yet: the S story and the demon king's story are still to be written)

**Status:** needs-info (waits for the ending's story; how many endings, and where the lines fall between them, is the developer's to design)

- [ ] The ending reads the world's side-quest record (ticket 161) and picks its variant by how much the player helped
- [ ] The variants and the thresholds are data, not code
- [ ] Never said outright (ticket 53): the ending shows the difference, it does not lecture
- [ ] Words are blank "write me" markers for the developer (ADR 0009)
- [ ] Tests: each threshold picks its variant; a world save round trip keeps the result

## Notes

**To settle in triage, once the ending exists:** how many endings (two, a few, or a sliding scale of changed lines), and what counts (every side quest the same, or some weigh more).

## Comments
