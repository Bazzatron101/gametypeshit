# 111: The Battlefield and the C to B rank-up

**What to build:** The Battlefield gate (ashen, rank C), open from the start, spawning goblins and skeletons, carrying the **C to B rank-up quest**, and unlocking the Watchtower when cleared. From the developer, 2026-11-18 (ticket 36's comments). It is **not a raid**: the 10-player raid is the A to S promotion at Snow pass (ticket 106).

**Read first:** ADR 0023 (the raid's crystal and shelter), ADR 0010, ticket 109. `docs/agents/working-a-ticket.md`.

**Blocked by:** 95: Skeletons race; 109: Promotions come from quests (for the rank-up)

**Status:** ready-for-agent

- [ ] The gate's rooms and encounters, made from the room kit, spawning goblins and skeletons; the gate names its races
- [ ] Placed at the Battlefield site in `ContinentLayout` (gate id set); open from the start, known to the guild
- [ ] Rank C, and its own drop list (ticket 61)
- [ ] Its boss is the Goblin King (developer, 2026-11-18), sized for a normal party; his raid on the guild board is retired, so he is used by no other gate
- [ ] He keeps his crystal phase and blast (ADR 0023), scaled to the party: fewer crystals for fewer players, playable solo
- [ ] Its special quest changes the gate; clearing it through that quest promotes the host's world from C to B straight away (ticket 109); clearing it too early gives only the items
- [ ] Any clear of the Battlefield, with or without the rank-up quest, starts the Watchtower story event (ticket 36). The Watchtower can be entered only once that event has run
- [ ] Solo-completable at every party size; party scaling, snapshots and co-op work
- [ ] Tests or a playtest note cover the clear with and without the quest, and the Watchtower appearing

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
