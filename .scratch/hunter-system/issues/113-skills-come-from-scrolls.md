# 113: Skills come from scrolls

**What to build:** Skills are no longer learned by level. They are learned by reading a scroll, a new kind of loot. From the developer, 2026-11-19: players get spells from scrolls "in the loot pool for the dungeons or quests and most of the scrolls will be locked so they can only be used for some classes".

**Read first:** ADR 0026, ADR 0016 (duplicates), ADR 0022 (specialties). `docs/agents/working-a-ticket.md`.

**Blocked by:** none (112 can land in either order)

**Status:** done (play-test moved to ticket 164)

## Decided

- A scroll is loot naming one skill and a **lock**: a list of class ids and a list of specialty ids. A hunter can read it if their class is in the class list **or** one of their specialties is in the specialty list. Both lists empty = any class (developer, 2026-11-22).
- Reading learns the skill for good and uses the scroll up. Reading is allowed **anywhere**, inside gates too (developer, 2026-11-22).
- A scroll the hunter can't read (locked to others, or a skill they know) is a duplicate: it sells at stores (ADR 0016).
- **A hunter can hand a scroll to a party member** who can read it (developer, 2026-11-22). Only scrolls, only to someone in the same world, only if they can read it.
- `SkillDefinition.UnlockLevel` is removed. A new character knows **no skills** and fights with weapon attacks (ADR 0018). Specialty picks no longer teach skills.
- Characters keep every skill they already know.
- A learned skill goes into the first empty bar slot, if any.

## To build

- [x] `ScrollDefinition : LootDefinition` with `SkillId`, `ClassIds`, `SpecialtyIds`; asset, content list and config entry
- [x] `CanRead(player, scroll)`: class or specialty match, skill not known
- [x] Commands: read a scroll from the bag; give a scroll to a player id. Both validated on the host (scroll in bag, target present and able to read it)
- [x] Remove `UnlockLevel` (and its validation and level-up learning) and the starter-skills content check; new characters start with an empty skill bar
- [x] Bag shows scrolls with who can read them, a Read button, and a Give list of party members who can read it
- [x] `CharacterRecord` keeps held scrolls (by id); known skills are kept as today. Bump `Version`
- [x] The builder makes one scroll per non-weapon skill: specialty skills locked to their specialty, other class skills to their class; placeholder icons labelled "AI"
- [x] Content check: every scroll names a real skill, classes and specialties
- [x] Tests: read a scroll; refuse a locked one; refuse a known skill; specialty-locked scroll read by that specialty; give to a party member who can read it; refuse a give to one who can't; new character has no skills; old save keeps its skills

## Where to work

- Loot types: `Simulation/Loot.cs`, `Simulation/Gear.cs` (model a new subclass on `GearDefinition`)
- Learning skills today: `Simulation/SimulationWorld.Skills.cs` (`Learn`, `ValidateSkills`, the starter check), `SimulationWorld.Characters.cs` (level-up learning, line ~178), `SimulationWorld.Specialties.cs`
- Commands: `Simulation/PlayerCommand.cs`, `Netcode/Wire.cs`, `SimulationWorld.cs`
- Content: `Game/SkillDefinitionAsset.cs`, `Game/GameContentAsset.cs`, `Assets/Editor/GreyboxSceneBuilder.cs`
- Bag UI: `Game/GearPanel.cs`
- Save: `Simulation/CharacterRecord.cs`

## Heads-up

Many existing tests assume starter skills (for example `ClassPickerSceneTest` expects a new Wizard to know Fireball). This ticket changes that rule: update those tests to teach skills by scroll, and list the tests you changed in your closing comment.

## Out of scope

- Where scrolls drop (ticket 114) and quest scrolls (115). Until those land, scrolls come only from tests and the arena (give the arena panel a "give every scroll" button).

## Comments

**2026-11-24 (agent):** Built. `ScrollDefinition` (`Simulation/Scrolls.cs`) with `CanRead`; `SimulationConfig.Scrolls`; `Player.Scrolls`; scrolls are kept in the character save (version 14), in snapshots and in the reward event. Read and give go through the existing command text channel (`read-scroll:<id>`, `give-scroll:<player>:<id>`) rather than new `PlayerCommand` fields, as the chest and shop commands do. `UnlockLevel` is gone, so are level-up learning, starter skills and the starter content checks; a pick no longer teaches skills; a new character knows nothing; old saves keep what they knew. A scroll the hunter cannot read, already holds, or knows the skill of counts as a duplicate when drawn (it sells). The builder makes one scroll per skill (`scroll-<skill id>`), locked to the specialty for specialty skills, else to the class. The bag screen (I) lists scrolls with Read and Give-to buttons; the arena has "Give every scroll".
- Decided: bot teammates do not read scrolls. `CompanionParty.TeachClassSkills` gives them their class skills (those with a scroll, not specialty ones) in skill order, one more at levels 1, 3, 5, 10, 15, 20, so experienced teammates still fight better.
- Decided: `SimulationConfig.KnowEverySkillAtStart` (off in the game) lets tests start a player with every skill; the arena's class swap now drops the old class's skills.
- Tests changed: ClassTest (starts with no skills; class swap; classless), SpecialtyTest (a pick teaches nothing), SimulationSkillsTest (learning tests; removed the starter and unlock-level cases), SimulationChargeTest, SimulationArenaControlsTest, CharacterRecordTest, GearTest, CompanionTest, CompanionHealingTest, ContentValidationTest (removed the unlock-level checks), PlayMode: ArenaChargeTest, ArenaTest, CharacterSaveSceneTest, ClassPickerSceneTest, GreyboxModifiersTest, GreyboxSkillsTest. New: ScrollTest and a content check that every skill has one scroll.
- Not done: no placeholder scroll icons (scrolls show as text). Not checked by hand: how the bag screen looks. `CharacterCodec.Encode(record, version)` is now public so a test can write an old version.
- Both suites pass (EditMode 1120, PlayMode 52).

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 164.
