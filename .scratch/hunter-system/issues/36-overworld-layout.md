# 36: Lay out the overworld

**What to build:** The layout of the walkable world the game is set in: where the guild town sits, which regions there are, what opens each one, where the gates stand, and how big it is. This replaces the spec's "gates are entered through the hub menu" (see ADR 0015, accepted). Layout only; building terrain, streaming and mounts are later tickets.

**Blocked by:** None

**Status:** done

- [x] Scale settled: ~10.5 × 7.5 km on the drawn map, ~40 minutes walking (2026-11-15; first aimed for an hour, ~12 × 7 km); grow if playtests say it is too close
- [x] Region list, order and what opens each one settled (first sketch, 2026-11-14; region sketch 2026-11-15)
- [x] Gate placement per region sketched (story gates and farming gates): gates sit at each region's important places; region sketch kept 2026-11-15
- [x] What physically stops a player entering a region that is not open yet: nothing physical; danger and no guild work there (see Comments)
- [x] Mounts: when you get one and how fast it is: at the D-rank promotion; 2× sprint, 16 m/s (2026-11-15)
- [x] ADR 0015 accepted, and the spec's non-goal and stories 40 and 48 rewritten (2026-11-15)

## Decided (developer, 2026-11-14)

- **A walkable overworld,** not only a map screen. You walk to the gates.
- **Mounts** make travel faster.
- **Size:** about an hour to run from one side of the map to the other.
- **The guild town (the hub) is on the west edge,** and the world unrolls east, away from it. The S-rank end story lies at the far east.
- **Regions open by story beats as well as ranks,** unevenly: some ranks open two regions, some none.
- **Light danger outside dungeons:** a few roaming monsters and spots that leaked from gates. Real fights stay in the dungeons.
- **Co-op:** players roam freely and regroup at a gate to go in together.

## First sketch (agent, to change freely; names are placeholders)

West to east:

| Region | Opens | Feel |
| --- | --- | --- |
| Guild town | Start | The hub: gate board (intel), storage, shop. Safe. |
| Greenmarch | Start | Farms and woods around the town. E-rank gates. The first gate is a small, cramped, quiet place close to town (ticket 16's tone). |
| Fenward mire | D promotion | Marsh south of the road. D-rank gates. |
| Brokenstone hills | A story beat during C | Quarries and old ruins north of the road. C-rank gates. |
| Ashen steppe | B promotion | Open plains; the steppe gives mounts room to run. |
| Saltreach coast | B specialty quests (ticket 26) | Northern coast; specialty quest gates. B opens two regions. |
| (none) | A promotion | No new region. A-rank gates open inside regions you already know, so old ground turns dangerous again (spec story 11, in reverse). |
| Riftlands | S story | The far east, where the gates come from. Ties into the hook (ticket 16, still open). |

- **Main road** runs west to east through every region, so the way forward is never in doubt.
- ~~**Region borders** with guild wardens or natural barriers.~~ Replaced: no walls; danger and the guild's work keep you out (see Comments).

## Scale, worked out from the current tuning

`PlayerTuning`: walking 5 m/s; sprint 160 % = 8 m/s.

| Crossing takes an hour… | Road length | Map size (road winds ~1.5× straight) | For comparison |
| --- | --- | --- | --- |
| walking (5 m/s) | ~18 km | ~12 × 7 km (~85 km²) | About the size of the biggest open-world games |
| sprinting (8 m/s) | ~29 km | ~19 × 10 km (~190 km²) | Over twice that |

~~A mount at 3× sprint (24 m/s) crosses the walking-size map in about 12 minutes.~~ Settled at 2× sprint (16 m/s), about 19 minutes (see Comments).

Either size is far more ground than can be built by hand at ~250 hours a year (spec, "Capacity reality"). It is only possible with generated terrain, hand-placed points of interest (gates, camps, landmarks, the road), and a lot of plain land between them. Worth deciding before any terrain is built.

## Open questions

1. ~~**Scale**~~ Settled: an hour at walking speed (see Comments).
2. ~~**The gate board**~~ Settled: intel and send party (see Comments). A gate's entrance in the world uses the same ready check (see Comments).
3. ~~**Mounts: when**~~ Settled: at the D-rank promotion (see Comments). Guests without a mount walk (see Comments).
4. ~~**Joining**~~ Settled: next to the host (see Comments).
5. ~~**Leaked danger**~~ Settled: matches nearby gates (see Comments).

## Comments

**2026-11-14 (developer, recorded by agent):** Scale decided: **an hour to cross at walking pace.**
- Walking 5 m/s for an hour: a main road of about 18 km, winding across a map of about 12 × 7 km (~85 km²).
- Sprinting (8 m/s) crosses it in about 38 minutes; a mount at 3× sprint, in about 12.
- With the origin at the map's centre, nothing is more than ~7 km out, so float precision is fine without a floating origin.
- If walking or sprint speed is retuned for combat, the map's size stays the same; the crossing time changes instead.

**2026-11-14 (developer, recorded by agent):** The gate board does **intel and sends the party.**
- It gives intel on gates (ticket 20) and can send the whole party into any gate the host's world has already found, as it does today (ADR 0008's ready check and host start stay).
- A gate has to be found by walking to it first; after that, the board saves the trip. This keeps spec story 40 ("no travel I do not enjoy") for repeat runs, while the first visit is a journey.
- The list of found gates belongs to the host's world (`WorldRecord`).

**2026-11-14 (developer, recorded by agent):** The first mount comes with the **D-rank promotion.**
- It arrives with the class choice (ticket 24) and Fenward mire opening, so the world gets bigger and faster to cross at the same moment.
- E-rank is all on foot, inside the Greenmarch, which fits the small, weak start (ticket 16).
- The mount belongs to the character (ADR 0005), so a guest brings their own; a guest still at E-rank has none.

**2026-11-14 (developer, recorded by agent):** A player who joins while the host is in the overworld **appears next to the host.**
- The other join rules stay: during a run, at the latest checkpoint (ADR 0003); while the host is in the guild town, in the town (ADR 0008), which is next to the host anyway.
- If the host is in a region the joining character has never seen, they still appear there: map progress is the host's world's (spec story 71).
- If the host is mid-fight with leaked monsters, the joiner lands in that fight. Fine for light danger; revisit if it feels bad.

**2026-11-14 (developer, recorded by agent):** Leaked monsters **match the gates near them.**
- Each gate leaks a few of its own enemies (its rank, its enemy types) into the ground around it. Danger follows the gates, not the region.
- So when A-rank gates open in old regions, the land around them turns dangerous too, which is the point of A opening no new region.
- A gate's surroundings warn you what is inside before you go in, alongside the board's intel (ticket 20).
- Still to settle: how far the leak reaches, whether it shows (a scorched ring, a darker sky), and whether clearing a gate stops its leak for a while.

**2026-11-14 (developer, recorded by agent):** A guest without a mount **just walks.** No riding double, no loaned mounts.
- They fall behind on long trips; the party can wait, or go home and use the gate board, which sends everyone into a found gate wherever they stand.
- Joining appears next to the host, so a late guest starts with the party at least.
- Revisit if playtests show unmounted guests left behind often.

**2026-11-14 (developer, recorded by agent):** A gate's entrance out in the world uses **the same ready check as the board** (ADR 0008).
- Walking up to the entrance opens the same list: the gate, the party, who is ready. Each player marks themselves ready; only the host starts, and only when everyone present is ready.
- The whole party goes in together, wherever they stand, as from the board. So a guest still walking does not need to arrive first.
- Readiness exists at the board and at gate entrances, and is cleared on the way in, on the way home, and when a connection drops, as today.

**2026-11-14 (developer, recorded by agent):** Regions that are not open yet have **no wall.** The developer: "The area is to dangerous and the player has no or very little quests that the guild will let the do in that town".
- You can walk anywhere from the start. A region "opening" means the guild starts giving you work there, not that a way in appears.
- **Danger keeps you out,** and the danger is the enemies there (developer: "dangerous in terms of enemies in the area"), not the land itself: no poison swamps, storms or cliffs. A region's gates are above your rank, and the monsters they leak (which match the gates) are far too strong for a low-rank hunter.
- This sits with "light danger": there are still only a few monsters outside dungeons, but in a region above your rank each one can kill you.
- **No work keeps you out:** the guild in that region's town offers you no quests, or very few, until your rank or the story allows it. Opening a region = its town's guild unlocks your quests there.
- This drops the guild wardens and natural barriers from the first sketch. Story-opened regions (Brokenstone hills, the Riftlands) open the same way: the story makes the guild hand out work there.
- **New from this:** each region has a town with a guild branch (the sketch had only one town). The guild town on the west edge stays the hub.
- Still to settle: can a party go through a gate in a region the guild has not opened for them? Settled below: yes.

**2026-11-14 (developer, recorded by agent):** A party **can go through any gate it reaches, at its own risk,** even in a region the guild has not opened for them.
- The gate's ready check works as anywhere else; no licence is checked.
- The gate is at its own rank: no scaling down for a weak party (the spec rules out player-power and level scaling). Party-size scaling (ticket 27) still applies.
- Coming home and dying work as in any gate (ADR 0006, 0008).
- **The gate board** (developer, 2026-11-14): "you can only go to gates that you have found and are licensed for". The board sends the party only into gates that are both found and in a region the guild has opened for them. A gate beyond your licence has to be walked to every time. (Recorded as the board's rule; walking into an unlicensed gate at your own risk stays.)
- Still to settle: does a clear beyond your licence count for anything with the guild (promotion, story), or only the loot? Settled below.

**2026-11-14 (developer, recorded by agent):** A clear beyond your licence **counts, but with reduced rewards and XP from the guild.** The developer: "counts but reduced rewards and xp for the guilds".
- The clear is recorded in the host's world like any other (ADR 0008), and the guild knows about it.
- The guild pays less for it: a reduced clear reward and reduced XP. The reduction is a configuration value, not a code constant (spec: curves are configuration).
- **The reduced XP is the character's XP** (developer, 2026-11-14). No separate guild standing.
- Still to settle: by how much it is reduced, and whether loot from the gate itself is reduced too.

**2026-11-15 (developer, recorded by agent):** A clear beyond your licence pays **25 %**: the guild's clear reward and the character's XP for it are a quarter of normal. Kept as a configuration value. Loot dropped inside the gate is not cut (settled below).

**2026-11-15 (developer, recorded by agent):** **Where gates stand and how far leaks reach.** The developer: "The gates are centred around important things in the regions so they will reach to either near the entrance of the town or hits the roads to attack supply carts".
- **Gates sit at a region's important places** (its landmarks, mines, shrines, crossings), not scattered at random. Each region's gate layout starts from its list of important places.
- **A leak reaches outward until it meets something people use:** it can come right up near a town's entrance, or reach the road.
- **Supply carts** travel the roads between towns, and leaked monsters attack them. New: carts are NPC traffic on the roads, and a road near an active gate is where you meet trouble.
- Still to settle: ~~whether you can see where a leak is~~ (settled below: no), ~~whether clearing a gate stops its leak for a while~~ (settled below: yes), and what happens when a cart is attacked (settled below: a reward for defending).

**2026-11-15 (developer, recorded by agent):** An attacked supply cart is **a reward for defending it.**
- Saving a cart pays a reward; losing one costs nothing beyond the missed reward. Towns do not run short.
- The reward is a configuration value. Still open: who in a co-op party gets it (everyone nearby, as with clears?), and whether it is coin, XP or items.

**2026-11-15 (developer, recorded by agent):** A leak is **not visible.** No scorched ground or darker sky: you find out when its monsters show up.
- The gate itself can still be seen; only how far its leak reaches is hidden.
- The board's intel (ticket 20) is the way to learn about a leak before meeting it. Settled 2026-11-17: intel includes the leak radius (see below).

**2026-11-15 (developer, recorded by agent):** Clearing a gate **stops its leak for a while.**
- After a clear, the gate's leaked monsters stop coming and the ground around it (the road, the town's entrance) is safe; then the leak starts again.
- How long is a configuration value. Suggested: measured in play time in the host's world, so it does not run out while nobody is playing.
- Clearing a gate near a road or a town is worth doing for the safety, not only the loot.
- Still open: does the pause belong to the host's world (everyone sees the road safe), as with other world progress? Suggested yes (spec story 71).

**2026-11-15 (developer, recorded by agent):** Loot inside a gate beyond your licence is **full loot.** Only the guild's clear reward and the XP are cut to 25 %; what drops in the dungeon is unchanged. So going past your licence is a risk that can still pay in items.

**2026-11-15 (developer, recorded by agent):** Three more.

**Cart reward.** The developer: "All player that protect the cart can get information with where the gate is or gold".
- Every player who helped protect the cart gets the reward, not only the host or whoever landed the last hit.
- The reward is either a gate's location (it becomes found, see below) or gold. Who gets which is random (settled below).

**How long a cleared gate stays quiet.** The developer: "Until a story event happens for it to open or it will be unlocked for a harder challenge at the guild".
- A cleared gate stops leaking and stays quiet with no timer. It wakes again only when:
  - **a story event** reopens it, or
  - **the guild** reopens it as a harder challenge (a higher-rank version of the same gate, offered at the guild).
- This replaces the suggested play-time timer. The quiet state belongs to the host's world, like clears.
- A harder reopened gate leaks again at its new strength (settled below).

**Finding gates.** The developer: "The gates will be hidden for the player until they find it for most of them but for some the guild already knows where they are".
- Most gates are **hidden** (not on the map, not on the board) until a player walks to them, or learns where one is from a cart reward.
- **Some gates the guild already knows:** they count as found from the start (or from when their region opens) and show on the board and map.
- Which gates are guild-known is set per gate in its data: story gates and each region's first gate (settled below).
- Found gates belong to the host's world (`WorldRecord`), so a guest's cart reward reveals the gate for the whole party.

**2026-11-15 (developer, recorded by agent):** The guild knows **the story gates and each region's first gate.**
- They count as found once their region opens, and show on the board and the map, so the way forward is never hidden.
- Every other gate (side gates, farming gates) is hidden until walked to or learned from a cart.
- In a gate's data this is one flag ("known to the guild"), set on story gates and on the first gate of each region.

**2026-11-15 (developer, recorded by agent):** The cart reward is **random**, rolled for each player who protected it: gold, or a hidden gate's location. (Refined 2026-11-17: the information is an area, not an exact spot. See below.)
- The chance of each is a configuration value.
- If no hidden gate is left to reveal (suggested: in the cart's region), the roll gives gold.
- A revealed location is world progress, so one player's roll reveals the gate for the whole party.

**2026-11-15 (developer, recorded by agent):** A gate the guild reopens as a harder challenge **leaks again, at its new strength.**
- Its leaked monsters match the harder version (rank and enemies), so a road that was safe in early ranks can turn deadly later. This is how A-rank's "old ground turns dangerous" works.
- A story event that reopens a gate works the same way: the reopened gate leaks at whatever strength the story sets.
- Clearing the harder version quiets it again, until the next reopening.

**2026-11-15 (agent, for the developer to change freely):** **Region sketch: towns, important places and gates.** All names are placeholders. Distances are on the ~12 × 7 km map, measured from the west edge (x) and the south edge (y). The main road runs west to east at about y 3.5 km, with short spurs to towns off it. "Known" = known to the guild (story gates and each region's first gate); "hidden" = found by walking or from a cart.

*Greenmarch* (E, open from the start; x 0–3.5 km). Farms, woods and a river ford.
- **Town:** the guild town (the hub), x 0.5 km, on the road.
- **The old mill** → *Mill cellar*: the first gate, known, story. 1 km from town. Small, cramped and quiet (ticket 16's tone).
- **The barrow hill** → *Barrow*: known, story; its clear leads to the D-rank promotion.
- **Thornwood** → *Thornwood hollow*: hidden, farming.
- **Greywater ford** (where the road crosses the river) → *Ford gate*: hidden. It leaks onto the road at the ford: the first place carts get attacked.

*Fenward mire* (D promotion; south of the road, x 3.5–6.5 km). Marsh, peat, drowned buildings.
- **Town:** Stiltmoor, on stilts at the mire's edge, a short spur south of the road.
- **The drowned chapel** → *Drowned chapel*: first gate, known.
- **Heron isle** → *Heron isle*: known, story.
- **The peat cutters' camp** → *Peat camp*: hidden. Close to Stiltmoor, so its leak reaches the town's entrance.
- **The sunken causeway** → *Causeway gate*: hidden. Leaks onto the road.

*Brokenstone hills* (a story beat during C; north of the road, x 3.5–6.5 km). Quarries, ruins, old mines.
- **Town:** Quarrygate, at the foot of the hills, a short spur north of the road.
- **The great quarry** → *Great quarry*: first gate, known.
- **The collapsed mine** → *Deep mine*: known, story (the beat that opens the region happens here or leads here).
- **The watchtower ruins** → *Watchtower*: hidden. Overlooks the road; leaks onto it.
- **The cairn field** → *Cairns*: hidden, farming.
- C-rank before the story beat: the guild offers C-rank versions of found gates in the Greenmarch and Fenward mire (harder reopenings), so C has work before its region opens.

*Ashen steppe* (B promotion; south of the road, x 6.5–9.5 km). Open grass, burnt stone, room for mounts to run.
- **Town:** Ember crossing, a caravan town on the road. Most supply carts start or stop here.
- **The standing stones** → *Stone ring*: first gate, known.
- **The old battlefield** → *Battlefield*: known, story. A good place for the first raid gate (ticket 29).
- **The dry riverbed** → *Riverbed gate*: hidden. Leaks onto the road.
- **The herd grounds** → *Herd grounds*: hidden, farming.

*Saltreach coast* (B specialty quests, ticket 26; north of the road, x 6.5–9.5 km). Cliffs, a harbour, sea caves.
- **Town:** Saltreach harbour, on a spur north to the coast.
- **The lighthouse** → *Lighthouse*: first gate, known.
- **Four specialty quest gates,** one per class (Warrior, Rogue, Archer, Wizard), all known, story. Each sits at its own place: the cliff monastery, the smugglers' caves, the clifftop eyrie, the drowned library.
- **Wreck cove** → *Wreck cove*: hidden, farming.

*Riftlands* (S story; x 9.5–12 km). Waits on the story hook (ticket 16) for its look and places.
- **Town:** Farwatch, the guild's last outpost, at the road's end.
- **Three story gates, all known:** an outpost gate, one deeper in, and the Rift itself at the far east.

*A-rank:* no new region. The guild reopens found gates across the map as A-rank challenges, and they leak at their new strength.

**Count:** 25 gates (4 + 4 + 4 + 4 + 6 + 3; the raid can be the battlefield gate). Every one can be reopened harder, which is how the spec's 40 to 60 gates are reached without building that many places.

Still to settle: names, which places carry which story beats (waits partly on the hook, ticket 16), and the raid gate's place.

**2026-11-15 (developer, recorded by agent):** The region sketch is **kept** as the starting layout. More towns may be added later ("we may add more towns in the end"), so the layout should leave room for them: one town per region is the minimum, not a rule.

**2026-11-15 (developer, recorded by agent):** A mount runs at **2× sprint: 16 m/s.** The ~18 km road takes about 19 minutes mounted (an hour walking, ~38 minutes sprinting). This replaces the 3× (24 m/s, ~12 minutes) used in the earlier notes. Kept as a configuration value, like walking and sprint speed.

**2026-11-15 (agent, for the developer):** **Region sketch redone on the developer's map** (`docs/maps/overworld-reference.webp`). This replaces the rectangle sketch's geography; every rule above stays. Positions are given as places on the drawing. Crossed swords on the drawing are gate sites; the in-game map would only show gates that are found.

*Map changes that come with the drawing:*
- **Shape and size:** the land is about 4:3, so about **10.5 × 7.5 km** keeps the area and the hour on foot (the roads wind).
- **The hub is on the west island,** joined to the mainland by the bridge. Still the west edge; a small, safe start with the world across the bridge.
- **The Riftlands are the south-east island,** reached by ship from the south port. The ship sails when the S story says so.
- **More towns:** the drawing has about 25 settlements and 6 castles. About 8 are guild towns (listed below); the rest start as villages and landmarks and can be upgraded later.
- **New ground:** the snowy mountains (centre-south) and the south peninsula with its port. Put with the Riftlands for now, as the way to the ship (see the open question at the end).

| Region | Where on the map | Opens | Guild town(s) | Gates (known / hidden) |
| --- | --- | --- | --- | --- |
| **Greenmarch** | West island, the bridge, the north-west lobe and the west-central plain | Start | **Guild town** (the hub: the blue-spired town on the west island); **Westkeep** (the castle on the west-central plain) | Mill cellar: island crossed swords, first gate, known, story. Barrow: crossed swords in the north-west mountains, known, story (to D). Bridge gate: crossed swords at the bridge, hidden, leaks onto the bridge road (first cart attacks). Thornwood hollow: crossed swords on the north-west coast, hidden, farming. |
| **Fenward mire** | South-west lobe, inside the west-coast mountain range | D promotion | **Stiltmoor** (the town in the middle of the south-west lobe) | Drowned chapel: crossed swords at the far south-west, first, known. Heron isle: known, story (not drawn yet). Peat camp: hidden, near Stiltmoor, leaks to its entrance. Causeway gate: crossed swords where the road leaves the west-central plain, hidden, leaks onto the road. |
| **Brokenstone hills** | The diagonal mountain range across the middle | Story beat during C | **Quarrygate** (the castle north-east of the range) | Great quarry: crossed swords in the middle of the range, first, known. Deep mine: crossed swords at the range's north end, known, story. Watchtower: crossed swords at the Quarrygate castle, hidden, leaks to its entrance. Cairns: crossed swords at the range's south end, hidden, farming. |
| **Ashen steppe** | Eastern plains, south of the north-east mountains | B promotion | **Ember crossing** (the town in the south-east of the plains) | Stone ring: crossed swords in the east plains, first, known. Battlefield: crossed swords below the north-east mountains, known, story; the raid gate (ticket 29). Riverbed gate and herd grounds: hidden. |
| **Saltreach coast** | North-east lobe and the east coast | B specialty quests | **Saltreach** (the castle on the east coast) | Lighthouse: crossed swords in the far north-east, first, known. Four specialty quest gates (one per class), known, story: in the north-east mountains and along the coast (not drawn yet). Wreck cove: hidden. |
| **Riftlands** | Snowy mountains, the south peninsula, and the south-east island | S story | **Southport** (the port town with the ship); **Farwatch** (the castle on the south-east island) | Snow pass: crossed swords in the snowy mountains, known, story. South gate: crossed swords south of the snow, hidden. The Rift: Farwatch's crossed swords on the island, known, story (the end). |

*A-rank:* still no new region; the guild reopens found gates across the map, harder.

Still the same count (about 25 gates) and every gate can be reopened harder. Some known gates are not on the drawing yet (Heron isle, the four specialty gates); they need crossed swords added.

**Settled (kept for S, see below):** the snowy mountains and south peninsula are a lot of ground to leave to the S story. Alternative: they open with a story beat during A, so A-rank gets one region after all, and only the island stays for S.

**2026-11-15 (developer, recorded by agent):** The snowy mountains and the south peninsula are **kept for the S story**, with the south-east island: the Riftlands are all three. A-rank still opens no new region. Like everywhere else they have no walls; until the S story they are simply too dangerous and the guild gives no work there.

**2026-11-15 (developer, recorded by agent):** **Size kept at about 10.5 × 7.5 km for now;** make it bigger if it feels too close in playtests.
- Correction to the earlier note: on the drawn map the longest road (west island to the east coast) is roughly 11–13 km, so a crossing is about **40 minutes walking**, ~25 sprinting, ~13 mounted, not the hour first aimed for.
- About 60–70 places (31 settlements, ~25 gates, landmarks) over ~50 km² of land: a new place about every 850 m, ~3 min walking or ~1 min mounted.
- Gaps are filled with cheap things the design already has: supply carts, leaked monsters, camps, shrines, ruins and viewpoints.
- **Playtest check:** if it feels too close, grow the map (scale the terrain; keep the drawing). Winding the roads more is the cheaper way to add travel time.

**2026-11-15 (developer, recorded by agent):** The game ends with the player helping the continent's best adventuring guild beat an S-rank dungeon (ticket 16). On this map that dungeon is the Rift on the south-east island, at the end of the Riftlands. There are several guilds on the continent; where the best guild is based is still open (Farwatch, the castle on the island, is a candidate, or one of the mainland strongholds).

**2026-11-15 (developer, recorded by agent):** After the main campaign's end (the demon king's death, ticket 16), **the gates slowly close.** The overworld calms down: leaks stop as their gates close. A closed gate stops leaking but can still be replayed (ticket 16).

**2026-11-15 (developer, recorded by agent):** After the demon king, **demon princes rise up** (the S story's enemies, ticket 16), and **other lands** with their own problems lie off this map (later content). The Riftlands' S gates are suggested to be the princes' gates.

**2026-11-15 (developer, recorded by agent):** **Fast travel: free waystones.**
- Touch a waystone once and it is yours; after that, travel between your waystones for free at any time.
- Suggested, to confirm: one in each guild town and a few at crossroads and region edges; none inside dungeons.
- Suggested: waystones are the host's world's progress (like found gates), and travelling moves the whole party, as the board does. Or each player travels alone; to settle.

**2026-11-15 (developer, recorded by agent):** **Mountains: some are climbable.**
- Most mountains are too steep and are crossed through passes and roads.
- Marked cliffs and paths can be climbed, leading to hidden gates, viewpoints and shortcuts.
- Only the climbable parts need to be playable on their slopes, which keeps the terrain work down. The marking should read clearly (ledges, vines, a different rock).

**2026-11-15 (developer, recorded by agent):** **The sea: shallows only.**
- Players can wade in shallow water near the shore; deep water turns them back. No swimming, no small boats.
- The coast is the edge of the world. The bridge joins the west island to the mainland, and the ship to the south-east island is the only way across the sea (it sails when the S story says so).

**2026-11-15 (developer, recorded by agent):** **The demon king's gate is hidden under Saltreach,** the castle on the east coast.
- It is the main campaign's final dungeon (A-rank, story), the last stronghold before the sea and the Riftlands.
- Players spend B-rank in Saltreach (the specialty quests) without knowing what is beneath it. The gate is hidden, and stays hidden until the A-rank story reveals it.
- After the demon king dies, his gate closes like the others but stays replayable (ticket 16).

**2026-11-15 (developer, recorded by agent):** **Guilds: yours, plus rivals.**
- The player's guild has branches in most towns. A few towns belong to rival guilds, which have their own quests (and their own view of you).
- The best guild on the continent has its seat in **the north-west castle** (developer, 2026-11-15), in the Greenmarch's north-west mountains near the start. You see them early and look up to them all game; at the S story you help them.
- To settle: which towns are rivals', whether the 25 % rule for unlicensed clears and the "found and licensed" board rule apply the same at a rival's board, and whether rival guilds also hand out promotions.

*Strongholds after these answers (the drawing's five castles):* the north-west castle (the best guild's seat, a rival guild), Westkeep (your guild), Quarrygate (your guild), Saltreach (your guild; the demon king's gate hidden beneath), Farwatch (on the south-east island, S story).

**2026-11-15 (developer, recorded by agent):** **The smaller map questions.**
- **Waystones:** each player travels alone (matches free roam; the gate's ready check regroups the party). Placement: one in each guild town plus a few at crossroads and region edges; none in dungeons.
- **Villages:** each of the ~23 villages has an inn and one quest giver with a small quest.
- **Confirmed:** a paused leak belongs to the host's world (everyone sees the road safe); closed gates look sealed after the main game but stay replayable; the first raid gate is the battlefield in the Ashen steppe.
- **Rival guilds:** Stiltmoor (Fenward mire) and Ember crossing (Ashen steppe) are run by rival guilds, as is the best guild's north-west castle. Your own guild runs the other guild towns.
- **Standing with rival guilds** sets their pay: it starts at **50 %** with low standing and rises as standing grows. Standing is raised by **their own quests only** (each rival guild has a quest line). Your own guild pays in full. This adds a standing per rival guild, which the earlier "no separate guild standing" did not have (that was about the XP cut for unlicensed clears, which stays on character XP).
  - Settled below: the cuts stack, any guild can promote you (rivals ask more), and full standing pays 100 %.
- **Gate spots:** the crossed swords on the drawing are where the developer thinks gates can go ("the sword crossing and the places where I thinking gates can go"). There are 16 crossed swords; the region sketch has about 25 gates plus the demon king's hidden gate under Saltreach (not drawn, on purpose). The gates without crossed swords (Heron isle, the four specialty gates, and the hidden peat camp, riverbed, herd grounds and wreck cove) need spots from the developer.
- **Names:** the developer will write them. Placeholders stay until then.

**2026-11-15 (developer, recorded by agent):** The developer will **mark the nine missing gates on the drawing** (Heron isle; the four specialty gates; the peat camp, riverbed, herd grounds and wreck cove). Waiting on the updated `docs/maps/overworld-reference.webp`; the demon king's gate under Saltreach stays unmarked.

**2026-11-15 (developer, recorded by agent):** **Rival pay and promotions.** The developer: "itll stack and you can be promoted by anyone itll just require more from other guilds".
- **The cuts stack:** a clear beyond your licence at a rival's board pays 25 % × the rival's standing pay (12.5 % at low standing, 50 % × 25 %).
- **Any guild can promote you,** your own or a rival. A rival guild asks more for the same promotion (for example more clears or a harder promotion quest). How much more is a configuration value.
- Rank is one licence however you earned it: a promotion from a rival counts everywhere.
- **Full standing with a rival pays 100 %,** the same as your own guild (developer, 2026-11-15). Standing runs from 50 % to 100 %.

**2026-11-15 (agent):** The engine work that follows this layout is written up as tickets 37 to 45: the simulation's ground (37), the overworld as a place (38), the terrain pipeline and a 1 km test patch (39), streaming (40), sending each client only what is near it (41), mounts (42), roaming monsters and bots on real ground (43), a spread-out stress test (44), and the full map (45). All are needs-triage.

**2026-11-15 (developer, recorded by agent):** **Updated drawing** (`docs/maps/overworld-reference.webp`, replacing the first one; the old one is in git history). The developer marked the missing gates and added two things:
- **Red dashed lines are leak zones:** each outlines how far a gate's leaked monsters reach. As agreed, they run up to town entrances and over roads. Zones are drawn for design; in game they stay invisible (leaks are found by meeting the monsters).
- **Some gates appear later, through story events.** These do not exist at the start (not merely hidden): a story event opens them, and only then do they leak. So a gate is one of three kinds: known to the guild, hidden until found, or appearing through the story. Which crossed swords are story-appearing gates is to be listed.

New ground on the updated drawing:
- **A small islet off the far west coast,** reached by a dashed path from a cave on the south-west coast. Read as a walkable shallows path (fits "shallows only"); to confirm.
- **A small island south of the south-west lobe,** joined by a bridge to the south peninsula, with gates of its own.
- **More gates along the north coast and in the far north-east.**

Still to settle: which crossed swords are which gate (the region table predates the new marks), and which ones appear through story events.

**2026-11-15 (agent):** The crossed swords on the updated drawing are numbered **1 to 26** in `docs/maps/overworld-gates-numbered.png` (roughly top to bottom, west to east). The developer is to say which gate each number is and which ones appear through story events.

**2026-11-15 (developer, recorded by agent):** **Why some gates spawn later.** The developer: "so that the world doesnt feel like its filled with monsters everywhere and itll feel like we are fighting back the monsters until a big story event happens".
- **Pacing of the world's danger:** the world starts with few active gates. Clearing them quiets their leaks, so through the early and middle game the player visibly pushes the monsters back.
- **Then a big story event** spawns new gates (the story-appearing kind) and the danger surges again.
- So the overworld's danger follows the story: calm start → pushed back by the player → surge at the big event → (after the main game) gates slowly close.
- Still to settle: which story event (or events) spawns them, and which numbered sites (1–26) are story-spawned.

**2026-11-15 (developer, recorded by agent):** Story-spawned gates come from **several smaller story events,** not one big one.
- Each event spawns a few new gates (with their leaks), so danger rises in steps: the player pushes back, an event brings a new wave, the player pushes back again.
- This replaces "a big story event" above. Each event's gates are listed with the event when the story beats are written (ticket 16).
- Still to settle: which numbered sites (1–26) are story-spawned, and which event spawns each.

**2026-11-15 (developer playtest, recorded by agent):** Walking the test patch, the map "feels big with the movement speed". Nothing changed yet. Options when this is decided: leave it until mounts (ticket 42) and buildings (ticket 49) make the ground feel less empty, raise walking or sprint speed (the map stays the same size; crossing time drops), or shrink the map before ticket 45 builds it.

**2026-11-16 (developer, recorded by agent):** Towns and the land need nature and buildings; they are empty for now. That is ticket 49 (placeholders first).

**2026-11-16 (developer: "do what you think is best and I'll change them when I need to"; agent's assignment):** Every numbered site in `docs/maps/overworld-gates-numbered.png` now has a gate (in `ContinentLayout`, ticket 45):

| # | Gate | Region | # | Gate | Region |
| --- | --- | --- | --- | --- | --- |
| 1 | Barrow | greenmarch | 14 | Wreck cove | saltreach |
| 2 | Thornwood hollow | greenmarch | 15 | Herd grounds (moved off the snowy ridge, into its foothills) | ashen |
| 3 | Class quest: north coast | saltreach | 16 | Peat camp | fenward |
| 4 | Lighthouse | saltreach | 17 | Snow pass | riftlands |
| 5 | Class quest: north-east coast | saltreach | 18 | Riverbed gate (by Quarry brook) | brokenstone |
| 6 | Deep mine | brokenstone | 19 | Causeway gate | fenward |
| 7 | Old well (the spare: a farming gate) | greenmarch | 20 | Cairns | brokenstone |
| 8 | Watchtower | brokenstone | 21 | Heron isle | fenward |
| 9 | Battlefield | ashen | 22 | The Rift | riftlands |
| 10 | Stone ring | ashen | 23 | Class quest: south island north | saltreach |
| 11 | Bridge gate | greenmarch | 24 | South gate | riftlands |
| 12 | Great quarry | brokenstone | 25 | Drowned chapel | fenward |
| 13 | Mill cellar (Goblin Warren) | greenmarch | 26 | Class quest: south island south | saltreach |

- The four class quest gates went to the coastal sites, as the region sketch put them "along the coast"; two are on the small south island, far from Saltreach.
- The Riverbed gate sits in the Brokenstone hills by Quarry brook, not the Ashen steppe as the region table had it: site 18 is there.
- Heron isle (21) is the islet off the far west coast, reached by a narrow shallows causeway from the cave (now land in the elevation map).
- The demon king's gate under Saltreach stays unmarked. Story-spawned sites are still to choose.

**2026-11-17 (agent):** Closed. Every box is ticked and all five open questions are settled (see Comments). The terrain, streaming and mounts are built in tickets 39-45.

**2026-11-17 (developer, recorded by agent):** **What the cart reward pays.** The developer: "for the gold reward it wont be a lot of gold but the information ill give the payer a area if they have no intel on the gate or itll reduce the area of the gate if they have some information in it already".
- **Gold:** a small amount. A cart is a nice bonus, not a way to farm money. The amount is a configuration value.
- **Information is an area, not an exact spot.** It does not mark the gate as found.
  - **No intel on the gate yet:** the reward shows an area on the map that the gate is somewhere inside.
  - **Some intel already:** the reward shrinks that area around the gate.
  - The gate is still found only by walking to it. This replaces "reveals the gate" in the earlier comments: a cart reward narrows the search instead.
- The intel belongs to the host's world, like found gates, so one player's reward narrows the area for the whole party.
- Still to settle:
  - ~~How big the first area is~~ Settled below: the leak radius. How much each reward shrinks it is still open.
  - ~~Whether enough rewards can shrink it to the exact spot~~ Settled below: yes.
  - ~~Which gate a reward points at~~ Settled below: a gate that already exists in the world.

**2026-11-17 (developer, recorded by agent):** **Gate intel includes the leak radius** (developer: "lead radius", read as leak radius). The board's intel on a gate says how far its leak reaches, so a party can learn which roads and town entrances are at risk before meeting the monsters. The leak itself stays invisible in the world. Recorded on ticket 20 too.

**2026-11-17 (developer, recorded by agent):** **How cart intel narrows down a gate.** The developer: "the first intel will show the leak radius and it will shrink enough to show the exact gate point. it will show a existing gate so the play will have to go to the guild to collect a bounty for the gate".
- **First reward on a gate:** the area shown is the gate's leak radius, centred on the gate.
  - Why (developer): "the leak boarder is a easy way for us to give a start for the gates location and we will shrink it after that". Every gate already has a leak border, so it is a ready-made first area that needs no extra data.
- **Each later reward** shrinks the area, and enough of them show the gate's exact point.
- **The gate is one that already exists** in the world (a hidden gate, not one made up for the reward).
- **The bounty:** a gate learned this way has a bounty at the guild, and the player goes to the guild to collect it.
- Still to settle:
  - ~~How many rewards it takes to pinpoint a gate~~ Settled below: five.
  - ~~Whether the bounty is taken before or claimed after~~ Settled below: claimed after.
  - ~~What the bounty pays~~ Settled below: gold and development of the town. The 25 % beyond-licence cut applies to the gold only; development is a fixed amount (ticket 91).

**2026-11-17 (developer, recorded by agent):** The bounty is **claimed after the clear.** Nothing is taken at the guild first: clear the gate, then go back to the guild to collect the bounty.

**2026-11-17 (developer, recorded by agent):** **Five cart protections reveal a gate.** The developer: "5 protection quests will lead to the gate to be revealed".
- The first shows the leak border; each of the next ones shrinks the area; the fifth reveals the gate's exact point.
- Five is a configuration value, so it can be tuned after playtests.
- ~~Whether all five protections count, or only information rolls~~ Settled below: all five count.

**2026-11-17 (developer, recorded by agent):** **Every protection counts** toward the five, whatever the random roll gave. A gate is revealed after five protected carts.
- Still to settle: since every protection moves the search on, what the gold-or-information roll still decides (for example, whether an information roll moves the search further than a gold one).

**2026-11-17 (developer, recorded by agent):** **The bounty pays gold and develops the town.** The developer: "the bounty will pay with gold and development of the location here the bounty was claimed/made".
- The player gets gold.
- The town whose guild posted the bounty, and where it is claimed, develops.
- **New:** towns can develop (ticket 91, needs triage). Settlements today (tickets 82-89) are generated with no growth. Still to settle: what development changes in a town (more buildings, more trades, better shops, a bigger reach), whether it belongs to the host's world like other progress, and whether bounties are the only thing that develops a town.

**2026-11-18 (developer, recorded by agent):** **The gates open at the start,** and the race each one spawns. This settles which sites are story-spawned: every gate not on this list appears later through a story event.

| Gate (site) | Region | Races |
| --- | --- | --- |
| Goblin Warren (Mill cellar, 13): the tutorial gate | greenmarch | Goblins |
| Old well (7) | greenmarch | Skeletons and zombies |
| Thornwood hollow (2) | greenmarch | Beasts |
| Peat camp (16) | fenward | Fish creatures |
| Drowned chapel (25) | fenward | Mermaids |
| Great quarry (12) | brokenstone | Skeletons and zombies |
| Lighthouse (4) | saltreach | Mermaids and fish creatures |
| Battlefield (9) | ashen | Goblins and skeletons |
| Herd grounds (15) | ashen | Beasts |
| Snow pass (17) | riftlands | Dragon kin |
| Riverbed gate (18) | brokenstone | Mermaids |
| South gate (24) | riftlands | Skeletons and zombies |

- **Story-spawned (not on the list):** Barrow, Bridge gate, Causeway gate, Heron isle, Deep mine, Watchtower, Cairns, Stone ring, Wreck cove, the four class quest gates, and the Rift. Which event spawns each is still listed with the story beats (ticket 16).
- "Open" means the gate exists and leaks from the start; it does not change known or hidden. Old well, Thornwood hollow, Peat camp, Herd grounds, Riverbed gate and South gate stay hidden until found.
- **Five new races** come with this: skeletons, zombies (two races, settled in ticket 94), fish creatures, mermaids and dragon kin. Only Goblins and Beasts exist today (tickets 62-70). The races and the gates' race lists are ticket 94.
- Still to settle:
  - Barrow and Stone ring were their regions' "known, story" / "first, known" gates, and Bridge gate was the first cart-attack leak. Now they appear later; the region's first gate is the one open at the start.
  - Snow pass and South gate are open at the start but sit in the Riftlands, which the guild gives no work in until the S story. Suggested: they leak from the start (danger on the far side of the map), and the board offers them only once the Riftlands open.

**2026-11-18 (developer, recorded by agent):** **Each gate's rank.**

| Rank | Gates |
| --- | --- |
| E | Goblin Warren (Mill cellar), Thornwood hollow |
| D | Old well, North coast (class quest site), Deep mine, Barrow |
| C | Lighthouse, Great quarry, Peat camp, Causeway gate, Battlefield (its clear unlocks the Watchtower) |
| B | Watchtower (a big story event; it unlocks the other gates), Riverbed gate, Drowned chapel, Herd grounds, Bridge gate, Stone ring |
| A | North-east coast (class quest site), Wreck cove, South island north (class quest site), Cairns, South gate, Heron isle, North coast |
| S | The Rift |

- **Unlocks:** clearing the Battlefield (C) unlocks the Watchtower. The Watchtower (B) is a big story event, and clearing it unlocks the other gates.
- Still to settle:
  - **North coast is listed twice,** at D and at A. One may be a different site (for example South island south, which is not listed).
  - **Not listed:** Snow pass (a starting gate, dragon kin) and Class quest: south island south.
  - **The class quest sites now have ranks (D and A),** where they were the B-rank specialty quest gates. Are they still class quests, or ordinary gates?
  - **Ranks and region openings disagree in places,** for example the Drowned chapel (B) is the Fenward mire's first gate, and that region opens at D. Suggested: a region opening lets players travel and find gates there, and each gate's own rank decides when the board offers it.
  - "Unlocks the other gates": which ones? Suggested: the story-spawned gates not yet open (Bridge gate, Stone ring, Cairns, Wreck cove, Heron isle and the class quest sites).

**2026-11-18 (developer, recorded by agent):** **North coast is rank S, and Snow pass is rank A.**
- D now has three gates (Old well, Deep mine, Barrow); A has seven, with Snow pass.
- **South island south is rank S** (developer, 2026-11-18). Every gate site now has a rank: S has three (the Rift, North coast, South island south).

**2026-11-18 (developer, recorded by agent):** **Investigations and the Watchtower event.** The developer: "all gates c rank and below the are not already known are done via investigation and the other gates are open after the watchtower event". "Not already known" means **hidden** (not known to the guild), confirmed by the developer.
- **Hidden gates at rank C and below are found by investigation:** Thornwood hollow (E), Old well (D), Peat camp (C) and Causeway gate (C).
- **The Watchtower (B)** appears when the Battlefield is cleared, as before.
- **Every other gate not open at the start opens after the Watchtower event:** Bridge gate and Stone ring (B); North-east coast, Wreck cove, South island north, Cairns and Heron isle (A); North coast, South island south and the Rift (S).
- This settles which gates the Watchtower unlocks.
- Still to settle:
  - **What an investigation is.** Suggested: a guild or town quest (for example strange tracks, missing villagers) that leads the player to the gate; it could reuse the cart protections' narrowing search area. Is it the only way to find these four, or does walking up to one still find it?
  - **Causeway gate** is not open at the start. Does the investigation make it appear, or does it appear some other way and the investigation finds it?
  - Hidden gates above C (Riverbed gate, Herd grounds, Bridge gate, Wreck cove, Cairns, South gate) are still found by walking to them or from carts.

**2026-11-18 (developer, recorded by agent):** **Barrow and Deep mine (D) come earlier, by investigation,** not after the Watchtower event. So the investigation gates are Thornwood hollow, Old well, Peat camp and Causeway gate (hidden, C and below) plus Barrow and Deep mine (known, D). The Watchtower event opens the B, A and S gates that are not open at the start.

**2026-11-18 (developer, recorded by agent):** **What an investigation is.**
- **Walking up still finds a gate.** An investigation is not the only way in.
- **An investigation is doing quests that give intel,** like protecting carts. Each quest narrows where the gate is (the cart protections' search area above), until it is found.
- **Investigation gates have special quests attached that change the gate.** If the player clears the gate too early, before its quest, they get only the items, not the rank-up.
  - So the rank-up from these gates comes through their quest, not a plain clear. Promotions today come from the host's level alone (ticket 25); this adds a gate-and-quest part to them.
- Still to settle:
  - **After an early clear:** the gate goes quiet as usual (no timer). Does its special quest still work later, for example by the guild or the story reopening the gate in its changed form, or is that gate's rank-up then lost and earned elsewhere?
  - **How the quest changes the gate:** a different layout, a different boss, extra rooms, a story scene?

**2026-11-18 (developer, recorded by agent):** **The rank-up is a promotion straight away.** Clearing an investigation gate through its special quest promotes the host's world to the next rank on the spot.
- Suggested reading, to confirm: it promotes only from the rank below the gate's next one (an E world clearing Thornwood hollow's quest goes to D; a world already at D or above gets nothing more from it), so the six gates give at most one promotion per rank they sit at: E (Thornwood hollow), D (Old well, Barrow, Deep mine), C (Peat camp, Causeway gate).
- Still to settle:
  - **B and above:** no investigation gates sit there, so the B to A and A to S promotions need quests of their own.

**2026-11-18 (developer, recorded by agent):** **Only quests promote.** Reaching a level band no longer promotes the host's world. This changes what ticket 25 built; the change is ticket 109.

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

**2026-11-18 (agent):** Build tickets for the two rank-up gates that had none: 110 (Deep mine and its boss, D to C) and 111 (the Battlefield, C to B, unlocking the Watchtower). Both needs-triage.

**2026-11-18 (developer, recorded by agent):** **The 10-player raid is the A to S promotion,** not the C to B one. Snow pass (rank A, dragon kin) carries the A to S rank-up quest, so **Snow pass becomes the raid gate**: up to ten players, split objectives (ADR 0023), its own dragon kin raid boss.
- **The Battlefield is no longer a raid.** It stays a rank C gate with goblins and skeletons, carries the C to B rank-up quest, and still unlocks the Watchtower.
- This replaces "the first raid gate is the battlefield in the Ashen steppe" (confirmed 2026-11-15, above).
- Still to settle:
  - **The Goblin King** and his raid (ticket 29) were the Battlefield's boss. Suggested: the Battlefield keeps a goblin boss sized for a normal party (the Goblin King without his crystal phase, or a new one), and the crystal-split raid rules move to Snow pass's dragon kin boss. Or the Goblin King's raid stays as it is, as a board-only raid.
  - **Solo:** the spec wants every gate solo-completable. Does the A to S raid scale down to one player (party scaling, ticket 27), or is it the one gate that needs a party?

**2026-11-18 (developer, recorded by agent):** **The Goblin King is the Battlefield's boss.** Since each boss belongs to one gate, his board-only raid (ticket 29) gives way: the raid gate becomes the Battlefield, reworked for a normal party.
- Still to settle: his crystal-split phase (ADR 0023) was built for up to ten players in groups. Keep it scaled to the party (fewer crystals for fewer players, as party scaling does), or drop it here and save the split rules for Snow pass's raid?

**2026-11-18 (developer, recorded by agent):** **The Goblin King keeps his crystal phase at the Battlefield, scaled to the party:** fewer crystals for fewer players (party scaling, ticket 27), down to one player alone. The shelter from his blast stays.
- Suggested, to confirm: the number of crystals follows the party size (for example one per two players, at least one), so a solo player breaks one crystal and then shelters.

**2026-11-18 (developer, recorded by agent):** **The Watchtower clear remakes the weaker gates.** The developer: "when the watchtower gate is cleared we will upgrade and remake all of the weaker gates to be B and A rank".
- When the Watchtower is cleared, every gate below B (the E, D and C gates: Goblin Warren, Thornwood hollow, Old well, Barrow, Deep mine, Lighthouse, Great quarry, Peat camp, Causeway gate, Battlefield) is **remade at rank B or A**, as well as the B, A and S gates opening.
- "Remade", not only harder: this fits the earlier rule that a reopened gate leaks again at its new strength, so the early roads turn dangerous again after the big event.
- This is how the guild's "reopened as a harder challenge" happens for these gates (it replaces the guild offering them one by one).
- Still to settle:
  - **Which become B and which A.** Suggested: E and D gates become B, C gates become A.
  - **What "remake" changes:** the same layout with stronger enemies, or new rooms, new enemies or new bosses? Each gate's boss is unique, so a remade gate keeps its boss (stronger) unless it gets a new one.
  - **Cleared or not:** are gates the player never cleared remade too, and are their old items still available?
  - **Rank-up quests on them** (Thornwood hollow, Deep mine, the Battlefield): by the Watchtower the world is already B, so those quests are done. Is a gate whose quest was never done (for example an early clear) still a way to promote?

**2026-11-18 (developer, recorded by agent):** **After the Watchtower, E and D gates are remade at A, and C gates at B** (the other way round from the agent's suggestion).

| Remade at | Gates (their rank before) |
| --- | --- |
| A | Goblin Warren (E), Thornwood hollow (E), Old well (D), Barrow (D), Deep mine (D) |
| B | Lighthouse, Great quarry, Peat camp, Causeway gate, Battlefield (all C) |

- So the gates players met first come back as the hardest of the remade ones: the guild town's own doorstep turns most dangerous.

**2026-11-18 (developer, recorded by agent):** **Every weaker gate is remade, cleared or not.** The developer: "even if the gate is not cleared itll be changed to the new one".
- A gate the player never cleared (or never found) is replaced by its remade A or B version all the same; the old E, D or C version is gone.
- Still to settle:
  - **The old items:** the early gates' drop lists go with them. Do the remade gates drop new gear, and can the old pieces still be had anywhere (shops, other gates), or are they missed for good?
  - **Unused rank-up quests:** if Thornwood hollow or Deep mine was never cleared through its quest, its old version is gone. Since the world must already be B to clear the Watchtower, those promotions are already behind it, so nothing is lost. (The Battlefield's C to B quest is needed to reach the Watchtower at all.)
  - **Hidden gates never found:** a remade hidden gate stays hidden until found, as before?

**2026-11-18 (developer, recorded by agent):** ~~The early gates' old items are sold in shops~~ Changed the same day: **the early gates' old items are lost for good** once their gates are remade. A player who never got a piece from an early gate cannot get it after the Watchtower; items already owned are kept.
- Settled below: the remade gates drop new gear of their own.

**2026-11-18 (developer, recorded by agent):** **No warning.** The guild does not tell the player before the Watchtower that the early gates will change and their items be lost; the player finds out when it happens.

**2026-11-18 (developer, recorded by agent):** **The remade gates drop new gear of their own,** at their new rank (A or B), replacing their old drop lists. Each remade gate needs its own drop list (ticket 61).

**2026-11-18 (developer, recorded by agent):** **What a remake changes.** The developer: "the remake changes the layout and adds more enemies and also a new thing that needs to be done to clear the dungeon".
- **A new layout:** new rooms in a new order, not the old gate with stronger numbers (the modular dungeon kit, tickets 71-79, makes this cheap).
- **More enemies, and stronger ones** (developer, same day): more of them, and tougher, at the new rank (A or B). Suggested: stronger kinds as well as higher numbers, for example more elites (ticket 68) and the races' tougher types.
- **A new clear objective:** something besides beating the boss that must be done to clear the gate. Suggested examples, one per gate: break seals or crystals before the boss can be hurt, rescue captives, hold a point against waves, light braziers in order, escort someone out, find a key in a side branch.
- Still to settle:
  - **Which objective** for each of the ten remade gates.

**2026-11-18 (developer, recorded by agent):** **Remade bosses: some the same but stronger, some new.** Each of the ten remade gates either keeps its boss, made stronger (and with new moves fitting its rank), or gets a new boss of its own. A new boss is still used by no other gate.
- Still to settle: which gates keep their boss and which get a new one. Suggested: the bosses players are most likely to remember come back stronger (the Goblin Warlord at the Goblin Warren, the Goblin King at the Battlefield), and the rest get new bosses.

**2026-11-18 (developer, recorded by agent):**
- **Which remade gates keep their boss and which get a new one is decided in playtests,** once the bosses exist and have been played. Nothing to choose until then.
- **A remade gate keeps its races.** Its stronger enemies are the same races' tougher kinds, not new races.
- Still to settle: the clear objective for each of the ten remade gates.

**2026-11-19 (developer, recorded by agent):** **The map becomes Sicily,** scaled down 1:15 with the Egadi and Aeolian islands, heights stretched, and real Sicilian names (ADR 0028). Every rule above stays; where things stand moves. Re-placing regions and towns is ticket 123, gates ticket 124, the islands ticket 125.

**2026-12-03** (Claude, ticket 123): the regions on Sicily (ADR 0028). Ranks, what opens each and their feel are unchanged; the ids are too (they are in saves). A town is in the region of its nearest gate spot (`ContinentLayout.RegionNear`), which is how its buildings get their regional look.

| Region (id) | Opens | On Sicily | Towns | Gates |
| --- | --- | --- | --- | --- |
| Greenmarch (`greenmarch`) | Start | The Trapani coast and hills | Trapani (guild town), Erice (castle, the best guild's seat), Paceco, Custonaci, Alcamo | Trapani's mill cellar (Goblin Warren), Erice barrow, Dattilo bridge gate, Scorace thornwood hollow, Segesta old well |
| Fenward mire (`fenward`) | D | Marsala's salt pans, the Stagnone lagoon, Selinunte | Marsala, Castelvetrano (castle), Sciacca (castle) | Selinunte's drowned temple, Stagnone causeway gate, Marsala saltpan camp, Isola Lunga heron isle |
| Brokenstone hills (`brokenstone`) | Story beat in C | The Sicani and the sulphur country round Caltanissetta and Enna | Enna (castle), Caltanissetta, Agrigento, Gela, Cefalu | Gessolungo great quarry, Floristella deep mine, Pietrarossa watchtower, Monte Cammarata cairns, Salso riverbed gate |
| Ashen steppe (`ashen`) | B | The wheat plains and the Plain of Catania | Catania (castle) | Morgantina stone ring, Piazza Armerina battlefield, Plain of Catania herd grounds |
| Saltreach coast (`saltreach`) | B specialty quests | The north-east coast, Milazzo to Taormina | Taormina (castle), Milazzo (castle), Randazzo | Capo Peloro lighthouse, Taormina wreck cove, four class-quest gates on the capes |
| Riftlands (`riftlands`) | S story | Etna and the south-east | Siracusa (castle) | Etna snow pass, Valle del Bove rift, Noto south gate |

Roads (13): Trapani to Erice, Paceco and Custonaci, Alcamo, Marsala and Castelvetrano; Alcamo to Cefalu and Milazzo (north coast); the main road Alcamo, Caltanissetta, Enna, Catania, Taormina; Cefalu to Enna; Castelvetrano, Sciacca, Agrigento; Agrigento to Caltanissetta, and along the south coast to Gela and Siracusa; Catania to Siracusa and Randazzo; Taormina to Randazzo. Every place, gate and road is in `Assets/Editor/Overworld/SicilySites.json`.
