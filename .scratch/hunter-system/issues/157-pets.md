# 157: Pets

**What to build:** A hunter can get pets: animals that follow them, help a little in a fight, and each bring one small perk. The eight Australian animals that were species (ticket 81) are the first pets, with the perks they had as species; there is no stat bonus. Pets are tamed on the overworld or won from gates and quests. From the developer, 2026-12-04.

**Read first:** `docs/agents/working-a-ticket.md`, ADR 0024 (the perks), ticket 57 (summons: the nearest thing to a pet in the code).

**Blocked by:** 155: Hunters are human

**Status:** ready-for-agent (blocked by 155)

- [ ] Pets are data: each has a name, an animal, a perk with its numbers, and its look. Adding one needs no code
- [ ] The first eight, with the perks from ticket 81: kangaroo (knockback), Tasmanian devil (finishing blow), sugar glider (glide), wombat (thick hide), koala (restful healing), cockatoo (quick thinking), platypus (keen senses), quokka (lucky)
- [ ] A hunter has one pet out at a time. Its perk is the hunter's while it is out
- [ ] **Follows and helps a bit:** the pet follows its hunter on the overworld and in gates, and joins a fight in a small way (a nip at the hunter's target, for example). It does little damage, is never the main way to win, and cannot be lost for good
- [ ] **Taming on the overworld:** wild pets roam the regions that suit them; a hunter befriends one (how is to settle)
- [ ] **Rewards:** some pets come from gates' loot pools, bosses or quests
- [ ] Pets owned are saved with the hunter (a new format version); the pet out is in snapshots, and its perk runs on the host and is predicted by clients, as species perks were
- [ ] Choosing which pet is out: in the guild town, or anywhere (to settle)
- [ ] Bot teammates may have a pet (to settle)
- [ ] Greybox pets until real art, from the species shapes ticket 81 made, labelled "AI" (memory rule)
- [ ] `CONTEXT.md` gains **Pet**; an ADR records the pet rules
- [ ] Tests: each pet's perk works while it is out and stops when it is put away; a tamed and a rewarded pet are saved and loaded; the pet out is in snapshots

## Notes

**To settle in triage:**
- **How taming works:** walk up and offer food (ingredients, ticket 133)? A small quest per animal? A chance that rises with Luck or Sense?
- **"Helps a bit":** what exactly a pet does in a fight. Attack the hunter's target, fetch drops, bark at hidden things? Can enemies hit it, and if it falls does it come back after a while or at the next checkpoint?
- **Pets and summons:** the Summoner's summons (ticket 57) also fight beside a hunter. Pets should feel clearly different (always there, small help, a perk) so the class keeps its point.
- **Which pets come from where:** which are tamed in which region, and which are rewards only.
- **Pet growth:** do pets level, or stay as they are?
- **More animals:** only Australian ones, or any?

## Comments

**2026-12-04 (developer, recorded by agent):** Decided:
- **The perk:** pets give the species perk; no stat bonus.
- **What they do:** follow and help a bit.
- **How they are got:** taming on the overworld, and as gate and quest rewards. No starter pet.

**2026-12-04 (developer, recorded by agent):** The rest settled:
- **Taming:** walk up to a wild pet and offer the ingredient it likes (ticket 133). It may take a few tries.
- **In a fight:** the pet nips the hunter's target for small damage. Enemies ignore it and it cannot be hurt, so there is nothing to look after. This keeps it clearly apart from the Summoner's summons (ticket 57).
- **Growth:** pets level up with use, and their perk's numbers grow with their level. The builder sets the curve so a high-level pet is still a small extra, never the main way to win.
- **Choosing the pet out:** from the menu anywhere, except mid-fight.
- **Bot teammates:** no pets.
- **Animals:** any animal, not only Australian ones. The first eight are the Australian ones; Sicilian animals fit the map later (fox, hawk, donkey...). Which pets are tamed in which region, and which are rewards only, is the builder's to pick to suit each region.
- **While riding (ticket 156):** the pet rides along on the horse, or is hidden while its hunter rides, and comes back down on dismount.
