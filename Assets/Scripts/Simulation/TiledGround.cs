using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>A tile's place in a <see cref="TiledGround"/>: column from the west, row from the south.</summary>
    public readonly struct TileCoord : IEquatable<TileCoord>
    {
        public readonly int X, Z;

        public TileCoord(int x, int z) { X = x; Z = z; }

        public bool Equals(TileCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is TileCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Z);
        public override string ToString() => $"tile {X},{Z}";
    }

    /// <summary>
    /// The overworld's ground as square tiles that load and unload as players move (ticket 40, ADR 0020).
    /// A loaded tile answers for its square in full detail. Elsewhere on the map the ground is
    /// <see cref="GroundKind.Unloaded"/>: nobody steps onto it, and anyone on it waits. Heights there come
    /// from a coarse map of the whole world, which is always loaded. Off the map is blocked. Tiles are put
    /// in and taken out between ticks by whoever streams them; the simulation only reads.
    /// </summary>
    public sealed class TiledGround : IGround, IMapBounds
    {
        private readonly Dictionary<TileCoord, IGround> _tiles = new Dictionary<TileCoord, IGround>();
        private readonly IGround _coarse;

        /// <param name="coarse">The whole world's heights at low detail, for ground whose tile is not loaded; null for flat at 0.</param>
        public TiledGround(float originX, float originZ, float tileSize, int tilesX, int tilesZ, IGround coarse = null)
        {
            if (tileSize <= 0f) throw new ArgumentOutOfRangeException(nameof(tileSize));
            if (tilesX < 1 || tilesZ < 1) throw new ArgumentOutOfRangeException(nameof(tilesX), "The map needs at least one tile.");
            OriginX = originX;
            OriginZ = originZ;
            TileSize = tileSize;
            TilesX = tilesX;
            TilesZ = tilesZ;
            _coarse = coarse;
        }

        public float OriginX { get; }
        public float OriginZ { get; }
        public float TileSize { get; }
        public int TilesX { get; }
        public int TilesZ { get; }
        public float MaxX => OriginX + TilesX * TileSize;
        public float MaxZ => OriginZ + TilesZ * TileSize;

        /// <summary>
        /// Tiles that are all deep sea (ticket 126): never baked and never loaded. Ground on them is deep water, so nobody walks there
        /// and nothing waits for them; their heights come from the coarse map.
        /// </summary>
        public HashSet<TileCoord> DeepSea { get; set; } = new HashSet<TileCoord>();

        /// <summary>The tiles loaded now.</summary>
        public IReadOnlyCollection<TileCoord> Loaded => _tiles.Keys;

        /// <summary>On the map's tiles (ticket 90: where even a flyer stops).</summary>
        public bool IsOnMap(Vec3 p) => IsOnMap(TileAt(p));

        public bool IsOnMap(TileCoord tile) => tile.X >= 0 && tile.Z >= 0 && tile.X < TilesX && tile.Z < TilesZ;

        /// <summary>The tile holding <paramref name="p"/> (it may be off the map: check <see cref="IsOnMap"/>).</summary>
        public TileCoord TileAt(Vec3 p) => new TileCoord((int)Math.Floor((p.X - OriginX) / TileSize), (int)Math.Floor((p.Z - OriginZ) / TileSize));

        /// <summary>The south-west corner of <paramref name="tile"/>.</summary>
        public Vec3 CornerOf(TileCoord tile) => new Vec3(OriginX + tile.X * TileSize, 0f, OriginZ + tile.Z * TileSize);

        public bool IsLoaded(TileCoord tile) => _tiles.ContainsKey(tile);

        /// <summary>Puts a tile's ground in (replacing any). It answers for that tile's square only.</summary>
        public void SetTile(TileCoord tile, IGround ground)
        {
            if (!IsOnMap(tile)) throw new ArgumentOutOfRangeException(nameof(tile), $"{tile} is off the map.");
            _tiles[tile] = ground ?? throw new ArgumentNullException(nameof(ground));
        }

        public bool RemoveTile(TileCoord tile) => _tiles.Remove(tile);

        /// <summary>Bridges over the water (developer playtest, 2026-11-17): walkable decks above ground left as it is.</summary>
        public IReadOnlyList<BridgeDeck> Bridges
        {
            get => _bridges;
            set
            {
                _bridges = value ?? Array.Empty<BridgeDeck>();
                // Per tile, each bridge (in order) with the segments (in order) whose deck can reach that tile, so a lookup looks at those
                // alone: every lookup used to look at every bridge's every segment near any bridge (ticket 148; ticket 126 for deep sea).
                var pieces = new Dictionary<TileCoord, List<DeckPiece>>();
                foreach (var bridge in _bridges)
                {
                    var byTile = new Dictionary<TileCoord, List<int>>();
                    for (var i = 0; i + 1 < bridge.Points.Count; i++)
                    {
                        var (minX, minZ, maxX, maxZ) = bridge.SegmentBounds(i);
                        var low = TileAt(new Vec3(minX, 0f, minZ));
                        var high = TileAt(new Vec3(maxX, 0f, maxZ));
                        for (var tz = low.Z; tz <= high.Z; tz++)
                        for (var tx = low.X; tx <= high.X; tx++)
                        {
                            var tile = new TileCoord(tx, tz);
                            if (!byTile.TryGetValue(tile, out var segments)) byTile[tile] = segments = new List<int>();
                            segments.Add(i);
                        }
                    }
                    foreach (var pair in byTile)
                    {
                        if (!pieces.TryGetValue(pair.Key, out var list)) pieces[pair.Key] = list = new List<DeckPiece>();
                        list.Add(new DeckPiece(bridge, pair.Value.ToArray()));
                    }
                }
                _deckPieces.Clear();
                foreach (var pair in pieces) _deckPieces[pair.Key] = pair.Value.ToArray();
            }
        }

        /// <summary>One bridge's segments that can reach one tile.</summary>
        private readonly struct DeckPiece
        {
            public readonly BridgeDeck Bridge;
            public readonly int[] Segments;
            public DeckPiece(BridgeDeck bridge, int[] segments) { Bridge = bridge; Segments = segments; }
        }

        private IReadOnlyList<BridgeDeck> _bridges = Array.Empty<BridgeDeck>();
        private readonly Dictionary<TileCoord, DeckPiece[]> _deckPieces = new Dictionary<TileCoord, DeckPiece[]>();

        /// <summary>The tiles some bridge's deck may reach: where a lookup has to look at the bridges.</summary>
        public IReadOnlyCollection<TileCoord> DeckTiles => _deckPieces.Keys;

        public float HeightAt(Vec3 p)
        {
            var h = _tiles.TryGetValue(Clamp(TileAt(p)), out var tile) ? tile.HeightAt(p) : _coarse?.HeightAt(p) ?? 0f;
            var deck = DeckAt(p);
            return deck.HasValue && deck.Value > h ? deck.Value : h;
        }

        public GroundKind KindAt(Vec3 p)
        {
            var at = TileAt(p);
            if (!IsOnMap(at)) return GroundKind.Blocked;
            if (!_tiles.TryGetValue(at, out var tile))
            {
                if (!DeepSea.Contains(at)) return GroundKind.Unloaded;
                return DeckAt(p).HasValue ? GroundKind.Walkable : GroundKind.Water; // deep water, but a bridge's deck over it is walked on
            }
            var kind = tile.KindAt(p);
            return kind != GroundKind.Walkable && DeckAt(p).HasValue ? GroundKind.Walkable : kind; // a deck is walked on, whatever is under it
        }

        /// <summary>The highest deck above <paramref name="p"/>, or null where there is none.</summary>
        public float? DeckAt(Vec3 p)
        {
            if (!_deckPieces.TryGetValue(TileAt(p), out var pieces)) return null; // no deck reaches this tile: most ground
            float? best = null;
            foreach (var piece in pieces)
            {
                var h = piece.Bridge.HeightAt(p.X, p.Z, piece.Segments);
                if (h.HasValue && (!best.HasValue || h.Value > best.Value)) best = h;
            }
            return best;
        }

        public Vec3 Confine(Vec3 from, Vec3 to) => GroundExtensions.Slide(this, from, to);

        public float ReachAlong(Vec3 origin, Vec3 direction, float range) => GroundExtensions.StepAlong(this, origin, direction, range, 0.1f);

        /// <summary>
        /// The tiles that should be loaded for someone at each of <paramref name="centres"/>: every tile on the map
        /// whose square comes within <paramref name="radius"/> of any of them.
        /// </summary>
        public HashSet<TileCoord> TilesWithin(IEnumerable<Vec3> centres, float radius)
        {
            var wanted = new HashSet<TileCoord>();
            foreach (var c in centres)
            {
                var min = TileAt(new Vec3(c.X - radius, 0f, c.Z - radius));
                var max = TileAt(new Vec3(c.X + radius, 0f, c.Z + radius));
                for (var z = Math.Max(0, min.Z); z <= Math.Min(TilesZ - 1, max.Z); z++)
                for (var x = Math.Max(0, min.X); x <= Math.Min(TilesX - 1, max.X); x++)
                {
                    var tile = new TileCoord(x, z);
                    if (DistanceToTile(c, tile) <= radius && !DeepSea.Contains(tile)) wanted.Add(tile);
                }
            }
            return wanted;
        }

        /// <summary>How far <paramref name="p"/> is from <paramref name="tile"/>'s square, on the floor (0 inside it).</summary>
        public float DistanceToTile(Vec3 p, TileCoord tile)
        {
            var corner = CornerOf(tile);
            var dx = Math.Max(Math.Max(corner.X - p.X, 0f), p.X - (corner.X + TileSize));
            var dz = Math.Max(Math.Max(corner.Z - p.Z, 0f), p.Z - (corner.Z + TileSize));
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The nearest tile on the map, for heights at the very edge.</summary>
        private TileCoord Clamp(TileCoord tile) => new TileCoord(Math.Min(Math.Max(tile.X, 0), TilesX - 1), Math.Min(Math.Max(tile.Z, 0), TilesZ - 1));
    }
}
