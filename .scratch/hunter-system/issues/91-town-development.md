# 91: Towns develop as hunters clear their region

**What to build:** A town grows when hunters claim a gate bounty at its guild, clear gates near it, or move the story on. From the developer, 2026-11-17 (ticket 36): "the bounty will pay with gold and development of the location here the bounty was claimed/made". Today settlements are generated once from where they stand (tickets 82-89) and never change. This ticket gives each town a development level that rises with those and shows in the town.

**Read first:** ADR 0015, ADR 0005. `docs/agents/working-a-ticket.md`.

**Blocked by:** none. Bounties are added later (see below). Parts of a level that belong to unbuilt tickets (trades 85, life 87, castles 88, the bigger guild town 89) are added to it as those land.

**Status:** ready-for-agent (what a level brings, and how it shows; the walk moved to ticket 167)

- [x] Each town has a development level, starting at its generated look
- [x] **Levels:** an ordinary town has 2 levels above its starting look; a castle (ticket 88) in a dangerous area has up to 4. The counts are configuration values.
- [x] **What raises it:** a gate cleared in the town's region, and story progress. Bounties claimed at the town's guild come later, once bounties exist (ticket 36); leave a way in for them. Each adds a fixed amount of development; the amounts, and how much each level needs, are configuration values.
- [x] **It only grows.** Nothing lowers a town's development, leaks included.
- [ ] **What a level brings,** all of these: more buildings, more trades (ticket 85), better shops and gear, a bigger reach, more people and life (ticket 87), and more guild work on offer
- [x] **War damage runs across the map:** worst in the south-east, lessening towards the north-west, where the game starts. A town's starting damage comes from where it stands on that line, so north-western towns start whole and south-eastern ones start badly damaged. Developing a damaged town restores its buildings.
- [x] **A town's region** is set on the map, so a clear counts for the towns of its gate's region. Gates and places already name their region (`OverworldAsset`, ticket 84's region looks); every town needs one too.
- [ ] **How it shows:** a mix. New buildings fill new plots on the town's generated streets (ticket 83), and some things switch between prepared stages (for example a damaged building and its restored version).
- [x] The guild town (ticket 89) develops the same way
- [x] Development belongs to the host's world (`WorldRecord`), like found gates and clears, so the whole party sees the same towns
- [x] Saves move up a format version; older worlds start every town at its first level
- [x] Tests cover clears in and outside the region, story progress, the damage gradient, the level caps, saving and loading, and the old-save upgrade

## Open questions

1. ~~What changes when a town develops?~~ All of the suggestions; war-struck buildings are restored.
2. ~~How many levels?~~ 2 per town; castles in a dangerous area maybe 4.
3. ~~What develops a town?~~ Nearby clears, bounties and story progress.
4. ~~Can a town go back down?~~ No.
5. ~~The guild town?~~ Develops the same way.
6. ~~Added to the layout, or prepared stages?~~ A mix of both.
7. ~~Does the beyond-licence cut apply?~~ Only to the bounty's gold. Development is a fixed amount.
8. ~~Which places are war-struck?~~ A gradient: worst in the south-east, better towards the north-west start.
9. ~~"Nearby"~~ In the town's region; regions are set on the map.
10. ~~The blocker~~ Start with clears and story progress; add bounties later.

## Where to work

- World save: `Game/Saves.cs` (`WorldRecord`, `Version`); clears in `SimulationWorld.Gate.cs`
- Town looks: `Game/Overworld/TownPlanner.cs`, `Game/Overworld/SettlementTrade.cs`
- Tests: `SaveFilesTest`, `SettlementTradeTest`

**Heads-up:** the overworld is moving to Sicily (ADR 0028, tickets 122–126). Build on the generators and layout data, not on today's coordinates; anything tied to a named place should use its id, so it survives the move.

## Comments

**2026-11-17 (developer, recorded by agent):** Triage answers:
1. All of the suggestions; "possibly in the war struck areas the buildings are restored".
2. "2 levels per town and for the castles in the bad area 4 maybe".
3. "nearby clears, bounties and story progression".
4. No.
5. Yes.
6. "a mix of both".
7. "itll just count to the gold, the development is a fixed amount".

**2026-11-17 (developer, recorded by agent):** Last three:
8. War damage: "its a range from the south east of the map with the worst parts and the more north west you are the better it is making north west the starting area".
9. A clear counts if it is in the town's region: "we will set up the regions in the town map".
10. "we will add bounties in later".
Moved to ready-for-agent.

## Comments

**2026-11-24 (agent):** Built the rules, the save and a first display; two boxes stay open on purpose.
- Built: `TownDevelopmentDefinition` on the overworld (all numbers configuration: 2 levels for an ordinary town, 4 for a castle whose starting war damage is 50% or more; 2 points for a gate's first clear in the region and 1 for each story scene; 4, 10, 18 and 28 points for levels 1 to 4; 80% war damage at the south-east corner). `SimulationWorld.TownLevel`, `TownPoints`, `TownMaxLevel`, `TownStartDamagePercent`, `TownWarDamagePercent` and `AddTownDevelopment` (the way in for bounties). The war line runs from the north-west corner (whole) to the south-east (worst), by where the town stands on the map; damage is restored in equal steps as levels are reached and is gone at the top level. A town's region is the one it names (`PlaceSite.Region`, `SettlementData.region`) or else the region of the nearest gate site, so no existing place needed editing. Points only come on, and only a gate's first clear counts, so farming one gate does nothing. The host's world keeps them (`WorldRecord.TownDevelopment`, world save format 8; an older world has none, so every town is at its first level), and snapshots carry them to guests. The guild town is a place like any other, so it develops the same way. The place name shown on walking into a town now ends with its level and any war damage left.
- Open: **What a level brings** (more buildings, trades, shops and gear, reach, people, guild work) and **how it shows** (new buildings on new plots, and prepared stages such as a damaged building and its restored one). Both are generator and art work on the baked town layouts (`TownPlanner`, `SettlementTrade`), and the parts that belong to unbuilt tickets (85, 87, 88, 89) are not there to hook into; the Sicily move (122 to 126) will also re-lay every town. The level and the war damage are there to read from any of them (`TownLevel`, `TownWarDamagePercent`), so each can pick it up as it lands.
- Decided: the starting war damage and the level caps come from where a town stands; a castle in the north-west is therefore an ordinary town with 2 levels. Story progress develops every town alike, as no scene names a region.
- Tests: `TownDevelopmentTest` (clears in and outside the region, a repeat clear, story points, levels and caps, the damage gradient and its restoration, growth only, the bounty way in, save and snapshot, the old-save upgrade). EditMode 1214 and PlayMode 55 pass.

**2026-12-04 (developer, recorded by agent):** The walk moved to ticket 167. The two open boxes can now be built: the tickets they hook into (83 to 89) and the Sicily towns (122 to 126) have landed.
