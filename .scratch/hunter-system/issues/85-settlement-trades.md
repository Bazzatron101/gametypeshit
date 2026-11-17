# 85: Each place has a trade from where it stands

**What to build:** Give every settlement a trade that suits its surroundings, with buildings and props that show it. Split from ticket 82. The developer: "a town for lumber or mining or fishing and having buildings that match their locations".

**Blocked by:** 84: More building kinds (parent: 82)

**Status:** ready-for-human (open Assets/Scenes/Continent.unity, press Play and walk into Westkeep or Bay town (lumber), Snowfoot village (mining) and West island village (fishing); a banner names each place and its trade as you walk in)

- [x] **The trade comes from the place:** by the forest, lumber; by the mountains or steep ground, mining; by the sea, a river or a lake, fishing; on open flat land, farming (ticket 86). Worked out from the ground and the nature at bake time, and it can be set by hand per place in `ContinentLayout`
- [x] **Lumber:** a sawmill, log piles, a woodcutter's yard, felled stumps at the forest edge
- [x] **Mining:** a mine entrance in the nearest rock face, ore carts on a track, a smelter or forge, spoil heaps
- [x] **Fishing:** a jetty or docks out over the water, boats, fish-drying racks, a net shed. Any place by the water gets docks, whatever its trade
- [x] A place's trade is named on the map or the board (for example "Pinewatch, a lumber town")
- [x] Tests: each trade is chosen where it should be on the continent, and its buildings stand where they belong (docks over water and reachable from land, a mine at a rock face)

## Comments

**2026-11-17 (agent):** Built.

- **How the trade is chosen** (`TradeChooser`):
  - At bake time it measures a ring reaching 150 m past each place's edge: the share of water, of rock faces, and of dry land under forest.
  - Each share is compared with its own threshold: water 12%, rock 6%, forest 55%. The one that stands out most wins, and a place where none reaches its threshold farms.
  - A rock face is ground at least 30° steep that is not within 15 m of water, so river banks and sea cliffs don't count.
  - Forest is where the thick tree kinds' patches lie (`EnvironmentAsset.IsWoodland`, the kinds marked `tree`, 80 or more a hectare: the pines).
  - To set a trade by hand, give the place a trade in `ContinentLayout.Settlements` (for example `trade: SettlementTrade.Mining`) and rebuild the continent. The marker's `Trade` field does the same in the scene.
- **In the place**, on its streets (`TownPlanner.TradeRoles`):
  - lumber: a sawmill, a woodyard, a log pile;
  - mining: a smelter and a warehouse;
  - fishing: a net shed and two fish-drying racks;
  - farming: a granary and a barn (ticket 86 adds the fields).
- **Round the place** (`TradeGrounds`):
  - **Lumber:** 2 log piles between the place and the nearest forest, and up to 12 stumps where the forest begins. Trees keep clear of them, so this leaves a felled strip.
  - **Mining:** a mine with its back in the nearest rock face (up to 260 m out) and its door looking away from the rock. It has spoil heaps beside it and a cart track running from its door back towards the place, with an ore cart on the track.
  - **Docks:** every place with water within 30 m of its edge gets one. A fishing place gets up to two, and looks as far as 150 m.
    - Each dock starts on gentle dry ground, at 25° or less, so it can be walked onto from the land.
    - It reaches 8 to 18 m out over the water, 0.3 to 3.5 m above it, with boats moored alongside.
    - Docks are walkable decks, made the same way as the bridges.
  - Stumps and cart track are walked over; their ground is not blocked (`BuildingKind.walkable`).
- **Named in the game:** there is no map yet. A banner (`PlaceNameHud`) shows a place's name and trade as a player walks into it, for example "Westkeep, a lumber castle town". The trade is also in the map landmark's label, and the overworld asset now lists every settlement with its trade (`OverworldAsset.Settlements`), which ticket 91 can build on.
- **New placeholder art**, labelled AI: sawmill, woodyard, log pile, stump, mine entrance, spoil heap, cart track, ore cart, smelter, net shed, fish racks, boat, granary.

**The continent's trades:**

| Trade | Places |
|---|---|
| Lumber | Westkeep, Peninsula castle, Bay town |
| Mining | Snowfoot village, Southport, Greenmarch village |
| Fishing | West island village (2 docks), Stiltmoor (1 dock) |
| Farming | the other 9 |

The continent went from 436 buildings to 543.

Evidence:
- **886 EditMode tests pass**, including the new `SettlementTradeTest`.
  - The four trades on made-up land (a lake, a rock face, woods, open land).
  - Each trade's buildings stand in the place.
  - A mine at the foot of a rock face, with its door looking out.
  - Docks run out from walkable land over the water, with boats on the water.
  - Stumps stand at the forest edge.
  - On the baked continent: every place's trade fits its land, every trade appears, every mining place has its mine in rock, and every dock starts on ground that is walkable in the baked tiles.
- **45 PlayMode tests pass.**
- The continent was rebuilt.
- Not checked by eye.

Not done here, for the developer to decide:
- Some names don't match their trades, because the land doesn't support them:
  - Quarrygate has no steep ground within 150 m, so it farms.
  - Southport and Island port have no water near, so they don't fish.
  - Greenmarch village has 11% steep ground, so it mines. Its mine went in, but there was no room for spoil heaps or the cart track.

  Set these by hand in `ContinentLayout`, or rename the places. A place set to mining or fishing still gets no mine or docks if there is no rock face or water near it.
- The test patch was not re-baked. Its guild town has no trade, so nothing changes there except that the walk-in banner will not show until it is re-baked.
- No Fenward stilts (from ticket 84).
