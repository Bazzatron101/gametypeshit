# 143: The guild shows a gate's rewards after five clears

**What to build:** Once a gate has been cleared five times, the guild's gate board shows that gate's full reward list. From the developer, 2026-11-22: "the loot pool for the dungeon stays fixed and the guild will show the player all the rewards after the dungeon is cleared 5 times".

**Read first:** ADR 0007, ticket 114. `docs/agents/working-a-ticket.md`.

**Blocked by:** none (works with today's drop lists; scrolls join when 114 lands)

**Status:** ready-for-agent

## Decided

- Clears are counted per gate in the host's world (any clear, solo or co-op, with or without a quest).
- At 5 clears (a configuration value), the gate board's entry for that gate shows its whole drop list: every item with its rarity, and which ones the viewing player already owns.
- Before 5, the board shows "Rewards: cleared N of 5 times to learn them".

## To build

- [ ] A clear count per gate in the world; `WorldRecord` saves it (bump `Version`); snapshots carry it
- [ ] Gate board: the reward list at 5+, the progress line before
- [ ] Tests: the count rises on a clear; the list appears at the fifth; a guest sees the host's count

## Where to work

- Clears: `Simulation/SimulationWorld.Gate.cs`; world save `Game/Saves.cs`; board `Game/GateBoard.cs`
