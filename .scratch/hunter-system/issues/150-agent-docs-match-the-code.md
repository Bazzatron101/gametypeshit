# 150: Make the agent docs match the code, and write the missing CONTEXT.md

**What to build:** Bring `docs/agents/working-a-ticket.md` up to date and write the `CONTEXT.md` that `CLAUDE.md` and `docs/agents/domain.md` point to. Found in a code review on 2026-11-26. Every ticket tells agents to read these first, so stale numbers cause wrong save code.

What is out of date:
- **Save versions.** The doc says `CharacterRecord` is "now 8" and `WorldRecord` "now 4". The code has `CharacterRecord.Version = 18` (`Simulation/CharacterRecord.cs:134`) and `WorldRecord` version 8 (`Game/Saves.cs:461`). Better: drop the numbers and say "bump it by one from the constant in the file".
- **Number types.** The doc says the simulation uses "whole numbers or the existing fixed math". It uses `float` and `MathF` throughout (`Vec3`, `Boss`, `Definitions`, about 60 files), and the host's snapshots correct any small difference between machines (ADR 0004). The rule that matters is: no random numbers and no clocks; randomness is a hash of known values. The doc should say that, and say that float is fine.
- **`CONTEXT.md` does not exist.** `CLAUDE.md` says "one `CONTEXT.md` ... at the repo root". The game has many words with exact meanings (gate, floor, leak, hub, guild town, specialty, trial, rank-up quest, scroll, fusion, camp, fatigue, town development, region...), now only found by reading tickets.

**Read first:** `CLAUDE.md`, `docs/agents/domain.md`, `docs/agents/working-a-ticket.md`.

**Blocked by:** none (if ticket 147 lands first, also update its "Let a player do something" row)

**Status:** done

- [x] `working-a-ticket.md` no longer states save version numbers; it says where to read them
- [x] `working-a-ticket.md` describes the determinism rule as the code follows it (floats allowed; no randomness except hashes of known values; no clocks)
- [x] `CONTEXT.md` at the repo root: a glossary of the game's terms, each with one or two lines and the ticket or ADR that defines it
- [x] Each table row in "Where things go" is checked against the code and fixed where a file or method has moved
- [x] Ticket 79's open box about removing the straight-line gate path gets a comment: the 16 class trials still use it on purpose, so it stays (or the developer says otherwise)

## Comments

**2026-12-03** (Claude)

*Done.*
- `docs/agents/working-a-ticket.md`: the save rows say to add one to the `Version` constant in the file (it was "now 8" and "now 4"; they are 18 and 8), and name `CaptureCharacter` and `ReplaceCharacter`. The determinism paragraph says what the code does: no random numbers and no clocks, randomness a hash of known values, and `float` is fine because the host's snapshots correct small differences (ADR 0004).
- Every "Where things go" row checked against the code. Fixed: `GameContentAsset` has `ApplyTo`, not `ToConfig`; not every content asset is a `...DefinitionAsset`. The "Let a player do something" row was already rewritten by ticket 147.
- "Running things": the tests are run with `powershell -ExecutionPolicy Bypass -File scripts/test.ps1` (this PC has no `pwsh`), with how long each suite takes and the quick compile with Unity's `dotnet` (and why a new file is missing from the `.csproj` until Unity runs).
- `CONTEXT.md` at the repo root: 60 terms in seven groups (people and worlds, the overworld, gates, growth, fighting, things, story), each with the ticket or ADR behind it. Where the project uses two words for one thing it picks one: hunter, not player character; guild town, not hub; gate, not dungeon; floor, not level; species for hunters and race for enemies; store, not shop; loot pool, not drop list; bot teammate, not companion.
- Ticket 79 has a comment: the straight-line gate path stays, since the trials, the Cellar Warren and the Battlefield use it on purpose.

*Decided.* Rank is the host's world's (the code keeps one `WorldRank`; a hunter has a level, not a rank), so the glossary says so.

