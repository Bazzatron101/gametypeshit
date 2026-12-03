# 63: Enemy races as data, with weaknesses

**What to build:** Make a race a real thing in the content. A race is its own asset (name, look, weaknesses), and every enemy definition names its race. Goblins become the first race (Goblin, Hobgoblin, and later the goblin archer and shaman). Add the Beasts race (its enemies come in later tickets). Races take more or less damage from certain tags. Split from ticket 62.

**Blocked by:** none (parent: 62)

**Status:** done (play-test moved to ticket 165)

- [x] A race asset holds a name, a look (body colour/shape placeholder) and damage multipliers by tag
- [x] `EnemyDefinitionAsset` names its race; the simulation's `EnemyDefinition` carries what it needs (the multipliers), not Unity assets
- [x] Goblin and Hobgoblin belong to Goblins; the Shield Crystal belongs to no race
- [x] Weaknesses: Beasts take extra fire damage, Goblins take extra holy damage (numbers are data, tuned in playtest)
- [x] A hit's tags (ticket 08) decide the multiplier; damage numbers show when a hit was strong against the target
- [x] `EnemyView` shows each race's look; new looks are placeholders labelled "AI"
- [x] Snapshots and co-op carry the race; the content check holds every enemy to having a valid race (except crystals)
- [x] Tests cover the multipliers, an enemy with no race, and snapshots

## Comments

**2026-11-17 (agent):** Built.
- **Races are data:** a `RaceAsset` holds an id, a name, a placeholder look (body colour, body shape) and damage percentages by tag. Two exist in `Assets/Data/Races/`: Goblins (green, a little shorter, 150% from holy) and Beasts (brown, low and long, 150% from fire). Both are labelled AI. They are listed in GameContent under `races`.
- **Who belongs where:** enemy and boss assets name their race. Goblin, Hobgoblin, the Goblin Warlord and the Goblin King are Goblins. The Shield Crystal has no race.
- **In the simulation:** `EnemyDefinition.Race` is a plain `RaceDefinition` with no Unity assets. Every hit on an enemy goes through `DamageEnemy`. There, the race scales the hit by the skill's tags. Several matching tags multiply together, and plain light and heavy attacks have no tags. `DamageDealt` carries `RacePercent` and `IsStrongAgainstRace`, and the event codec sends both.
- **New tag:** `holy` is a new standard tag. All 16 Cleric skills and the three Cleric weapons carry it, in the assets and in the scene builder.
- **Look:** `EnemyView` tints and stretches the body by its race. Damage numbers for a strong hit are bigger and orange, with a "!".
- **Snapshots and checks:** snapshots write the race with each enemy type. The simulation rejects a race with an unknown tag, a repeated tag, a negative percentage, no id or name, or an empty body. The content test requires every enemy and boss to have a race from the list, except a raid's crystal. It also checks that every race is labelled AI and every Cleric skill is holy.

**Evidence:**
- **Tests:** 10 new `RaceTest` tests, 4 new `ContentValidationTest` tests, and the codec test now covers `RacePercent`.
- **EditMode:** 908 of 908 pass.
- **PlayMode:** 44 of 45 pass. `GreyboxFightTest.GoblinChasesInAndIsDefeatedByLightAttacks` failed once on timing (the goblin's drawn position was 4.95 m from its start, against a 5 m bar). It passed when run again on its own, and it passed in the ticket 60 run.

Not verified: nobody has looked at the race colours or the strong-hit numbers in the editor. The race assets were written by hand, not by rerunning the scene builder.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 165.
