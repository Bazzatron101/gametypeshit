# Working a ticket

Read this before you start any ticket in `.scratch/hunter-system/issues/`. It holds the rules every ticket
assumes, so tickets don't repeat them.

## Pick and start

1. Work only tickets whose `Status:` is `ready-for-agent` and whose `Blocked by:` tickets are all `done` or
   `ready-for-human`. Lowest number first unless the developer named one.
2. Read the whole ticket, including **Decided** and **Comments**. Decisions there are final. If a ticket
   still has an open question, stop and set it to `needs-info` (see "When you are stuck").
3. Read the ADRs the ticket names (`docs/adr/`). If your change contradicts one, stop and ask.

## Where things go

The game is C# in Unity 6.6 (`6000.6.8f1`). One rule outranks the rest: **gameplay rules live in
`Assets/Scripts/Simulation`, never in Unity scripts.** The simulation has no `UnityEngine`; it runs the
same on host and guests, so it must be deterministic: whole numbers or the existing fixed math, no
`System.Random` or `UnityEngine.Random`, no clocks. A random outcome is a hash of known values (tick, player,
gate) as loot does: see `Mix` and `WeightedPick` in `SimulationWorld.Gate.cs`.

| You need to... | Do it in |
| --- | --- |
| Add a rule, a mechanic, a stat | `Assets/Scripts/Simulation/SimulationWorld.<Area>.cs` (a partial class per area) |
| Add a kind of content (items, recipes, materials) | A definition class in `Simulation/`, a `...DefinitionAsset` ScriptableObject in `Assets/Scripts/Game/` with a `ToDefinition()`, a list on `GameContentAsset` (and its `ToConfig`), a field on `SimulationConfig` |
| Make the content itself | The builder data in `Assets/Editor/GreyboxSceneBuilder*.cs` (for example `SkillData`, `GearData`), then run **Refresh Content** (below). Don't hand-write `.asset` YAML |
| Let a player do something | A press at a place (a store, chest, anvil, camp...): a new `ActionKind` at the end of the enum in `Simulation/PlayerAction.cs` (never renumber one; move `LastKind`), a maker beside the others, a `case` in `SimulationWorld.Actions.cs`, and the screen sends it with `SimulationRunner.RequestAction`. The wire carries it already; add it to `PlayerActionTest.OneOfEach`. Anything else (movement, combat, a held key): a field on `PlayerCommand`, its bits in `Netcode/Wire.cs`, handled in `SimulationWorld.cs`'s command step. Never change the world straight from UI, and never put words to parse in a command |
| Let the host or world do something | An operation in `SimulationWorld.Operations.cs` (queued, applied next tick) |
| Keep something on the character | `CharacterRecord` (`Simulation/CharacterRecord.cs`): bump `Version` (now 8), read old versions with defaults, capture and apply it in `SimulationWorld.Characters.cs`. Test in `CharacterRecordTest` |
| Keep something on the host's world | `WorldRecord` in `Game/Saves.cs`: bump its `Version` (now 4), read old versions. Test in `SaveFilesTest` |
| Show it to guests | Snapshots (`SimulationWorld.Snapshot.cs`, test `SimulationSnapshotTest`) for state; events (`SimulationEvents.cs` + `SimulationEventCodec.cs`) for things that happened |
| Add a screen | An IMGUI `MonoBehaviour` in `Assets/Scripts/Game/` like `GearPanel.cs`: open and close with `ThirdPersonCamera.ReleaseCursorForMenu` / `EndMenu`, close on Escape |
| Add a scene object | The scene builder (`GreyboxSceneBuilder.cs` `CreateSimulation`, or the continent builder in `Assets/Editor/Overworld/`), not by editing `.unity` files |
| Change the overworld's layout | `Assets/Editor/Overworld/ContinentLayout.cs` |

Every number a designer might tune is a configuration value on an asset, not a constant in code.

## Art

Every art file you make (mesh, material, texture, prefab, icon) is a placeholder: give it the Unity label
`AI` in its `.meta` and an `_AI` suffix in its name. Make it from simple shapes in code, as
`EnvironmentArtSetup.cs` and `GearLookSetup.cs` do.

## Running things (no Unity window needed)

The Unity editor must be closed; check that `Temp/UnityLockfile` is free.

- Tests: `pwsh scripts/test.ps1` (EditMode), `pwsh scripts/test.ps1 -Platform PlayMode`, add
  `-Filter Name` to run one class.
- Editor menu items in batch mode:
  `"C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod <Method> -logFile Logs/<name>.log`
  - Refresh Content: `HunterSystem.Editor.GreyboxSceneBuilder.RefreshContent`
  - Rebuild greybox, arena and co-op scenes: `HunterSystem.Editor.GreyboxSceneBuilder.BuildAll`
  - Rebuild the continent: `HunterSystem.Editor.GreyboxSceneBuilder.BuildContinent`
  - Rebuild the open world: `HunterSystem.Editor.GreyboxSceneBuilder.BuildOpenWorld`

## Done means

1. Every box in the ticket is ticked, and each tick is true.
2. New rules have EditMode tests through the simulation (see `SimulationCombatTest.cs` for the style:
   build a world, step it, assert on state). Anything in a scene has a PlayMode test.
3. Both test suites pass in full. If a test you didn't touch fails, find out why; don't change its
   assertion unless the ticket changes that rule (and say so in the ticket).
4. `ContentValidationTest` passes, with a new check for any new content rule the ticket states.
5. Scenes are rebuilt if the builder changed.
6. In the ticket: tick the boxes, then set `Status:` to `ready-for-human (<what the developer should try,
   in one line>)`, or `done` if there is nothing to try by hand. Add a dated comment under `## Comments`
   saying what you built, anything you decided that the ticket didn't, and what you couldn't check.
7. Commit only if the developer asked you to.

## When you are stuck

If the ticket doesn't say how something should behave and the choice would change what a player sees, don't
guess. Add a comment with the question and two or three options (yours first), set `Status: needs-info`,
and stop. Small technical choices (names, file layout, data structures) are yours: make them and note them
in your closing comment.
