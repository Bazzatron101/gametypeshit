# 115: Class-specific scrolls as quest rewards

**What to build:** A quest can reward a scroll chosen for each hunter's class, given once per character. From the developer, 2026-11-19: "to make it easier for players there are class specific rewards for quests".

**Read first:** ADR 0026, ticket 109 (rank-up quests), ADR 0022 (class trials). `docs/agents/working-a-ticket.md`.

**Blocked by:** 113: Skills come from scrolls; 109: Promotions come from quests

**Status:** ready-for-human (change any pick you don't like: the gate assets' Class Scrolls lists)

## Decided

- A quest reward is a table: class id → scroll id. Each hunter who clears the quest gets the scroll for their class (developer, 2026-11-19).
- **The developer picks each quest's scroll for each class** (developer, 2026-11-22). Build the mechanism with the tables **empty**; an empty entry gives nothing. Do not choose scrolls yourself.
- **Once per character:** the first clear of that quest gives the scroll; repeats give normal loot (developer, 2026-11-22). The character remembers which quest rewards it has had.
- Guests get their own class's scroll, kept in their own save. A guest's clear never promotes the host's world.
- A reward the hunter already knows arrives as a duplicate to sell.
- Quests with a reward table: the rank-up quests (ticket 109), the investigation gates' special quests, and the class trials.

## To build

- [x] `QuestRewardDefinition` (or a field on the quest/gate data): class id → scroll id, empty by default
- [x] On a quest clear, each player present without that quest's reward yet gets their class's scroll; the character records the quest id
- [x] `CharacterRecord` keeps the received quest-reward ids. Bump `Version`
- [x] Builder: every rank-up quest, special quest and trial has a table with all eight classes, entries left empty, and a comment "developer picks"
- [x] A content report (not a failing check) listing empty entries, so the developer can see what's left to pick
- [x] Tests (with a test table): two classes clearing the same quest get their own scrolls; a second clear gives none; a guest keeps theirs

## Where to work

- Quest clears: `Simulation/SimulationWorld.Gate.cs` (clear handling), `SimulationWorld.Ranks.cs`, `SimulationWorld.Specialties.cs` (trials)
- Save: `Simulation/CharacterRecord.cs`
- Data: `Game/GateDefinitionAsset.cs`, builder gate data

## For the developer

Fill each quest's table (one scroll per class) once scrolls exist; until then those quests give no scroll.

## Comments

**2026-11-24 (agent):** Built the mechanism, tables empty. `GateDefinition.ClassScrollIds` (class id to scroll id); on a clear, each hunter present whose class has a non-empty entry and who has not had this gate's reward gets that scroll (as a duplicate if they cannot read it), once per character. The character keeps the gate ids in `QuestRewards` (character save version 15, and snapshots). A gate asset has a `Class Scrolls` list (class, scroll); the builder gives every rank-up quest gate and every class trial gate a row per class with no scroll, once. `ContentValidationTest.ListTheQuestScrollsStillToPick` prints what is left to pick (it never fails on empty entries). The world refuses a table naming an unknown class or scroll.
- Decided: any gate can have a table, not only quest gates. The "investigation gates' special quests" are not built yet (no such gate exists in the content), so they get a table when they do.
- Tests: `QuestScrollTest` (two classes get their own scrolls, empty or missing entry gives nothing, a second clear gives none and the character remembers, a guest keeps theirs in their own save, a known skill is a duplicate, bad tables refused).
- Both suites pass (EditMode 1134, PlayMode 52).

**2026-12-04 (developer, recorded by agent):** An agent drafts the tables: for each rank-up quest gate and class trial gate, one fitting existing scroll per class (suited to the class and the gate's rank, no repeats for a class across gates where avoidable), so `ListTheQuestScrollsStillToPick` prints nothing. List the picks in a comment here, then set the ticket back to ready-for-human for the developer to change any they don't like.

**2026-12-04 (agent):** Drafted the picks, as the developer asked. Every rank-up quest gate (the Battlefield) and class trial gate now has a scroll for all eight classes, so `ListTheQuestScrollsStillToPick` lists nothing. Each class's pick depends on the gate's rank only (every D trial gives a class the same scroll, and so on), since a hunter only meets its own class's trial; picks never repeat for a class across D, C and B. They are the class's own scrolls, lowest rarity first, so a later rank gives a rarer one (all are Common today, there being enough Commons). Specialty-locked scrolls are not used.

| Class | D (trials) | C (Battlefield) | B (trials) |
|---|---|---|---|
| Warrior | Scroll of Ground Slam (Common) | Scroll of Rending Slash (Common) | Scroll of Shield Bash (Common) |
| Rogue | Scroll of Eviscerate (Common) | Scroll of Shadow Flurry (Common) | Scroll of Throwing Knives (Common) |
| Archer | Scroll of Arrow Rain (Common) | Scroll of Hunter's Javelin (Common) | Scroll of Quick Shot (Common) |
| Wizard | Scroll of Arcane Orb (Common) | Scroll of Fireball (Common) | Scroll of Flame Burst (Common) |
| Monk | Scroll of Dragon's Descent (Common) | Scroll of Flurry of Fists (Common) | Scroll of Force Wave (Common) |
| Cleric | Scroll of Holy Nova (Common) | Scroll of Judgement (Common) | Scroll of Mending Light (Common) |
| Warlock | Scroll of Abyssal Wave (Common) | Scroll of Drain Touch (Common) | Scroll of Hex Nova (Common) |
| Summoner | Scroll of Call Golem (Common) | Scroll of Call Imp (Common) | Scroll of Call Wolves (Common) |

Change any of them on the gate assets' `Class Scrolls` list. Not run by hand in the game.

Both suites pass (EditMode 1333, PlayMode 59, the picks included).
