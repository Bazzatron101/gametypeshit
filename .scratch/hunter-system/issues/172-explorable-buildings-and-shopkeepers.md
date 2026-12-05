# 172: Explorable buildings with interiors, and shopkeepers who sell

**What to build:** Every building in every settlement can be walked into, has an inside furnished to suit what it is, and businesses have a shopkeeper who sells their own goods. From the developer, 2026-12-06: "towns need to have all the builds be explorable and need interior decorations and we need to add npcs that sell items from their buisnesses".

**Read first:** `docs/agents/working-a-ticket.md`; ADR 0015 (walkable overworld), ADR 0016 (stores are data and pay differently); ticket 83 (streets), ticket 84 (building kinds and regional looks), ticket 85 (trades), ticket 87 (town props, instancing), ticket 89 (guild town), ticket 91 (town development), ticket 141 (day clock), ticket 170 (rendering headroom), ticket 171 (townsfolk).

**Blocked by:** 171: A living overworld (the shopkeepers are its townsfolk; the interiors can start without it)

**Status:** ready-for-agent

## What exists today

- Buildings are solid blocks placed by `TownPlanner` (`Game/Overworld/TownPlanner.cs`) with a role ("house", "inn", "shop", "smithy", "chapel", "market", "barn", "warehouse"...), drawn one renderer each by `EnvironmentView.PlaceBuildings` (about 2,400 on the map). Doors exist only as clear ground in front (ticket 87); nobody goes in.
- Stores are data with a place, a reach and a sell share (ADR 0016). They only buy: the Guild Exchange pays 50%. Buying from a store is not in the game.

## To build

### Walking in (seamless)
- [ ] Every building, houses and barns included, has a door that opens and an inside the hunter walks into with no loading: the inside is part of the overworld
- [ ] The roof and the near walls fade or cut away when a hunter is inside, so the camera (third and first person) still sees them; it never clips into a wall
- [ ] The ground bake knows the inside: walls block, the door is a gap, and floors are walkable for hunters, bots (`GroundPath`), townsfolk and monsters alike, the same on every machine
- [ ] Friends see each other inside; snapshots need nothing new beyond positions
- [ ] Buildings with more than one floor get stairs, or stay one storey (agent's call; note it)

### Interior decorations
- [ ] Each building role has an interior kit, laid out by rules like the town props (ticket 87): houses (bed, table, chairs, hearth, shelves), inn (bar, tables, barrels, rooms), smithy (forge, anvil, racks), shop and market (counter, shelves, goods), chapel (pews, altar, candles), hall (long table, banners), barn and stable (hay, stalls, tools), warehouse and granary (crates, sacks)
- [ ] The trade shows inside (ticket 85): nets in a fishing town's houses, ore and picks in a mining town, and so on; the region's look carries in (ticket 84)
- [ ] Same layout every time, from the building's id, never in a doorway or blocking the way to the counter or the door
- [ ] Furniture is for looks and walkable round; larger pieces (counters, beds, forges) block like props do
- [ ] Lights inside come on at night (ticket 141)
- [ ] Placeholder meshes from simple shapes, labelled AI, `_AI` suffix
- [ ] Drawn cheaply: instanced per kind and only within a short distance of the camera (tickets 87 and 170). Measure frame time in the guild town on Low, Medium and High before and after, and record it here

### Shopkeepers who sell
- [ ] Every business (shop, market stall, smithy, inn, chapel, and the trade buildings that make goods) has a shopkeeper, a townsperson from ticket 171 standing behind its counter in the day; at night the shop is shut
- [ ] Press E beside one to open a buy screen (and the existing sell, ADR 0016)
- [ ] **Stock is hand-authored per shop:** each shop's list is data in the builder (`GreyboxSceneBuilder*` data, run Refresh Content), keyed by its settlement id and building, so it survives map changes. `ContentValidationTest` fails for a business with no list or a list naming an unknown item
- [ ] **Prices differ per shop:** each shop has its own buy price share (on top of the item's value) beside its sell share; data, changeable in the Inspector
- [ ] Buying is a new `ActionKind` (at the end of the enum, `LastKind` moved, added to `PlayerActionTest.OneOfEach`); the host decides, gold is taken and the item goes in the bag, refused with a message if the bag is full or gold too short
- [ ] Stock is unlimited unless a list says otherwise (agent's call if a limit is wanted; note it)
- [ ] Items bought are ordinary items with icons (`ItemIcons`)

### Tests
- [ ] EditMode: a hunter walks in through a door and not through a wall; a bot paths into a building; every building has a door gap and walkable floor; furniture never blocks a door or counter; same interiors every time; buy takes the right gold at each shop's price and refuses with too little gold or a full bag; a shut shop sells nothing at night; every business has stock (content check)
- [ ] PlayMode: walk into a guild town building in the scene; the roof hides; buy from a shopkeeper through the screen

## Comments

**2026-12-06 (developer, recorded by agent):** Decided in triage:
- **Interiors:** seamless, part of the overworld, no loading.
- **Which buildings:** every one, houses and barns included.
- **Stock:** hand-authored per shop.
- **Prices:** differ per shop, as selling does (ADR 0016).
