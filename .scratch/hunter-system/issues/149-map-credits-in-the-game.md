# 149: Show the map's data credits in the game

**What to build:** A credits screen in the game that shows the map credits for Sicily's elevation and OpenStreetMap data. Found in a code review on 2026-11-26.

ADR 0028 says "a credits entry in the game and a note beside the source files". The note exists (`docs/maps/CREDITS.md`, `docs/maps/sicily-sources.md`), but nothing in `Assets/` shows it to players. OpenStreetMap's licence (ODbL) asks for a visible credit wherever the map is used, and the Copernicus DEM asks for its own wording, so this needs to be in place before anyone outside the developer plays a build.

**Read first:** ADR 0028, `docs/maps/CREDITS.md`. `docs/agents/working-a-ticket.md` ("Add a screen").

**Blocked by:** none

**Status:** done (play-test moved to ticket 167)

- [x] A Credits screen opens from the Escape menu (and from the main menu, if there is one)
- [x] It shows the exact wording in `docs/maps/CREDITS.md` for Copernicus DEM GLO-30 and for OpenStreetMap (with the link to openstreetmap.org/copyright), and the line that gates named after real places are fiction
- [x] The text comes from one asset (for example a `TextAsset` under `Assets/Data/`), so it can be added to later (Fish-Net, Facepunch.Steamworks, music) without code
- [x] A test checks the credits asset contains the OpenStreetMap and Copernicus lines
- [x] The full-screen map (ticket 137) shows a small "© OpenStreetMap contributors" line in a corner

## Notes

- Other licences in the build (Fish-Net, FishyFacepunch, Facepunch.Steamworks) may also want a line; listing them is welcome but not required here.

## Comments

**2026-11-26** (Claude)

*Built.* `Assets/Resources/Credits.txt` holds the credits; `GameCredits.Text` reads it (`Resources.Load`, since the Escape menu is added to scenes at run time and has no inspector references). The Escape menu has a Credits button that shows them in a scrolling panel with Back; Escape steps back from the credits to the menu, and the menu always opens on its buttons. The map screen (M) shows `GameCredits.MapLine`, "© OpenStreetMap contributors", in its bottom-right corner. `docs/maps/CREDITS.md` now says the game shows its lines and that `CreditsTest` keeps the two in step.

*Decided.*
- **The file lives in `Assets/Resources/`**, not `Assets/Data/` as the ticket suggested: `Resources` is how a run-time-added screen finds an asset. To credit more later (Fish-Net, Facepunch.Steamworks, music), add lines to that file; no code changes.
- **The main menu:** the game has no separate main menu; the co-op launcher's start panel is it, and the Escape menu is added to that scene too, so Credits is reachable before play.
- **Wording:** the in-game text is `CREDITS.md`'s lines without the Markdown marks (bold and code). `(c)` is kept as written there; the map corner uses ©.

*Tests.* New: `CreditsTest` (the file carries both map credits, the link and the fiction line; every credit line of `docs/maps/CREDITS.md` is in it word for word) and `EscapeMenuSceneTest.TheMenuShowsTheCreditsAndGoesBack`. EditMode 1311 of 1318 pass (1 skipped); PlayMode 56 of 57. The six failures are the continent road and trade tests that the uncommitted Sicily road work changes, as at tickets 147 and 148. No scene needs rebuilding.


**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 167.
