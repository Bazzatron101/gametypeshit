# 109: Promotions come from quests, not levels

**What to build:** The host's world is promoted only by clearing a gate through its special quest, never by reaching a level band. From the developer, 2026-11-18 (ticket 36's comments): "Only quests". Today the host's level promotes the world (ticket 25).

**Read first:** ADR 0009 (story scenes), ticket 25. `docs/agents/working-a-ticket.md`.

**Blocked by:** none for the switch itself; each rank-up quest comes with its gate: 69/70 Thornwood hollow, 110 Deep mine, 111 Battlefield, 102 Drowned chapel, 106 Snow pass

**Status:** done (play-test moved to ticket 166)

- [x] Reaching a level band no longer promotes the host's world
- [x] Clearing the gate that carries a promotion's rank-up quest, through that quest, promotes the host's world to the next rank straight away, with its promotion scene, and opens what that rank opens (ticket 25)
- [x] Clearing a rank-up gate too early, before its quest, gives only the items, never the promotion; the rank-up quest is still offered on that gate afterwards, so no promotion is ever lost
- [x] Taking the rank-up quest plays a story scene on entering the gate (blank lines, for the writing list) and makes the gate's boss harder (each boss sets its own quest change in its gate ticket, for example an extra attack or an earlier enrage)
- [x] No minimum level to take a rank-up quest: the gate's difficulty is the only gate
- [x] A guest's clear never promotes the host's world (as ticket 25's rule for levels)
- [x] A character has no rank of its own: it uses the rank of the world it is in (the host's). The first mount comes with the world reaching D, for everyone in it
- [x] Snapshots, saves and co-op carry the promotion as they do today
- [x] Tests replace `RankPromotionTest`'s level-band cases with quest-clear cases

## Where to work

- Ranks: `Simulation/SimulationWorld.Ranks.cs` (today promotes by level band: replace that), `Simulation/Progression.cs`
- Gate clears and quests: `Simulation/SimulationWorld.Gate.cs`; a "taking the quest" flag on the run, chosen at the gate board (`Game/GateBoard.cs`)
- Story scenes: `Simulation/SimulationWorld.Story.cs` (`StoryTrigger`), `Game/TextSceneAsset.cs`
- Mounts with rank: `Simulation/SimulationWorld.Mounts.cs`
- World save: `Game/Saves.cs` (`WorldRecord.Rank`)
- Tests: `RankPromotionTest`, `StorySceneTest`, `MountTest`

## Notes

**Rank-up quests (developer, 2026-11-18):** E to D Thornwood hollow, D to C Deep mine, C to B the Battlefield, B to A the Drowned chapel, A to S Snow pass.

**Investigation gates (ticket 36):** Thornwood hollow (E), Old well, Barrow, Deep mine (D), Peat camp, Causeway gate (C).

**Settled:** the developer's triage comment below (2026-11-18) answers all four. It is final.

## Comments

**2026-11-18 (developer, recorded by agent):** **Each promotion is one specific rank-up quest.** The developer: "itll be a specific rank up quest". Not any investigation gate at a rank, and not a share from each: one named quest per promotion, on one gate.
- Suggested, to confirm: every promotion works this way (E to D, D to C, C to B, B to A, A to S), so B and above get their own rank-up quests too.
- Still to settle: which gate carries each rank-up quest. Suggested: E to D on Thornwood hollow (the only E investigation gate); D to C and C to B on one of the D and C investigation gates each (Old well, Barrow or Deep mine; Peat camp or Causeway gate). The other investigation gates keep their special quests, which change the gate but do not promote.

**2026-11-18 (developer, recorded by agent):** **The D to C rank-up quest is on Deep mine.** Old well and Barrow keep special quests that change the gate but do not promote.
- Still to settle: E to D (suggested: Thornwood hollow), C to B (Peat camp or Causeway gate), and the B to A and A to S quests.

**2026-11-18 (developer, recorded by agent):** **The C to B rank-up quest is on the Battlefield,** the C-rank raid gate whose clear also unlocks the Watchtower. So rank-up quests are not only on investigation gates: Peat camp and Causeway gate keep special quests that change the gate but do not promote.
- Still to settle: E to D (suggested: Thornwood hollow), B to A and A to S. Does the Battlefield's rank-up need its quest, like the others (a raid cleared too early gives only the items)?

**2026-11-18 (developer, recorded by agent):** **The E to D rank-up quest is on Thornwood hollow.** Rank-up quests so far: E to D Thornwood hollow, D to C Deep mine, C to B the Battlefield. Still to settle: B to A and A to S.

**2026-11-18 (developer, recorded by agent):** **The B to A rank-up quest is on the Drowned chapel** (rank B, mermaids, open at the start). Rank-up quests so far: E to D Thornwood hollow, D to C Deep mine, C to B the Battlefield, B to A the Drowned chapel. Still to settle: A to S.

**2026-11-18 (developer, recorded by agent):** **The A to S rank-up quest is on Snow pass** (rank A, dragon kin, open at the start). Every promotion now has its gate:

| Promotion | Gate (its rank) |
| --- | --- |
| E to D | Thornwood hollow (E) |
| D to C | Deep mine (D) |
| C to B | Battlefield (C) |
| B to A | Drowned chapel (B) |
| A to S | Snow pass (A) |

- Each gate's own rank is the rank it promotes from.
- Ticket 36 earlier kept the snowy mountains for the S story and suggested the Riftlands' gates go on the board only once the Riftlands open. Snow pass is now how S is reached, so it must be offered at A.

**2026-11-18 (developer, recorded by agent):** The 10-player raid is the **A to S** promotion: Snow pass becomes the raid gate (ticket 106). The Battlefield (C to B, ticket 111) is a normal gate.

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **After an early clear:** the rank-up quest stays on offer on that gate, so a promotion is never lost.
- **What the quest changes:** a story scene on entry, and a harder boss. Each gate ticket says how its boss gets harder.
- **Character rank:** characters no longer have a rank of their own. Everyone uses the rank of the world they are in (the host's). This replaces ticket 25's per-character band, including the per-character mount at D.
- **Levels:** no minimum level for a rank-up quest. Level bands no longer matter for rank.

**2026-11-22 (agent):** Built the switch. `GateDefinition.RankUpQuest` (boss health and damage percent) marks a quest gate; `GateDefinitionAsset` has `carriesRankUpQuest` plus the two percents. The quest promotes from the gate's own rank to the next. `StartGate`, `TryStartGateFromHub` and `TryStartGateAtEntrance` take a `takeRankUpQuest` flag (ignored unless `IsRankUpQuestOffered`: the world is at the gate's rank); the gate board shows a tick box for the host. On the clear, `PromoteByQuest` promotes the world if the host is present and in the run (a guest-only clear never does), opening the rank's regions at once; the promotion scene still waits for home. Level bands no longer promote. `RankOf` and the species bonus, flight ceiling and trial checks use the world's rank (`CharacterRankIndex`); in a world with no host (arena) they fall back to the level band. The first mount comes with the world reaching D, for everyone in it. New story trigger `RankUpQuestTaken` (plays on entering the gate). The run's quest flag is in snapshots (no version bump: the snapshot format has none).
- Decided: boss harder = a health and damage percent per gate, as party scaling does. Each gate ticket sets its numbers.
- Not checked: no gate in the content carries a quest yet (they come with 69/70, 110, 111, 102, 106), so the board tick box and the quest scene asset were not seen in the game. `SpecialtyTest` and `TravelTest` now stand the world at a rank directly, since levels no longer move it; one specialty test changed meaning (a guest uses the world's rank).

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 166.
