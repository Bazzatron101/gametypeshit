# 118: Mana

**What to build:** Every hunter has a mana pool, and skills cost mana as well as having a cooldown. From the developer, 2026-11-19: camping is how players "replenish their mana", so they "learn to either clear the earlier floors without spending much mana or they will bring in more food". ADR 0027 (it reverses the spec's "cooldowns only, with no mana or stamina").

**Blocked by:** none

**Status:** ready-for-agent

- [ ] Each hunter has mana and a maximum, which Intelligence raises (a configuration value, like health per Vitality)
- [ ] Each skill has a mana cost (`SkillDefinition.ManaCost`) on top of its cooldown; a skill can't be used without the mana, and the HUD shows it greyed
- [ ] Weapon attacks (ADR 0018) cost nothing
- [ ] Health and mana do not come back on their own inside a gate; out of a gate (the town, the overworld) both refill
- [ ] The HUD shows a mana bar under health, for the player and their party
- [ ] Modifiers can act on mana cost by tag, like cooldowns
- [ ] The builder gives every skill a first-pass cost from its cooldown and damage; the content check holds every non-weapon skill to a cost above zero
- [ ] Snapshots carry mana; tests cover spending, refusing a skill with too little mana, and free weapon attacks

## Notes

**To settle in triage:**
- **Revives:** today a revive is at full health (ADR 0006). Does a revive refill mana, and at what health? (Suggested: half health, no mana, so dying isn't a free camp.)
- **Mana potions or regen on hit:** none for now (suggested), so food at the stairs is the only refill?
