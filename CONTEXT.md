# Hunter System

A co-op action RPG in the manhwa tradition: a weak hunter climbs from E-rank to S-rank by clearing gates on an overworld that is Sicily scaled down, alone or with up to nine friends in a host's world. The spec is `.scratch/hunter-system/spec.md`; decisions are in `docs/adr/`.

## People and worlds

**Hunter**:
A player's human character: a named hunter with a class and a level (ADR 0019, ADR 0033).
_Avoid_: player character, avatar

**Host**:
The player whose world a session runs in; guests join it (ADR 0004, ADR 0008).

**Guest**:
A player who joins a host's world with their own hunter.
_Avoid_: client (the network term)

**Host's world**:
The story, map, found gates, cleared gates and town development, which belong to the host and are saved by the host; guests' hunters are saved by their owners (ADR 0005, ADR 0009).

**Party**:
Everyone in a host's world together: hunters and bot teammates.

**Bot teammate**:
A hunter played by the game for the host, playing its class's role and getting better with practice (ADR 0014).
_Avoid_: companion (the code's name), AI teammate

## The overworld

**Overworld**:
The walkable land outside gates: Sicily and its islands at 1:15, with no walls between regions (ADR 0015, ADR 0028).
_Avoid_: continent (the drawn map before Sicily)

**Region**:
A named part of the overworld with its own gate ranks and look, opened by rank and story; for example Greenmarch, Fenward mire, Riftlands (ticket 36, ticket 123).

**Guild town**:
Trapani: the town where hunters start, with the gate board, store, storage chest, blacksmith, scribe and kitchen; also the lobby where a party gathers (ADR 0008, ADR 0015).
_Avoid_: hub (the code's name), base

**Settlement**:
A town, castle town or village on the overworld, named after a real Sicilian place.

**Trade**:
What a settlement lives by (farming, fishing, lumber, mining), shown by its buildings (ticket 85).

**Town development**:
A settlement's growth from bounties claimed, gates cleared near it and the story moving on (ticket 91).

**Gate site**:
A place on the overworld where a gate's entrance stands; a gate is found by walking near it (ADR 0015).

**Leak**:
A gate's monsters roaming round its entrance on the overworld, until the gate is cleared (ticket 43).
_Avoid_: spawn, roamers

**Revealed map**:
The part of the map the host's world has uncovered by walking and by finding places (ADR 0031).
_Avoid_: fog of war

**Gathering spot**:
A place on the overworld where hunters gather a material; it regrows after a game day (ticket 128).

**Recipe page**:
A page lying on the overworld that teaches a gear or meal recipe for good when read (ticket 145).

**Mount**:
A horse, ridden to travel fast from D-rank; its coat is the rider's choice (tickets 42, 156).

**Side quest**:
Optional work for someone in the world: a gate run, a hub errand, or both, asked by a person in a village or on the gate board, paid once, and kept in the host's world (ticket 161, ADR 0035). Some are solo (only the host goes in). Skipping one blocks nothing.

**Ferry**:
A boat between a port on the main island and an island harbour. The party boards together with a ready check at the dock and arrives together; it sails only when its region is open (ticket 125, ADR 0036).

**Pet**:
An animal a hunter owns, one out at a time (menu, P; not mid-fight). It follows, nips the hunter's foe for a little damage, gives its perk (grown by its level), and cannot be hurt or lost. Got by offering a wild one its favourite ingredient, or as a gate's first-clear reward. Hunters only; bots have none (ticket 157, ADR 0034).

## Gates

**Gate**:
A dungeon entered from its gate site or from the gate board: rooms on one or more floors, ending in a boss (ADR 0006, ADR 0025).
_Avoid_: dungeon, instance

**Gate board**:
The guild's board that sends the party into any gate already found and licensed for, with its intel (ADR 0015, ticket 143).
_Avoid_: mission board

**Floor**:
One storey of a gate, joined to the next by stairs; the boss is on the last (ADR 0027).
_Avoid_: level (that is a hunter's)

**Room**:
One piece of a gate's layout, joined to others by doorways (ADR 0025).

**Checkpoint**:
A place in a gate where a fallen hunter comes back and where a joining player arrives (ADR 0003, ADR 0006).

**Revive**:
One of a solo hunter's three comebacks at a checkpoint in a gate; with none left the gate starts again (ADR 0006).

**Camp**:
A rest the party votes on at the stairs: it spends food and wears camping gear to heal and refill mana (ADR 0027, ticket 120).

**Fatigue**:
The penalty for staying awake in a gate 20 minutes without camping (ticket 121).

**Raid gate**:
A gate for a large party whose boss needs the party to split up (ADR 0023).

**Class trial**:
A gate that tests a hunter's class; clearing it lets them choose a specialty (ADR 0022).

**Rank-up quest**:
The special quest on a particular gate whose clear promotes the host's world to the next rank (ticket 109).

**Shuffled gate**:
A farming gate whose rooms are drawn anew each run, unlike a fixed story gate (ticket 78).

## Growth

**Rank**:
The host's world's standing, E, D, C, B, A, then S, raised only by rank-up quests; it decides which regions and gates are open to everyone in it (ticket 109).
_Avoid_: tier

**Licence**:
The guild's permission for a rank's gates, granted with a promotion.

**Promotion**:
The host's world's move to the next rank, told in an authored story scene (tickets 25, 109).

**Level**:
A hunter's experience, capped at 20, with free stat points each level (ADR 0026).

**Stat**:
One of six: Strength, Agility, Vitality, Intelligence, Sense, Luck.

**Class**:
A hunter's calling, chosen when the hunter is made: Warrior, Archer, Wizard, Rogue, Monk, Cleric, Summoner, Warlock (ADR 0012).

**Specialty**:
One of two branches of a class, chosen for good after its class trial (ADR 0022).
_Avoid_: subclass

**Skill**:
An ability on one of six bar slots, with a cooldown and a mana cost; learned only from scrolls (ADR 0026).

**Scroll**:
An item that teaches a skill when read; most can be read only by some classes (ticket 113).

**Fusion**:
Two particular scrolls and a catalyst made into a stronger skill's scroll by a scribe; pairs are found by trying (ticket 132).

**Mana**:
What skills spend; refilled by camping and mana potions (ADR 0027, ticket 142).

## Fighting

**Race**:
An enemy's kind (goblins, skeletons, mermaids...), with weaknesses to some damage tags (ticket 63).

**Elite**:
A tougher, named version of an ordinary enemy (ticket 68).

**Boss**:
The handcrafted enemy at the end of a gate (ADR 0007).

**Tag**:
A label on skills, gear and damage (fire, holy, melee...) that modifiers and weaknesses match against (ADR 0017).

**Perfect dodge**:
A dodge timed just as a hit lands, rewarded with feedback and effects (ADR 0011).

## Things

**Gear**:
Pieces a hunter wears from their bag in slots; the weapon decides the attacks (ADR 0017, ADR 0018).

**Rarity**:
Common, Rare, Epic or Legendary.

**Loot pool**:
A gate's fixed list of possible rewards; a clear draws one, with no duplicate until the whole pool is owned (ADR 0007, ticket 22).
_Avoid_: drop list, reward list

**Duplicate**:
A reward the hunter already owns, sold at a store (ADR 0016).

**Store**:
Where hunters buy and sell; each store pays its own share for what it buys (ADR 0016).
_Avoid_: shop

**Storage chest**:
The guild town chest that keeps a hunter's items out of their bag (ticket 144).

**Material**:
What gear is crafted from: gathered, mined from ore veins in gates, or dropped by enemies (ADR 0029).

**Ingredient**:
A material for cooking (ticket 133).

**Meal**:
Food cooked from a recipe at a kitchen; at a camp the party eats one and keeps its stat buff until the next camp (ADR 0030).

**Camping gear**:
Kits the party camps with; they wear down and are repaired in town (ticket 119).

**Blacksmith**:
Where a hunter crafts gear from a recipe by playing the forge, or pays the smith for a chosen rarity up to Epic (tickets 130, 131, 146).

## Story

**Story scene**:
An authored text-only scene, played once per host's world when its trigger happens (ADR 0009).
_Avoid_: cutscene

**Intel**:
What the gate board tells about a gate: its rank, level and, after five clears, its whole loot pool (ticket 143).
