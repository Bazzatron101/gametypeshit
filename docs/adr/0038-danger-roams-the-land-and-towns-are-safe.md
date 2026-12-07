# 0038: Danger roams the land, and towns are safe

**Status:** Accepted (2026-12-07). Supersedes ADR 0015's rule that the overworld's only monsters are gate leaks.

## Context

ADR 0015 made the overworld walkable and put its danger at the gates: each gate leaks a few of its own monsters round its
entrance, leashed to it, gone once the gate is cleared. Away from the gates the land had no enemies, and no life of any
kind. Ticket 171 asked for a living overworld: townsfolk in the settlements, more enemies out in the land, and wild animals.
The developer chose both bigger leaks and roaming packs not tied to any gate.

## Decision

- **Leaks stay, and grow.** Five monsters a gate (was three), out to 16 m from the entrance (was 10), chasing within 45 m
  (was 30). Seven more hidden gates sit on gate spots that had none, one or more in every region.
- **Roaming packs.** Each region keeps a few small packs of its own monsters (the kinds its gates place, so they match its
  rank) roaming from sites on a grid over the land, away from settlements and gates. A pack roams round its site, chases
  only near it, and when killed comes back after a wait at another site of the same region.
- **Wild animals are enemies that never fight.** They are simulation enemies with an animal definition: hit and killed like
  any enemy, they graze near their herd's site, run from a hunter who comes close, never attack, and drop from their own
  small list (cooking ingredients). A killed one is replaced after a wait, as a leak is.
- **Towns are safe.** No leak, pack or animal spawns or steps inside a settlement's reach, and nothing out in the land
  chases a hunter who is inside one.
- **All of it is the host's** (ADR 0004): townsfolk, packs and animals exist only while their ground is loaded (ticket 40),
  travel to guests in snapshots, and a guest's world never makes or removes any itself.
- Every count, radius, wait and leash is configuration on the overworld asset.

## Consequences

- The land is dangerous everywhere outside the towns; the region's rank still decides how dangerous.
- Bots and summons treat packs as ordinary enemies. Bot teammates leave wild animals alone; a summon or a pet that targets
  "the nearest enemy" may still go for a sheep, which is accepted for now.
- Snapshots carry each enemy's animal (by id), each pack slot's state and the townsfolk, so they grow a little in towns.
