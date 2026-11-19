# 131: Pay the blacksmith for a set rarity

**What to build:** Instead of crafting themselves, a hunter pays the blacksmith gold to make a piece at a chosen rarity, up to Epic. From the developer, 2026-11-19: "if they use the blacksmith they spend more money to get a higher rarity and that caps at epic". ADR 0029.

**Blocked by:** 130: Craft your own gear at the blacksmith

**Status:** ready-for-agent

- [ ] On the crafting screen, each recipe can be made by the smith at Common, Rare or Epic
- [ ] The smith's work takes the recipe's materials plus gold for the chosen tier; each tier costs more than the last (configuration values per rank)
- [ ] The piece comes out at exactly the chosen tier; the smith never makes Legendary
- [ ] The smith's work does not raise the hunter's crafting experience
- [ ] Tests: each tier comes out as chosen; there is no Legendary option; too little gold or materials is refused

## Notes

**To settle in triage:** the prices. Suggested: Rare about 5× and Epic about 25× Common's fee, so Epic gear from the smith is a real goal.
