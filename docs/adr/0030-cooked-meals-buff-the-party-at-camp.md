# 0030: Cooked meals buff the party at camp

**Status:** Accepted (2026-11-19)

## Context

At the stairs between floors the party camps on food from a shared supply (ADR 0027). That food only feeds:
enough of it means a good camp, too little a poor one. Materials are gathered in the overworld and found in
dungeons (ADR 0029).

The developer (2026-11-19): a cooking system, where foods give stat buffs, "so players can make specific
buffs for the dungeons".

The developer chose:
- **meals are camp food:** a cooked meal counts as rations at camp and also gives its buff;
- **cooking only in towns:** meals are prepared before the run; at camp the party eats what it brought;
- **a buff lasts until the next camp;**
- **one meal for the party:** the camp serves one meal, and everyone gets the same buff.

## Decision

- **Ingredients** are a kind of material (ADR 0029): gathered (herbs, roots, fruit), bought at markets
  (flour, salt, oil), and dropped in gates (meat from beasts, fish from fish creatures).
- **Recipes** are data: the ingredients, the meal they make, how many servings, and the meal's buff.
- **Cooking happens in town,** at a kitchen (an inn's, suggested; villages each have an inn, ticket 36).
  Cooking is a player command, never inside a gate or out in the overworld.
- **A meal is food.** One serving is one ration at camp (ADR 0027). Plain bought food still feeds, with no buff.
- **At camp the party picks one meal** from its shared supply. Every hunter present eats a serving of it and
  gets its buff. With plain food only, or no meal chosen, there is no buff.
- **The buff lasts until the next camp,** through the next floor. Eating at the next camp replaces it;
  pushing on without camping keeps it running (with ticket 121's fatigue on top).
- **Buffs raise stats** (Strength, Agility, Vitality, Intelligence, Sense, Luck), one or two per meal, so a
  party picks the meal that suits the floor ahead (Vitality for a hard-hitting boss, Intelligence for a
  caster-heavy party).

## Consequences

- Camping (ticket 120) gains a meal choice beside camp or push on. A poor camp's penalties still apply on
  top of a meal's buff.
- "One meal for the party" means a mixed party trades off: the buff that suits the floor, not each class.
- Bought food stays the cheap way to feed; cooking is the way to buff.
- More gathering spots (ticket 128) and gate drops (ticket 129) for ingredients.

## Update (2026-11-22, developer's answers for tickets 134 and 135)

- **Recipes:** six simple meals (one per stat) are known from the start; stronger ones are learned from inn keepers or found.
- **Cooking experience** makes buffs stronger: +10% at 25, +20% at 50, +30% at 100 meals cooked.
- **The party votes on the meal,** as on the camp.
- **Short of servings,** the meal can still be chosen: everyone's buff and the camp's healing scale by servings ÷ hunters.
- **A meal at the gate's entrance** gives floor 1 a buff (no healing).
