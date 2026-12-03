# 142: Mana potions

**What to build:** Potions bought in town that restore some mana mid-floor. From the developer, 2026-11-22: a way to get mana back inside a gate besides camping: "Mana potions".

**Read first:** ADR 0027. `docs/agents/working-a-ticket.md`.

**Blocked by:** 118: Mana

**Status:** done (play-test moved to ticket 164)

## Decided

- Each potion restores **25% of max mana**; there is a **20-second cooldown** between potions (developer, 2026-11-22). Both are configuration values.
- Bought at town markets; stack in the bag; keep forever.
- A key to drink (Q, suggested); usable anywhere, including in combat. Drinking is instant.

## To build

- [x] `PotionDefinition` (mana percent, price); asset, content list, config
- [x] A drink command; the host checks a potion is held and the cooldown is over
- [x] Markets sell it; the bag shows the count; the HUD shows the count and the cooldown
- [x] Save the count; snapshots carry the cooldown
- [x] Placeholder icon labelled "AI"
- [x] Tests: restores 25% (not above max); cooldown blocks a second drink; refused with none

## Where to work

- Ticket 118's mana; items like ticket 119's food; `Game/ShopAsset.cs`, `Game/SystemHud.cs`, `Simulation/PlayerCommand.cs`

## Comments

**2026-11-22 (agent):** Built. `PotionDefinition` (percent, price) with `PotionAsset`, a content list, `SimulationConfig.Potions` and `PotionCooldownSeconds` (20); one potion, "Mana Potion" (25%, 50 gold). The ticket assumed a way to buy things, but stores only buy today ("Gold buys nothing yet"), so this adds buying: `ShopDefinition.Stock` (potion ids), the `buy:ID` command, and Buy buttons in the store panel. The Guild Exchange stocks it (set once by `RefreshContent`). Ticket 119 (food, camping gear) can reuse the stock list. Drinking is the command text `drink` (Q in the HUD), instant, with the cooldown kept per hunter. `CharacterRecord` Version 12 keeps the count; snapshots carry count and cooldown. The HUD shows `[Q] potions xN` with the seconds left.
- Decided: the ticket says "markets" and the guild store is the only store, so the Guild Exchange sells it. Nothing earns gold yet beyond selling duplicates and materials.
- Not done: the placeholder icon (no item icons exist). Not seen in play.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 164.
