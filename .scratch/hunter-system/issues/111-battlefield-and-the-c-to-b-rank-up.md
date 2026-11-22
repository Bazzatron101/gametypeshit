# 111: The Battlefield and the C to B rank-up

**What to build:** The Battlefield gate (ashen, rank C), open from the start, spawning goblins and skeletons, carrying the **C to B rank-up quest**, and unlocking the Watchtower when cleared. From the developer, 2026-11-18 (ticket 36's comments). It is **not a raid**: the 10-player raid is the A to S promotion at Snow pass (ticket 106).

**Read first:** ADR 0023 (the raid's crystal and shelter), ADR 0010, ticket 109. `docs/agents/working-a-ticket.md`.

**Blocked by:** 95: Skeletons race; 109: Promotions come from quests (for the rank-up)

**Status:** ready-for-human (run Hunter System > Overworld > Bake on the Continent scene to place the gate; then from a C-rank world take the Battlefield through its quest)

- [x] The gate's rooms and encounters, made from the room kit, spawning goblins and skeletons; the gate names its races
- [x] Placed at the Battlefield site in `ContinentLayout` (gate id set); open from the start, known to the guild (NOT done in the baked asset: see the comment)
- [x] Rank C, and its own drop list (ticket 61)
- [x] Its boss is the Goblin King (developer, 2026-11-18), sized for a normal party; his raid on the guild board is retired, so he is used by no other gate
- [x] He keeps his crystal phase and blast (ADR 0023), scaled to the party: fewer crystals for fewer players, playable solo
- [x] Its special quest changes the gate; clearing it through that quest promotes the host's world from C to B straight away (ticket 109); clearing it too early gives only the items
- [x] Any clear of the Battlefield, with or without the rank-up quest, starts the Watchtower story event (ticket 36). The Watchtower can be entered only once that event has run (the rule exists; the Watchtower gate does not)
- [x] Solo-completable at every party size; party scaling, snapshots and co-op work
- [x] Tests or a playtest note cover the clear with and without the quest, and the Watchtower appearing

## Where to work

- The Goblin King and his phases: `Simulation/SimulationWorld.Raid.cs`, `Simulation/Raid.cs`, `Game/BossDefinitionAsset.cs`; party scaling in `Simulation/PartyScaling.cs`
- Gate data: builder gate data in `Assets/Editor/GreyboxSceneBuilder.cs`; site in `Assets/Editor/Overworld/ContinentLayout.cs`
- Retire the board-only raid entry (ticket 29) in the gate board data
- The Watchtower event: `Simulation/SimulationWorld.Story.cs`
- Tests: `RaidTest`, `RaidBotTest`, `GatePlaythroughTest`

## Notes

**Settled:** the developer's triage comment below (2026-11-18) answers both. It is final.

## Comments


**2026-11-18 (developer, recorded by agent):** **The Goblin King is the Battlefield's boss.** Since each boss belongs to one gate, his board-only raid (ticket 29) gives way: the raid gate becomes the Battlefield, reworked for a normal party.
- Still to settle: his crystal-split phase (ADR 0023) was built for up to ten players in groups. Keep it scaled to the party (fewer crystals for fewer players, as party scaling does), or drop it here and save the split rules for Snow pass's raid?

**2026-11-18 (developer, recorded by agent):** **The Goblin King keeps his crystal phase at the Battlefield, scaled to the party:** fewer crystals for fewer players (party scaling, ticket 27), down to one player alone. The shelter from his blast stays.
- Suggested, to confirm: the number of crystals follows the party size (for example one per two players, at least one), so a solo player breaks one crystal and then shelters.

**2026-11-18 (developer, triage):** Settled; ready for an agent.
- **The Watchtower:** clearing the Battlefield starts the Watchtower event, whether or not it was cleared through the rank-up quest. The Watchtower can't be entered until that event has run.
- **The quest's changes** (ticket 109): a story scene on entry (blank lines, for the writing list) and a harder Goblin King. Boss move sets are the developer's to design, so for now the harder King is only a numbers change: he enrages earlier (at 65% health instead of 50%). It's marked in the asset for the developer to replace.
- **Gate length and drop list:** whoever builds the gate decides them.

## Comments

**2026-11-22 (agent):** Built, with two things left.
- **The gate:** the board-only Goblin King raid (ticket 29) is reworked into **The Battlefield** (`battlefield`, rank C): an existing asset is renamed once by `RefreshContent`, a fresh project creates it directly; the old id `goblin-king-raid` is gone. Its barracks now hold skeletons (an archer and a swordsman) with the goblins and hobgoblins; the throne hall keeps the Goblin King and his crystal phase and blast, with a crystal for each two hunters (was three), at least one, so a solo hunter breaks one and shelters. It carries the C to B rank-up quest: taking it plays the `battlefield-quest` scene (blank lines) and makes the King enrage at 65 % health instead of 50 % (`RankUpQuestDefinition.BossEnrageAtHealthPercent`, an `EnrageAtOverride` on the spawned boss, saved in snapshots). A numbers change only, marked on the gate asset for the developer to replace. Clearing it through the quest promotes the world C to B (109); clearing it without gives only the items.
- **The Watchtower:** any clear plays the `watchtower` scene at home (blank lines), whether or not the quest was taken. The rule "enter only after that scene" exists (`GateSite.RequiresSceneId`, `IsGateOpenToEnter`, checked by both start paths), but there is no Watchtower gate yet, only its map spot, so nothing uses it.
- **Not done: the placement in the baked world.** `ContinentLayout` names the gate and the Continent scene is rebuilt with its marker, but the baked asset (and its 420 MB of tiles) is not rebaked here; run Hunter System > Overworld > Bake. Until then the gate is on no site.
- Drop list: the gate keeps the old raid's reward pool (and the gear that named it); `RaidBotTest` now sets the world to rank C. Tests: `BattlefieldTest`. Not seen in play.
