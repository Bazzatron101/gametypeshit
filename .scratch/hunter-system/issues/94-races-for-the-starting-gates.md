# 94: Races for the starting gates

**What to build:** The five new enemy races the starting gates need, and each starting gate's race list. From the developer, 2026-11-18 (the full list is in ticket 36's comments): twelve gates are open at the start, each spawning one race or two. Goblins and Beasts exist (tickets 62-70); the rest are new: skeletons, zombies, fish creatures, mermaids and dragon kin.

**Blocked by:** 69: Beast gates (gates name their races)

**Status:** split into 95-108 and 70 (this ticket is done when they are)

**Child tickets:**
- Races: 95: Skeletons, 96: Zombies, 97: Fish creatures, 98: Mermaids, 99: Dragon kin
- Gates and bosses: 100: Old well, 101: Peat camp, 102: Drowned chapel, 103: Great quarry, 104: Lighthouse, 105: Herd grounds, 106: Snow pass, 107: Riverbed gate, 108: South gate
- Thornwood hollow's gate is 69 and its boss is 70; the Battlefield is 111. The Goblin Warren already has its boss.

| Gate | Races |
| --- | --- |
| Goblin Warren (tutorial) | Goblins |
| Old well, Great quarry, South gate | Skeletons and zombies |
| Thornwood hollow, Herd grounds | Beasts |
| Peat camp | Fish creatures |
| Drowned chapel, Riverbed gate | Mermaids |
| Lighthouse | Mermaids and fish creatures |
| Battlefield | Goblins and skeletons |
| Snow pass (the 10-player raid) | Dragon kin |

- [ ] Five new races as data (ticket 63): skeletons, zombies, fish creatures, mermaids, dragon kin, each with a weakness and its own signature types
- [ ] Each starting gate names its race(s) as above
- [ ] Gates not on the list are marked as story-spawned in the layout data (`ContinentLayout`), not only hidden
- [ ] New looks are placeholders labelled "AI" (memory rule); creatures read as monsters, not ordinary animals (ticket 69)
- [ ] Every starting gate ends in its own boss, used by no other gate: the Goblin Warlord stays the Goblin Warren's; the Goblin King is the Battlefield's (ticket 111)
- [ ] Party scaling, snapshots, co-op and bot teammates work with the new types (as in ticket 62)

## Notes

**To settle in triage:**
- **Signature types** for each new race (archer, skirmisher, brute, healer/buffer, or new behaviours). For example: skeleton archers and skirmishers; slow zombie brutes that come in numbers; mermaid casters; dragon kin brutes with a fire breath.
- **Weaknesses:** for example skeletons take extra blunt or holy damage and zombies extra fire, water races extra lightning, dragon kin resist fire.
- **Bosses:** each starting gate's boss: who it is and its signature attacks. Probably one ticket per boss.
- **Order:** probably too big for one ticket; one ticket per race, starting with skeletons and zombies (three starting gates, and skeletons at the Battlefield).

## Comments

**2026-11-18 (developer, recorded by agent):** **Skeletons and zombies are two races,** not one undead race. Each gets its own signature types and weakness. So five new races, not four.
- Old well, Great quarry and South gate spawn both. The Battlefield spawns goblins and skeletons only.
- A gate can spawn more than one race (ticket 69's race list), so this needs nothing new.

**2026-11-18 (developer, recorded by agent):** **The Lighthouse spawns both** mermaids and fish creatures.

**2026-11-18 (developer, recorded by agent):** **Each gate gets its own unique boss.** Bosses belong to gates, not races: no two gates share one.
- Two gates of the same race have different bosses: Thornwood hollow and Herd grounds get different Beast bosses, and Old well, Great quarry and South gate get three different skeleton and zombie bosses.
- The twelve starting gates need twelve bosses. Two exist: the Goblin Warlord (Goblin Warren) and the Goblin King (the Battlefield, no longer a raid). Ticket 70's Beast boss becomes one of the two Beast gates' bosses.
- This replaces ticket 62's "each race gets its own boss".
- Suggested: a gate the guild reopens harder keeps its own boss, at the new strength. Story-spawned gates get their own bosses too when they are built.

**2026-11-18 (developer, recorded by agent):** Split into tickets, to be built later: one per new race (95-99) and one per starting gate with its boss (100-108). Each gate ticket builds the gate as well as its boss, since only the Goblin Warren, Thornwood hollow and the raid exist today. All are needs-triage.

**2026-11-18 (developer, recorded by agent):** The 10-player raid moved to Snow pass (the A to S promotion, ticket 106). The Battlefield is a normal gate (ticket 111), and whether it keeps the Goblin King is to settle there.

**2026-11-18 (developer, recorded by agent):** The Goblin King stays the Battlefield's boss.
