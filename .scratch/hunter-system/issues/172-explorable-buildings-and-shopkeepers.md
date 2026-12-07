# 172: Explorable buildings with interiors, and shopkeepers who sell

**What to build:** Every building in every settlement can be walked into, has an inside furnished to suit what it is, and businesses have a shopkeeper who sells their own goods. From the developer, 2026-12-06: "towns need to have all the builds be explorable and need interior decorations and we need to add npcs that sell items from their buisnesses".

**Read first:** `docs/agents/working-a-ticket.md`; ADR 0015 (walkable overworld), ADR 0016 (stores are data and pay differently); ticket 83 (streets), ticket 84 (building kinds and regional looks), ticket 85 (trades), ticket 87 (town props, instancing), ticket 89 (guild town), ticket 91 (town development), ticket 141 (day clock), ticket 170 (rendering headroom), ticket 171 (townsfolk).

**Blocked by:** 171: A living overworld (the shopkeepers are its townsfolk; the interiors can start without it)

**Status:** ready-for-human (walk into houses, shops, the inn and the chapel in the guild town in first and third person; buy from a shopkeeper by day and try again at night; check the furniture and night lights look right)

## What exists today

- Buildings are solid blocks placed by `TownPlanner` (`Game/Overworld/TownPlanner.cs`) with a role ("house", "inn", "shop", "smithy", "chapel", "market", "barn", "warehouse"...), drawn one renderer each by `EnvironmentView.PlaceBuildings` (about 2,400 on the map). Doors exist only as clear ground in front (ticket 87); nobody goes in.
- Stores are data with a place, a reach and a sell share (ADR 0016). They only buy: the Guild Exchange pays 50%. Buying from a store is not in the game.

## To build

### Walking in (seamless)
- [x] Every building, houses and barns included, has a door that opens and an inside the hunter walks into with no loading: the inside is part of the overworld
- [x] The roof and the near walls fade or cut away when a hunter is inside, so the camera (third and first person) still sees them; it never clips into a wall
- [x] The ground bake knows the inside: walls block, the door is a gap, and floors are walkable for hunters, bots (`GroundPath`), townsfolk and monsters alike, the same on every machine
- [x] Friends see each other inside; snapshots need nothing new beyond positions
- [x] Buildings with more than one floor get stairs, or stay one storey (agent's call; note it)

### Interior decorations
- [x] Each building role has an interior kit, laid out by rules like the town props (ticket 87): houses (bed, table, chairs, hearth, shelves), inn (bar, tables, barrels, rooms), smithy (forge, anvil, racks), shop and market (counter, shelves, goods), chapel (pews, altar, candles), hall (long table, banners), barn and stable (hay, stalls, tools), warehouse and granary (crates, sacks)
- [x] The trade shows inside (ticket 85): nets in a fishing town's houses, ore and picks in a mining town, and so on; the region's look carries in (ticket 84)
- [x] Same layout every time, from the building's id, never in a doorway or blocking the way to the counter or the door
- [x] Furniture is for looks and walkable round; larger pieces (counters, beds, forges) block like props do
- [x] Lights inside come on at night (ticket 141)
- [x] Placeholder meshes from simple shapes, labelled AI, `_AI` suffix
- [ ] Drawn cheaply: instanced per kind and only within a short distance of the camera (tickets 87 and 170). Measure frame time in the guild town on Low, Medium and High before and after, and record it here

### Shopkeepers who sell
- [x] Every business (shop, market stall, smithy, inn, chapel, and the trade buildings that make goods) has a shopkeeper, a townsperson from ticket 171 standing behind its counter in the day; at night the shop is shut
- [x] Press E beside one to open a buy screen (and the existing sell, ADR 0016)
- [x] **Stock is hand-authored per shop:** each shop's list is data in the builder (`GreyboxSceneBuilder*` data, run Refresh Content), keyed by its settlement id and building, so it survives map changes. `ContentValidationTest` fails for a business with no list or a list naming an unknown item
- [x] **Prices differ per shop:** each shop has its own buy price share (on top of the item's value) beside its sell share; data, changeable in the Inspector
- [x] Buying is a new `ActionKind` (at the end of the enum, `LastKind` moved, added to `PlayerActionTest.OneOfEach`); the host decides, gold is taken and the item goes in the bag, refused with a message if the bag is full or gold too short
- [x] Stock is unlimited unless a list says otherwise (agent's call if a limit is wanted; note it)
- [x] Items bought are ordinary items with icons (`ItemIcons`)

### Tests
- [x] EditMode: a hunter walks in through a door and not through a wall; a bot paths into a building; every building has a door gap and walkable floor; furniture never blocks a door or counter; same interiors every time; buy takes the right gold at each shop's price and refuses with too little gold or a full bag; a shut shop sells nothing at night; every business has stock (content check)
- [x] PlayMode: walk into a guild town building in the scene; the roof hides; buy from a shopkeeper through the screen

## Comments

**2026-12-06 (developer, recorded by agent):** Decided in triage:
- **Interiors:** seamless, part of the overworld, no loading.
- **Which buildings:** every one, houses and barns included.
- **Stock:** hand-authored per shop.
- **Prices:** differ per shop, as selling does (ADR 0016).

**2026-12-08 (agent):** Built; both suites pass.
- **Walking in:** every building of a settlement (houses, barns and stables too; not wells, towers, wall pieces or mines) is a shell: walls with a door gap in the front, a floor, and its roof on its own. The bake levels the floor to the building's lowest corner, eases a 3 m apron in front of the door back to the ground, blocks a band 0.7 m each side of the footprint's edge (wide enough to be unbroken at any angle on the ~1 m cells), leaves a 2 m door gap, and blocks the large furniture. While the hunter or the camera is inside, the roof hides and the walls are cut down to 1.1 m, so the camera sees in from any angle. **Decided:** one storey everywhere (a two-storey house is one tall room).
- **Insides:** a kit per role (house, inn, smithy, shop and market, chapel, hall and keep, barn and stables, warehouse and granary, workshop, sawmill, smelter, net shed, windmill), laid along the walls by the building's id, clear of the doorway, the way down the middle and the counter; homes keep their town's trade (nets, ore and picks, axes and logs, sacks). The walls take the region's look; the furniture is placeholder (labelled AI), drawn instanced within 25, 40 or 60 m (Low, Medium, High). Doors swing open as anyone comes near; at night the nearest 3, 6 or 10 insides are lit.
- **Shopkeepers who sell:** 152 businesses (inns, chapels, smithies, markets, stalls, workshops, smelters and the trade buildings), each a shop asset made from its own line in `Assets/Editor/GreyboxSceneBuilder.Shops.cs` (generated once from the bake; edit it and run Refresh Content), keyed by its settlement and the building's key (its role and a count in the place). Each has its own buy share (110 to 175%) and sell share (55 to 80%, above the guild exchange's 50%, ADR 0016). Buying is `ActionKind.BuyWare` (28); the host takes the gold and fills the bag, or refuses with a reason the screen shows (too little gold, a full bag, already owned, shut at night: open 7:00 to 20:00). **Decided:** stock is unlimited; and since the bag had no size, a purchase now counts a bag of 40 pieces (gear, kits, scrolls) and stacks of 999 (`BagCapacity`, `StackLimit`), which nothing else uses yet. The shop screen is in every overworld scene now.
- **Not measured:** the guild town's frame time before and after on each level. The pictures and timings for ticket 173 include the guild town's edge (`.scratch/hunter-system/screenshots/173/town-edge_*.png`, 8 to 19 ms of views and drawing in batch mode), but a before needs the old build: that box stays open.
