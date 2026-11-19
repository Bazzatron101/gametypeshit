# 115: Class-specific scrolls as quest rewards

**What to build:** Quests give scrolls for each hunter's own class, so players are not left waiting on drops. From the developer, 2026-11-19: "to make it easier for players there are class specific rewards for quests". ADR 0026.

**Blocked by:** 113: Skills come from scrolls; 109: Promotions come from quests (for the rank-up quests)

**Status:** ready-for-agent

- [ ] A quest's reward can be class-specific: one scroll per class, and each hunter who clears it gets the one for their class
- [ ] The rank-up quests (ticket 109), the investigation gates' special quests and the class trials (ADR 0022) each give a class-specific scroll
- [ ] Guests get their own class's reward too, kept in their own save (as XP and loot today); a guest's clear still never promotes the host's world
- [ ] A reward the hunter already knows comes as a duplicate to sell, never nothing
- [ ] The first quest a new hunter can take gives every class its first skill
- [ ] Tests: two hunters of different classes clearing the same quest each get their own class's scroll; a guest keeps theirs

## Notes

**To settle in triage:**
- **Which scrolls:** the developer picks each quest's scroll per class, or the builder picks one from the quest's rank (suggested for a first pass).
- **Repeat clears:** is a quest's scroll given once per character, or every clear?
