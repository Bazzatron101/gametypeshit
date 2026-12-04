# 0035: Side quests

**Status:** Accepted (2026-12-04). Builds on ADR 0009 (the host's world keeps the story) and ticket 53's decisions.

## Context

Ticket 53 asked for optional quests that help the people of the world, split into 161 (progress, the first quest, its reward), 162 (later scenes and
helped towns change) and 163 (the ending). This ADR records 161.

## Decision

- A side quest is data (`SideQuestDefinition`, from a `SideQuestAsset`): who asks (a person standing in the village nearest a named gate's site, or the
  board, or both), when it is offered (after a named gate is cleared), what it asks (a gate run, a hub errand of N of a material, or both), whether it
  is solo, and the reward (gold to each hunter in the party, and optional development points for a town).
- Its state is the host world's: `0` not started, `1` taken, `2` gate run done (errand left), `3` done. The dictionary is saved in the world file
  (format 9; an older world has none) and carried in snapshots, so guests see it and a guest's part counts for the host's world. The record for tickets
  162 and 163 to read is `SimulationWorld.SideQuests` (or `SideQuestsDone`, the ids at 3).
- The reward is paid once: the state moves to 3 first, and nothing pays from 3.
- Taking is a player action (`ActionKind.SideQuest`), refused away from the giver or the board and inside a gate. The same action hands in an errand.
  Taking a quest whose gate is hidden tells the party where it is (the gate becomes found).
- Solo: when the gate of a taken solo quest starts, everyone but the first player (the host) is put away (`Away`, so enemies and rewards ignore them)
  until the party is home; bots are players, so they stay behind too.
- Skipping blocks nothing: no gate, scene or rank asks for a side quest. The game never says a skipped one meant the player only helped themselves.
- Words are blank "write me" markers (ADR 0009); the content check lists them.
- Greybox: the giver is a code-made figure named `_AI`; the journal (J) lists the quests and takes one at a giver or the board.

## Consequences

Tickets 162 and 163 read `SideQuestsDone`. More quests are assets. A hub-only quest (an errand with no gate) works already; the board has no screen of its
own yet: its quests are taken from the journal while standing at the board.
