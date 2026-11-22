# 142: Mana potions

**What to build:** Potions bought in town that restore some mana mid-floor. From the developer, 2026-11-22: a way to get mana back inside a gate besides camping: "Mana potions".

**Read first:** ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 118: Mana

**Status:** ready-for-agent

## Decided

- Each potion restores **25% of max mana**; there is a **20-second cooldown** between potions (developer, 2026-11-22). Both are configuration values.
- Bought at town markets; stack in the bag; keep forever.
- A key to drink (Q, suggested); usable anywhere, including in combat. Drinking is instant.

## To build

- [ ] `PotionDefinition` (mana percent, price); asset, content list, config
- [ ] A drink command; the host checks a potion is held and the cooldown is over
- [ ] Markets sell it; the bag shows the count; the HUD shows the count and the cooldown
- [ ] Save the count; snapshots carry the cooldown
- [ ] Placeholder icon labelled "AI"
- [ ] Tests: restores 25% (not above max); cooldown blocks a second drink; refused with none

## Where to work

- Ticket 118's mana; items like ticket 119's food; `Game/ShopAsset.cs`, `Game/SystemHud.cs`, `Simulation/PlayerCommand.cs`
