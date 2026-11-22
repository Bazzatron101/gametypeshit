# 0027: Gates have floors, and the party camps between them on food

**Status:** Accepted (2026-11-19)

_Contradicts the spec's story 24 and combat rule ("cooldowns only, with no mana or stamina"). The developer
reopened it so that a gate asks for some resource management._

## Context

A gate is one run of rooms to a boss (ADR 0006, ADR 0025). Health comes back only by revives, and skills
are limited only by cooldowns, so nothing carries over from one fight to the next.

The developer (2026-11-19): gates have several floors. Going down to the next one, the party spends food to
heal and refill their mana. Without enough food, or with camping equipment in poor shape, they get
penalties such as less damage or not healing to full. So players learn to clear early floors without
spending much mana, or bring more food. The game warns them before a camp with poor equipment or too little
food.

The developer chose:
- **mana on top of cooldowns:** skills keep their cooldowns and also cost mana; weapon attacks are free;
- **camping is a choice at the stairs**, with a timer: a party that goes down without camping has been
  awake longer, "as it will be the same day and theyre clearing 2 floors", and staying awake too long
  brings a worse penalty than a poor camp;
- **one shared camp for the party:** food comes from a shared pool;
- **camping gear wears down** with each camp, and is repaired in town for gold.

## Decision

- **Floors.** A gate is a stack of floors, each its own layout of rooms (ADR 0025), joined by stairs down. The
  boss is on the last floor. A gate with one floor plays as today.
- **Mana.** Every hunter has a mana pool. Each skill costs mana as well as having its cooldown. Weapon attacks
  cost nothing, so a hunter out of mana can still fight. Health and mana do not come back on their own
  inside a gate.
- **The stairs.** When the party reaches the stairs, they choose to **camp** or **push on**.
  - **Camping** spends food from the party's shared supply and wears down the camping gear. With enough food
    and gear in good shape, everyone heals to full and refills their mana, and the awake timer resets.
  - **Short of food, or with worn gear,** the camp is poor: hunters heal and refill only part of the way,
    and carry a penalty (for example less damage) through the next floor.
  - **Before a poor camp, the game warns** the party what they will get, and they can still push on instead.
- **The awake timer.** It runs from the gate's entrance or the last camp. Pushing on without camping keeps it
  running. Past a limit (about one floor's worth), hunters are **fatigued**: a penalty worse than a poor
  camp's, which lasts until they camp.
- **Food and gear are items.** Food is bought (and maybe found) and pooled for the party's camp. Camping gear
  has a condition that drops with each camp; better gear wears more slowly; a trader in town repairs it.

## Consequences

- Story 24 and the combat rule change: skills are limited by cooldowns **and** mana. Weapon attacks stay
  free, so "easy and rewarding" still holds for basic play.
- A revive puts a hunter back at full health today (ADR 0006). That would be a free camp, so how much a
  revive restores, and whether it refills mana, has to be settled with the camp.
- Party-size scaling (ADR 0010) now has food to scale: a bigger party eats more.
- Existing gates are one floor. Which gates get several floors is content work, gate by gate.
- New UI: a mana bar, the camp screen with its warning, the awake timer, food and gear in the bag.

## Update (2026-11-22, developer's answers for tickets 117–121)

- **Stairs go both ways,** and camping is offered at every stairs, up or down.
- **The party votes** to camp or push on; a tie goes to the host.
- **A solo player out of revives** restarts at the current floor's entrance; other floors keep their state. Floor counts are set per gate.
- **Revives bring a hunter back at half health and no mana** (changes ADR 0006's full health).
- **Mana potions** (ticket 142): 25% of max mana each, 20-second cooldown, bought in town.
- **Food** keeps forever; gates drop ingredients, not ready food. The camp uses the best-condition camping gear in the party, and only that piece wears.
- **Penalties:** gear below 30%: 15% less damage; no gear: 30% less damage and half healing; fatigue after 20 minutes awake, one step only.
