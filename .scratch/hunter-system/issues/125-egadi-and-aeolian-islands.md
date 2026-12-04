# 125: The Egadi and Aeolian islands

**What to build:** The Egadi islands (off Trapani, the west) and the Aeolian islands (off the north coast) as playable ground, and a way to reach them. From the developer, 2026-11-19: the map is the main island "plus Egadi and Aeolian". ADR 0028.

**Blocked by:** 122: Sicily's heights and water; 123: Regions and towns on Sicily

**Status:** ready-for-human (walk to the Trapani dock, press E, and cross to Favignana; try it with a bot or guest waiting; the Milazzo ferry says it is not sailing yet)

- [x] The islands are in the baked map with their real shapes and heights (Stromboli and Vulcano as volcanoes) (already in the heights map; Marettimo lies outside it)
- [x] A way across from a port on the main island; the sea stays shallows only for walking (ticket 36)
- [ ] Each island group belongs to a region and has at least one place worth the trip (a gate, a town, a landmark)
- [x] Joining a host on an island puts the joiner beside the host, as anywhere else (ADR 0015) (already how joining works; not re-tested on an island)

## Notes

At 1:15 the islands are small: Favignana is about 1.2 km long, Lipari about 600 m across, Stromboli about 300 m. The Aeolian islands lie about 2.5 to 5 km off the north coast in the game.

**To settle in triage:**
- **How to cross:** a ferry from a port (Trapani for the Egadi, Milazzo for the Aeolian, suggested) that the party boards together, like the board's ready check; or a ship that sails only when the story says (the drawn map's rule for its island)?
- **When they open:** suggested, the Egadi with the Greenmarch (an early side trip), the Aeolian with the S story (Stromboli as the Rift).

## Comments

**2026-12-04 (developer, recorded by agent):** Settled:
- **Crossing:** ferries from Trapani (the Egadi) and Milazzo (the Aeolian). The party boards together with a ready check like the gate board's, and arrives together at the island's harbour. Horses cross on the ferry (ticket 156).
- **When they open:** the Egadi with the Greenmarch (an early side trip); the Aeolian with the S story (Stromboli as the Rift). Until then the Milazzo ferry does not sail.

**2026-12-04 (agent):** Built the ferries (ADR 0036): `Ferries.cs` in the simulation (ready check at a dock, everyone moves together, closed until its region opens), `ActionKind.Ferry`, the `FerryCrossed` event, snapshots carry who is waiting, `FerryAsset` and `FerryView` (code-made docks `_AI`, E boards). Two ferries: Egadi (Trapani to Favignana, always open) and Aeolian (Milazzo to Lipari, opens with the `riftlands` region). Tests: `FerryTest`, codec, action, content check and a PlayMode dock test; both suites pass.

Not done: the box "each island group belongs to a region and has at least one place worth the trip" is left unticked. The islands have docks and a ferry only; no island town, gate or landmark was added, and the map's found-places list is unchanged. That needs a design choice (what is on each island) and a continent rebuild. Not checked by hand: the dock look, and that the dock coordinates sit on flat land (I checked them against the heights map only).
