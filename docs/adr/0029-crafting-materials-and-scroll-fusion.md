# 0029: Crafting from gathered materials, and fusing scrolls

**Status:** Accepted (2026-11-19)

_Contradicts the spec's story 53 and non-goals ("No crafting in the first release"; crafting and blacksmith
systems deferred). The developer brought crafting in. It also changes ticket 61's rule that a gear piece's
rarity "belongs to the piece: every copy of it is the same"._

## Context

Gear drops from gates at fixed rarities (ticket 61). Skills come from scrolls (ADR 0026). Gold only buys
food, gear repairs and the like (ADR 0027); duplicates sell (ADR 0016). Towns have smithy buildings
(ticket 84), but nothing happens in them.

The developer (2026-11-19):
- Players combine selected scrolls into a more powerful scroll.
- Crafting materials are gathered in the overworld; special materials and ore are found in dungeons.
- At the blacksmith, players can craft their own gear. It comes out at any rarity, and the more they craft,
  the better their chance of Legendary gear. Or they pay the blacksmith: more gold buys a higher rarity, up
  to Epic.

The developer chose:
- **different skills fuse:** chosen pairs of different scrolls fuse into a new skill, from an authored list;
- **paying the smith buys a set rarity:** Common, Rare or Epic at that tier's price; Legendary can't be bought;
- **both ways of crafting take materials;**
- **overworld materials come from gathering spots** that regrow.

## Decision

- **Materials are items.** Stackable, carried in the bag, sold like other duplicates. Two sources:
  - **Overworld materials** (wood, stone, herbs, hides and the like) from **gathering spots**: walk up, press
    E, and the spot is empty for a while, then regrows. Each player gathers their own.
  - **Dungeon materials:** **ore** and **special materials** found only inside gates, by gate and race (for
    example dragon scale from dragon kin gates). Higher-rank gates give rarer ones.
- **Recipes** are data: a gear piece, the materials it needs, and its gold cost.
- **Crafting at the blacksmith** (a smithy in a town), two ways:
  - **Craft it yourself:** pay the recipe's materials and a small fee; the piece comes out at a **random
    rarity, Legendary included.** Each character has a **crafting experience** count; every craft raises it,
    and it tips the odds toward the rarer tiers, Legendary most of all.
  - **Pay the smith:** the same materials, plus gold for a **chosen rarity**: Common, Rare or Epic, each tier
    dearer than the last. The piece comes out at exactly that tier. The smith never makes Legendary.
- **Rarity belongs to the copy, not the piece.** A crafted Cinder Helm can be Rare while a dropped one is
  Common. The bag and saves keep each copy's rarity. Dropped gear still comes at its piece's rarity.
- **Scroll fusion.** An authored list of pairs: two particular scrolls fuse into a scroll for a new, stronger
  skill (for example Fire Bolt + Whirlwind into a fire whirlwind). Both scrolls are used up. The new scroll
  can be read like any other (ADR 0026). Pairs not on the list don't fuse.

## Consequences

- The spec's story 53, the non-goal and the parked "blacksmith class and crafting" line change. A blacksmith
  **class** is still not planned.
- Gold gets a big sink (the smith's prices), which ADR 0016 noted it lacked.
- The rarity odds (ticket 61) gain a crafting input next to rank and Luck; everything stays whole numbers and
  deterministic, so the host's roll is everyone's.
- Bot companions don't craft.
- Gathering spots add many small objects to the overworld; they belong to the per-tile scenes (ADR 0020) and
  their regrow state to each player's character.
- Fused skills are new skills, so each pair is content work: a new skill asset, its scroll, and its class lock.

## Update (2026-11-22, developer's answers for tickets 127–132)

- **Hub storage** holds materials and ingredients (ticket 144).
- **A game day clock** (60 minutes of play per day, with day and night; ticket 141): gathering spots and ore veins regrow once per game day. Rarer gathering spots sit near gates' leak zones.
- **Recipes:** most belong to a town's blacksmith; some are found around the map and then work at any smith (ticket 145).
- **Crafting odds** go from 60/28/10/2 to 25/30/25/20 over 100 crafts; Luck tips them as it tips drops.
- **The smith's prices:** Rare 5× and Epic 25× the Common price.
- **Fusion** happens at a scribe in guild towns, from scrolls only. Each fusion takes a dungeon material as a catalyst and sets its own lock. Pairs are hidden: a wrong try loses the catalyst, keeps the scrolls.
