# 0036: Ferries to the islands

**Status:** Accepted (2026-12-04). Builds on ADR 0028 (the map), ADR 0015 (joining a host) and ticket 125's decisions.

## Context

The Egadi and Aeolian islands are in the baked heights map but the sea is shallows-only for walking (ticket 36), so there has to be a way across.

## Decision

- A ferry is data (`FerryDefinition`, from a `FerryAsset`): two docks (the port on the main island, the harbour on the island), a radius, and an optional
  region that must be open before it sails (empty means always).
- Crossing is a ready check like the gate board's: `ActionKind.Ferry` at a dock marks the hunter as waiting (pressing again, or walking off the dock, takes the
  mark back). When every present, living, non-away hunter is waiting at the same dock, all of them are moved round the far dock and the marks clear. Anyone
  elsewhere holds the ferry; dropping out or going away releases it.
- The waiting marks are world state carried in snapshots (a guest sees who waits); the crossing is the `FerryCrossed` event.
- The Egadi ferry (Trapani to Favignana) is always open (the Greenmarch is the start). The Aeolian ferry (Milazzo to Lipari) opens with the `riftlands` region.
- Greybox: the docks are code-made props named `_AI`; E boards; the prompt says "not sailing yet" while closed.
- Joining a host on an island already places the joiner beside the host (ADR 0015), so nothing more is needed there.

## Consequences

More ferries are assets. Island towns and places worth the trip are not part of this ADR (they need the continent's found-places list and a rebuild).
