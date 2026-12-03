# 151: Sound: hits, skills, footsteps, the menus and the places, with placeholder sounds

**What to build:** The game has no sound at all: no `AudioSource` anywhere in `Assets/Scripts`, no audio files, and several tickets list "a hit sound (the game has no audio yet)" as not done (ticket 47). Give every kind of moment a sound, driven by what the simulation already reports, with placeholder sounds made in code, so real sounds can be dropped in later. Found in a code review on 2026-12-03.

The spec commissions music and key art later (stories 63 and 86); this ticket is the sound effects and the slots music will fill, not the music itself.

**Read first:** spec stories 63 and 86; ADR 0011 (perfect-dodge feedback); `docs/agents/working-a-ticket.md` (Art: placeholders are labelled AI).

**Blocked by:** none

**Status:** needs-triage (deferred by the developer on 2026-12-04: build it later, after more content lands)

- [ ] One sound player in `Assets/Scripts/Game/` that listens to the simulation's events (`SimulationEvents.cs`: `DamageDealt`, `PlayerDamaged`, `AttackDodged`, `SkillUsed`, `PlayerLeveledUp`, `RoomCleared`, `GateCleared`, `BossEnraged`, `ItemCrafted`...) and plays the sound set for each, in 3D at where it happened
- [ ] Which sound goes with which event is data (an asset a designer edits), not code; an event with no sound set is silent
- [ ] Footsteps and a landing for hunters, by ground (grass, stone, water's edge) where the ground knows its kind
- [ ] Menu sounds: open, close, click, buy, sell, a refused action
- [ ] Ambience by place: the overworld by day and night, each gate's mood (the lighting moods of ticket 80 are a natural key), the guild town
- [ ] A music slot per place and for bosses, silent until music exists
- [ ] Master, effects and music volume in the Escape menu, kept between sessions like the graphics setting
- [ ] Placeholder sounds generated in code (tones and filtered noise), each with the `AI` label and an `_AI` suffix
- [ ] Guests hear what they see: sounds come from events a guest's world receives too
- [ ] A PlayMode test that a hit, a level-up and a menu click each play their sound

## Notes

- To settle in triage: whether sound is wanted before the M3 feel review's kill-switch (ticket 21) or after; how many voices at once in a ten-player fight (a limit per event kind avoids a wall of noise).

## Comments

**2026-12-04 (developer, recorded by agent):** Not now: sound waits until more content has landed. Re-triage it then.
