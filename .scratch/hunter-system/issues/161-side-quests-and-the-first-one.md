# 161: Side quests, and the first one

**What to build:** Side quests as a thing the game has: optional, found on the gate board and from people in towns, a gate run with someone to help or a hub errand, each with a reward, and saved with the host's world. And the first one: an E-rank leak threatening a Greenmarch village, offered right after the Goblin Warren training mission. Split from ticket 53; its 2026-11-17 comments hold the developer's decisions.

**Read first:** `docs/agents/working-a-ticket.md`, ticket 53 (all of it), ticket 20 (mission board and text scenes), ADR 0009, `CONTEXT.md` (**Leak**, **Rank-up quest**).

**Blocked by:** none (20 is built)

**Status:** ready-for-human (Clear the Goblin Warren, find the villager's figure near the Thornwood Hollow's village, press E, then clear the Hollow; J shows the journal)

- [x] A side quest is data (an asset), not code: who asks, where it is found (the gate board, a person in a town, or both), what it asks (a gate run, a hub errand, or both), its rank and its reward. Adding one needs no code
- [x] Side quests are optional: skipping them blocks nothing in the main story
- [x] Taking, progressing and finishing one belongs to the host's world and is saved with it (a new world format version; an older world has none done). Guests who take part help the host's world, not their own (ADR 0009); snapshots carry it to guests
- [x] A side quest can be marked **solo** (data): no bots and no other players; only the host goes in, guests stay behind until it is done. Others follow the normal party rules
- [x] Each finished side quest gives its reward, once
- [x] The world keeps a record of which side quests were done, for 162 and 163 to read (one number or a list; this ticket's builder picks, and says so here)
- [x] People in towns can offer a side quest: a person to walk up to and press E, with a placeholder look labelled "AI"
- [x] **The first side quest:** a leak threatening a Greenmarch village (the builder picks the village and the gate), E-rank, offered once the Goblin Warren training mission is cleared; its words are blank "write me" markers (ADR 0009)
- [x] The game never tells the player they "only helped themselves" (ticket 53)
- [x] `CONTEXT.md` gains **Side quest**
- [x] Tests: a side quest is offered, taken, finished and rewarded once; it survives a world save; a guest's part counts for the host's world; a solo quest keeps guests and bots out; skipping it blocks nothing

## Comments

**2026-12-04 (agent):** Built, ADR 0035. Both suites pass. What I decided:
- The record 162 and 163 read is `SimulationWorld.SideQuests` (id to state 1 taken, 2 gate run done, 3 done); `SideQuestsDone` lists the ones at 3. It is in the world file as format 9.
- The first quest, `leak-at-the-village`: E-rank, offered after the Goblin Warren, asks for a clear of Thornwood Hollow (the only other E-rank gate on the map; taking it tells the party where the hidden gate is), asked by a figure standing beside the village nearest the Hollow's site. Reward 150 gold to each hunter present. Its name, the villager's name and its two speeches are blank markers (they show in the "to write" list).
- A quest can also be a hub errand (hand in N of a material); the reward can grow a town (`rewardPlaceId`). The first quest uses neither.
- No screen for the gate board itself: board quests are taken from the journal (J) while standing at the board. The board's own list is left for when there is a second quest to show. Not checked by hand: the figure's look and its spot beside the real village (the continent was not rebuilt; positions come from its places).
- Guests who help count for the host's world and are paid. A solo quest puts everyone but the host out (and bots, who are players) until the party is home.
