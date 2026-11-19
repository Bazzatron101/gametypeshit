# 126: Bake and stream the Sicily map

**What to build:** Bake the continent from Sicily's maps and check streaming still holds at the bigger size. ADR 0028 (about 21 × 16 km against about 10.5 × 7.5 km today).

**Blocked by:** 122: Sicily's heights and water

**Status:** ready-for-agent

- [ ] The baked files go into Git LFS before the full bake (ADR 0020's note)
- [ ] Tiles that are all deep sea are not baked; the coarse map still covers the whole box, and ground off the baked tiles is deep water
- [ ] The full map bakes; `docs/measurements/overworld-streaming.md` is updated with the tile count, size on disk and load times
- [ ] Float precision is checked at the box's corners (about 13 km from the origin): players, mounts and prediction stay smooth
- [ ] The streaming radius still keeps ahead of a mount at 16 m/s
- [ ] The spread-out stress test (ticket 44) runs on the new map with players at its far ends
- [ ] The old drawn map's images are removed from `docs/maps` (kept in history)

## Notes

- Expected: about 2,000 land and shore tiles of 250 m, roughly 650 MB on disk.
- Towns, roads and gates are placed by tickets 123 and 124; until then the bake can run with today's sites moved to rough spots, or with none.
