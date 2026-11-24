# 146: The forge minigame

**What to build:** Crafting yourself at a blacksmith is played as a short forge minigame. Doing it well raises the odds of a higher rarity; doing it terribly ruins the piece. From the developer, 2026-11-23: "I want the crafting to be a interactive game where the player will put time into making the item and through doing it to a perfect standard it will increase their chances of making the item a higher grade".

**Read first:** ADR 0029 (its 2026-11-23 update has the rules). `docs/agents/working-a-ticket.md`.

**Blocked by:** 130: Craft your own gear at the blacksmith (this ticket produces the score 130's craft command takes)

**Status:** ready-for-human (at the anvil block press Craft on a recipe and play the forge: hold Space or the left mouse button to heat, press on the strikes and the quench; say if it feels too easy or too hard)

## Decided

- **Forge in steps** (developer, 2026-11-23). One craft plays these stages in order, all on one key (Space) or the left mouse button:
  1. **Heat:** hold to pump the bellows; the metal's glow rises while held and falls when let go. Release when the glow is inside the target band. One scored moment.
  2. **Strike:** a marker sweeps across a bar; press as it crosses the target. One scored moment per strike.
  3. **Quench:** the metal's colour cools along a bar; press when it reaches the target band. One scored moment.
- Each moment scores **Perfect 100, Good 60, Miss 0** by how far from the target centre it lands. The craft's score is the average of all moments, rounded down: a whole number 0–100.
- **Harder by rank** (developer, 2026-11-23), all configuration values:

  | Recipe rank | Strikes | Extra stage | Perfect window | Good window |
  | --- | --- | --- | --- | --- |
  | E–D | 4 | none | ±60 ms | ±140 ms |
  | C–B | 6 | none | ±45 ms | ±110 ms |
  | A–S | 8 | a second heat before quench | ±35 ms | ±90 ms |

  Heat and quench windows are bands on their bars; size them so their Perfect and Good feel like the strike windows at each rank.
- **Both experience and score count** (developer, 2026-11-23): experience sets the base odds (ticket 130); the score scales Epic and Legendary for this craft (ticket 130 applies it).
- **Under 25% the piece is ruined** (developer, 2026-11-23): ticket 130 applies the loss. The minigame's end screen says so plainly.
- The minigame is presentation on the crafting player's own machine. Only the final score goes to the simulation, in the craft command (ticket 130). The world keeps running behind it; crafting is only in town, so nothing can attack.
- **Paying the smith** (ticket 131) skips the minigame.
- A run takes about 20–40 seconds. It can be cancelled before the quench; cancelling spends nothing.

## To build

- [x] A pure scoring class with no Unity dependencies (for example `ForgeRun`): given the stage plan for a rank and a list of input times, it returns each moment's grade and the final score. All timing in milliseconds as whole numbers
- [x] `ForgeTuningAsset` holding the table above and the bar speeds
- [x] The forge screen (IMGUI, like the other panels): the glow bar, the sweeping strike bar, the quench bar; Perfect/Good/Miss pops after each moment; a running score; an end screen with the score and what it does to the odds (or "Ruined" under 25)
- [x] Clicking Craft on ticket 130's screen opens the forge; at the end it sends the craft command with the score; Cancel before the quench closes it with nothing spent
- [x] Simple placeholder visuals (an anvil, glowing bar, sparks on Perfect) labelled "AI"; a sound hook on each moment (silent for now)
- [x] EditMode tests for the scoring class: all hits at centre score 100; all misses 0; a Good at the window edge; the rank table gives 4, 6 and 8 strikes and the A–S second heat; averaging and rounding down
- [x] A PlayMode test: the forge opens from the crafting screen, a scripted run of inputs ends with the expected score in the craft command

## Where to work

- Scoring: a new file in `Assets/Scripts/Game/` (it is presentation-side input timing, so not in `Simulation/`), with no `UnityEngine` calls in the scoring logic so it can be tested directly
- Screen: model the panel on `Game/ShopPanel.cs` and the cursor handling in `Game/ThirdPersonCamera.cs` (`ReleaseCursorForMenu` / `EndMenu`)
- Hook-up: ticket 130's crafting screen and craft command
- Tests: a new `ForgeRunTest` (EditMode) and `ForgeSceneTest` (PlayMode)

## For the developer

The windows and stage counts are a first pass. Play a few crafts at each rank and say if it feels too easy or too hard; they are all on `ForgeTuningAsset`.

## Comments

**2026-11-24 (agent):** Built. `Forge.cs` in `Game/` has the scoring with no Unity in it: `ForgePlan` (strikes, second heat, Perfect and Good windows, the bars' timings), `ForgeRun` (stages in order, grade from an error in milliseconds, 100/60/0 points, the score as the average rounded down) and `ForgeSession`, a whole-millisecond run fed time and whether the one key is held. Heat: hold to raise the glow, the moment is the release, graded by the glow's distance from the mark at the bar's speed. Strike: the marker crosses the bar in 1.4 s and the press is graded against the middle. Quench: the metal cools over 3 s and the press is graded against the mark. A moment never pressed is a Miss; a Perfect, Good or Miss pops for 0.6 s. `ForgeTuningAsset` (made by the builder, set on the content asset) holds the table: E to D 4 strikes, 60 and 140 ms; C to B 6 strikes, 45 and 110; A to S 8 strikes, a second heat before the quench, 35 and 90. The crafting screen's Craft now opens the forge; at the end it sends the craft command with the score (ticket 130 does the rest: odds, ruin under 25) and shows an end screen with the score, what it does to the odds, or "Ruined" plainly. Cancel (the button or Escape) works until the quench starts and spends nothing. The smith buttons skip it. `MomentGraded` is the silent sound hook. A Perfect flashes the screen gold; the bars are drawn with plain rectangles, so there is no art file to label.
- Decided: "recipe rank" is read from the piece's rarity (Common and Rare are E to D, Epic C to B, Legendary A to S), as recipes carry no rank. The heat and quench windows are the same milliseconds as the strikes' (the bars' speeds turn distances into time), so Perfect and Good feel alike at each rank. Heat gives up after 6 s of not pressing.
- Tests: `ForgeRunTest` (centre scores 100, misses 0, windows inclusive and a Good worth 60, average rounded down, the rank table gives 4, 6 and 8 strikes and the second heat at the top, a perfectly played run scores 100 at every rank, no input scores 0 in under 45 s, a late press, cancelling until the quench, the sound hook) and `ForgeSceneTest` (Craft opens the forge, a perfect scripted run puts 100 in the craft command and makes a piece, no input is a ruin that still counts and keeps the fee, cancelling spends nothing). EditMode 1207 and PlayMode 55 pass.
- Not checked by hand: how it plays and looks, and the real mouse and key input (the tests drive the run with scripted time). The numbers are a first pass, all on `ForgeTuning.asset`.
