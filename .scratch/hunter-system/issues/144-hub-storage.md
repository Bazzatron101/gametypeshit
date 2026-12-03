# 144: Storage in the guild town

**What to build:** A storage chest in the guild town where a hunter keeps items out of their bag: gear, scrolls, materials, ingredients, food. From the spec (story 50: "storage in the hub, so that I can manage items between runs") and the developer, 2026-11-22: hub storage holds materials.

**Read first:** ADR 0017 (the bag), ADR 0005 (characters are saved by their owner). `docs/agents/working-a-ticket.md`.

**Blocked by:** 127: Crafting materials

**Status:** done (play-test moved to ticket 168)

## Decided

- Storage is per character (it travels with the character's save), opened at a chest in the guild town; not inside gates or out in the world.
- Anything in the bag can be stored and taken back; stackable items move by count.
- No size limit for now.

## To build

- [x] Stored items on the character; `CharacterRecord` keeps them (bump `Version`)
- [x] Store and take commands, checked by the host (at the chest, item held)
- [x] A chest in the guild town (placeholder labelled "AI"), E to open; a two-column screen (bag, storage) with move buttons and counts
- [x] Tests: store and take back gear, scrolls and a stack; save and load keep storage; refused away from the chest

## Where to work

- `Simulation/CharacterRecord.cs`, `Simulation/SimulationWorld.Hub.cs`, a screen modelled on `Game/GearPanel.cs`, the guild town in `Assets/Editor/Overworld/ContinentLayout.cs` and `Game/Overworld/TownPlanner.cs`

## Comments

**2026-11-22 (agent):** Built. `StorageDefinition` (config list, `StorageAsset`, a "Guild Chest" made by the builder at the hub's centre plus 7 m east and 5 m north, mirroring the Guild Exchange) and `SimulationWorld.Storage.cs`. Stored gear and material stacks are per character: `CharacterRecord` Version 10, snapshots and `PlayerState` carry them. `StoragePanel` (E at the chest) shows bag and chest with Store/Take and "all" for stacks. Scenes rebuilt (`BuildAll`).
- Decided: the store/take commands ride the existing sell command's text (`store:ID`, `take-all:ID`...), so no wire change. A worn piece must come off before it can be stored. Scrolls, ingredients and food are not items yet; they join when their tickets add them.
- Not done: the chest has no model in the world (like the stores, only its position exists), so the placeholder "AI" art is still to come. Not seen in the game.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 168.
