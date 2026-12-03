# 169: Play-test: camera, screens, graphics and co-op

**What to build:** Nothing new. These tickets are built and tested by code; each needs a person at the editor or a second PC. Gathered from their tickets on 2026-12-04, which are closed and point here. Tick a box when it works. For anything that doesn't, write a short note under Comments, or make a new ticket.

**Read first:** `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** ready-for-human (play each box)

- [ ] **13, two-PC Steam co-op:** on two PCs, invite and join through Steam with no network setup, and check joining mid-gate follows its rule
- [ ] **147, player actions:** play through a store, the chest, the anvil, the kitchen, the scribe and a camp with a friend. Every button does what it did
- [ ] **138, first-person camera:** press V in play, or use Camera in the Escape menu: first person at eye height, your body hidden, movement and attacks as before
- [ ] **139, first-person arms:** press V, swing a weapon, cast a skill, dodge. The arms and weapon move with each (clipping through walls is ticket 158)
- [ ] **140, aim up and down:** in a gate or the overworld, look up and fire a bolt at something on a ledge, then look down. The cross in the middle of the screen is the aim
- [ ] **154, UI scale:** press Escape and click "Text and menus" up to 200%. Every screen and the HUD grow, and buttons still click where they are drawn (gear, store and map at 100% and 200%). Run `UiScaleSceneTest` from the editor's Test Runner
- [ ] **80, lighting:** open any scene and press Play: a warm tonemapped look with vignette and bloom, a darker torch-lit mood in each gate. Escape > Graphics cycles Low, Medium and High. Judge the bloom strength, the fog colours and how dark the warren is (all in the mood assets)
- [ ] **80, frame time:** on High, in the arena with a full party and many enemies, note the frame time here
- [ ] **80, screenshots:** put screenshots of the guild town, the overworld, each gate and the Battlefield in a comment here
- [ ] **80, the sun:** outside gates the sun follows the day clock (white-warm at noon, orange at dawn and dusk). Decide whether to warm the clock's colours; if yes, make a ticket

## Comments
