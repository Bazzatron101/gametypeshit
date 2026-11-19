# 119: Food and camping gear

**What to build:** Food and camping gear as items the party brings into a gate for camping. From the developer, 2026-11-19: players "spend food to heal up", and penalties come if "their camping equipment is not in good shape"; gear wears down and is repaired in town. ADR 0027.

**Blocked by:** none

**Status:** ready-for-agent

- [ ] Food is a stackable item, bought at a store in the guild town; a few kinds, where better food costs more and counts for more rations
- [ ] Camping gear is an item with a condition (100% new); each camp lowers it; better gear wears more slowly
- [ ] A trader in the guild town repairs camping gear for gold
- [ ] Food and camping gear are carried in the bag (ADR 0017), and the bag shows a ration count and the gear's condition
- [ ] In a gate, the party's food is one shared supply: everything the party carries counts, and a camp eats from whoever holds it (ticket 120 decides how much)
- [ ] Saves keep food and gear's condition; snapshots carry the party's supply and gear condition
- [ ] Placeholder icons labelled "AI"
- [ ] Tests: buying food, wear on use, repair for gold

## Notes

**To settle in triage:**
- **Food from gates:** does food also drop in gates (for example from beast enemies), or only from stores?
- **Food spoiling:** does food keep forever? (Suggested: yes, for now.)
- **Whose gear in co-op:** the camp is shared, so suggested: the best gear in the party is used, and only it wears.
