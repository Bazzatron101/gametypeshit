# 154: One UI scale for every screen

**What to build:** Make every screen and HUD readable on any monitor, with one UI scale the player can change. Found in a code review on 2026-12-03. Of the 28 IMGUI screens in `Assets/Scripts`, only `DamageNumbers` scales with the screen (`GUI.matrix`); the rest use fixed sizes in pixels (text of 13 to 16 px, boxes of fixed widths), made at 1920 × 1080. On a 2560 × 1440 monitor the text is three quarters of the size it was designed at, on 4K half.

**Read first:** `docs/agents/working-a-ticket.md` ("Add a screen").

**Blocked by:** none

**Status:** done (play-test moved to ticket 169)

- [x] One UI scale: by default the screen's height over 1080, and a setting in the Escape menu (for example 75% to 200%) kept between sessions like the graphics setting
- [x] Every screen and HUD in `Assets/Scripts/Game/` (and the co-op launcher's panel) draws at that scale, through one shared helper rather than each screen doing its own sums
- [x] Screens anchored to an edge or the centre stay there at any scale and never run off the screen at 1280 × 720 at 100%
- [ ] Clicks land on what is drawn at every scale
- [ ] A PlayMode test that opens the gear, store and map screens at 100% and 200% and checks a button is where it is drawn and on screen
- [x] "Add a screen" in `working-a-ticket.md` says to use the helper

## Notes

- To settle in triage: whether to keep IMGUI with a scale, or move the screens to UI Toolkit (which scales on its own, but is a rewrite of every screen). This ticket assumes keeping IMGUI.

## Comments

**2026-12-03** (Claude)

*Built.* `Game/UiScale.cs`: the factor is the screen's height over 1080 times the player's setting (75% to 200%, `PlayerPrefs` key `uiScale`, 100% by default). Every one of the 28 screens and HUDs (and the co-op launcher's panel) begins `OnGUI` with `using var uiScale = UiScale.Begin();`, which sets `GUI.matrix` and puts it back after, and lays out in `UiScale.Width` × `UiScale.Height` instead of `Screen.width` × `Screen.height`; none uses the raw screen size any more. Labels over things in the world (nameplates, damage numbers, the map's waypoint) go through `UiScale.FromScreen`. The Escape menu has a "Text and menus: 100% (click for 115%)" button beside Graphics. `working-a-ticket.md`'s "Add a screen" row says how.

*Decided.*
- **Kept IMGUI** with a scale, as the ticket assumed (UI Toolkit would be a rewrite of every screen).
- **The setting multiplies the automatic scale:** at 4K the screens are already drawn twice as big at 100%; 200% there is four times.
- **Two screens scroll when taller than the screen:** the class picker (eight classes, about 714 high) and the Escape menu with its class list open (about 748) ran off a 1080p screen at 200%, where the screens have 960 × 540 to lay out in; they are capped to the screen and scroll. Every other screen is under 540 high.
- **The map's zoom** counts in scaled units, so on a big screen it opens at the same zoom as on 1080p.

*Not done, and why.* IMGUI does not draw at all in Unity's batch mode, with or without graphics (checked both), so no automated run can see a screen drawn. `UiScaleTest` (EditMode, 7) checks the arithmetic at 720p, 1080p, 1440p and 4K, the setting's range and steps and keeping it, and where a world label lands. `UiScaleSceneTest` draws a probe at 100% and 200% and checks the scale, that a click at a pixel comes into the scaled space, and that the matrix is put back; it skips itself in batch mode, so run it from the editor's Test Runner. The fifth box (a test of the gear, store and map screens' buttons at 100% and 200%) needs the same: it stays open, and so does the fourth until someone has clicked through at 200%.

*Tests.* EditMode 1324 of 1325 (the measurement skipped), PlayMode 57 of 58 (the probe skipped in batch mode).


**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 169. Its open boxes (clicks land where drawn at every scale; the gear, store and map screens at 100% and 200%) need a person at the editor, since IMGUI does not draw in batch mode, so they are part of the play-test.
