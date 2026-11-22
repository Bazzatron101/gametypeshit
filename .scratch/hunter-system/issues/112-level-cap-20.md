# 112: The level cap is 20

**What to build:** Bring the level cap down from 95 to 20, like D&D. From the developer, 2026-11-19: "the max level will be 20 like dnd as this will keep the tuning of the enemies easy and it wont be hard to calculate a fair difficulty for the players to go against".

**Read first:** ADR 0026. `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-agent

## Decided

- Cap 20, still a configuration value (`ProgressionAsset.levelCap`).
- Rank bands (`ranks[].firstLevel`): E 1, D 5, C 9, B 13, A 17, S 20. Bands no longer promote (ticket 109); they only say which levels a rank's gates are tuned for.
- A level-20 hunter ends about as strong as a level-95 one was meant to: free points per level go from 3 to 15, and each class's per-level stat bonuses are multiplied by 5 (94 levels / 19 levels ≈ 5).
- XP curve: 19 entries. Each band takes about as long to climb as the old band did: the XP to cross a new band equals the sum of the old band's XP (E's four levels = the old 1 to 15), split evenly across the band's levels.
- Charge unlock levels (`chargeUnlockLevel` on skills) are remapped by band: an old level in a band maps to that band's first new level (old 56, the start of B, becomes 13; old 60 becomes 13 too).
- **Old saves above 20** load at 20 with every spent stat point refunded: they get the full level-20 total of free points to spend again (developer, 2026-11-22). Saves at or under 20 keep their level and points.
- Bot companions are clamped to 20 the same way.

## To build

- [ ] `Assets/Data/Progression.asset`: cap 20, 19-entry XP curve, new band first levels, 15 free points per level
- [ ] Class per-level bonuses ×5 in the builder's class data, then Refresh Content
- [ ] Charge unlock levels remapped in the builder's skill data (`SkillData` and the specialty skills), then Refresh Content
- [ ] Loading a character above level 20: level 20, XP 0, stats back to the base values plus class bonuses for 19 levels, all free points unspent
- [ ] Companions clamped the same way
- [ ] The HUD's "MAX LEVEL" shows at 20
- [ ] Tests: progression tests updated for the new curve; a level-60 save loads at 20 with 285 points to spend (19 × 15); a level-12 save is unchanged

## Where to work

- Cap and curve: `Simulation/Progression.cs` (`DefaultCurve`), `Game/ProgressionAsset.cs`, `Assets/Data/Progression.asset`
- Loading a character: `Apply` in `Simulation/SimulationWorld.Characters.cs`
- Companions: `Netcode/Companions/CompanionParty.cs` (already clamps to the cap)
- Skills and classes data: `Assets/Editor/GreyboxSceneBuilder.cs` (`SkillData`), `GreyboxSceneBuilder.Specialties.cs`
- Tests: `SimulationProgressionTest`, `CharacterRecordTest`, `RankPromotionTest`

## Out of scope

- Skill unlock levels (ticket 113 removes them). Gate levels (ticket 116).
