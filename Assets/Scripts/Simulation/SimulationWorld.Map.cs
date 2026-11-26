using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>What kind of place a settlement is (ticket 136): how wide a reveal finding it gives.</summary>
    public enum PlaceKind : byte
    {
        Village,
        Town,
        Castle,
    }

    /// <summary>A settlement on the map (ticket 136): found when a hunter first comes within its edge.</summary>
    public sealed class PlaceSite
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public PlaceKind Kind { get; set; }
        public Vec3 Position { get; set; }

        /// <summary>The region the town stands in (ticket 91); null takes the region of the nearest gate site.</summary>
        public string Region { get; set; }

        /// <summary>The settlement's own radius: a place is found when a hunter comes within it.</summary>
        public float Radius { get; set; }
    }

    /// <summary>
    /// The revealed map (ticket 136): the host's world keeps a grid of revealed cells and the places found. Walking uncovers the ground round each
    /// hunter, and finding a place uncovers a wider circle. At the start the guild town and each gate the guild already knows are uncovered. Guests
    /// see the host's map through snapshots (a snapshot is a delta against the last, so a map that has not changed costs next to nothing).
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private const int RevealEveryTicks = 6;

        private byte[] _revealed;
        private int _cellsX, _cellsZ;
        private readonly SortedSet<string> _foundPlaces = new SortedSet<string>(StringComparer.Ordinal);
        private bool _mapStarted;

        /// <summary>
        /// Goes up whenever the fog changes (a cell uncovered, a saved or sent map put in). Not world state, and not in snapshots: the
        /// host compares it to what it last sent each client, so the fog travels only when it has changed (ticket 148).
        /// </summary>
        public int MapFogVersion { get; private set; }

        private bool HasMap => _config.Overworld != null && _config.Overworld.MapWidth > 0f && _config.Overworld.MapDepth > 0f;

        private void EnsureMap()
        {
            if (_revealed != null || !HasMap) return;
            var cell = Math.Max(1f, _config.Overworld.RevealCellSize);
            _cellsX = Math.Max(1, (int)Math.Ceiling(_config.Overworld.MapWidth / cell));
            _cellsZ = Math.Max(1, (int)Math.Ceiling(_config.Overworld.MapDepth / cell));
            _revealed = new byte[(_cellsX * _cellsZ + 7) / 8];
        }

        /// <summary>The grid's size in cells (0 by 0 with no map).</summary>
        public (int x, int z) MapCells
        {
            get
            {
                EnsureMap();
                return (_cellsX, _cellsZ);
            }
        }

        /// <summary>The revealed cells, one bit each, row by row from the map's south-west corner: for the map screen and the save.</summary>
        public byte[] RevealedBits()
        {
            EnsureMap();
            return _revealed == null ? Array.Empty<byte>() : (byte[])_revealed.Clone();
        }

        /// <summary>Places the host's world has found, by id.</summary>
        public IReadOnlyCollection<string> FoundPlaces => _foundPlaces;

        /// <summary>Whether the cell at the world point has been revealed.</summary>
        public bool IsRevealed(float x, float z)
        {
            EnsureMap();
            if (_revealed == null) return false;
            return TryCell(x, z, out var cx, out var cz) && GetBit(cz * _cellsX + cx);
        }

        /// <summary>How many cells are revealed.</summary>
        public int RevealedCellCount
        {
            get
            {
                EnsureMap();
                if (_revealed == null) return 0;
                var n = 0;
                for (var i = 0; i < _cellsX * _cellsZ; i++) if (GetBit(i)) n++;
                return n;
            }
        }

        /// <summary>Host only: the map the host's world saved. A missing or mismatched one leaves only the start revealed.</summary>
        public void SetMap(byte[] bits, IEnumerable<string> foundPlaces)
        {
            EnsureMap();
            if (_revealed == null) return;
            if (bits != null && bits.Length == _revealed.Length) Array.Copy(bits, _revealed, bits.Length);
            MapFogVersion++;
            _foundPlaces.Clear();
            foreach (var id in foundPlaces ?? Enumerable.Empty<string>()) if (id != null) _foundPlaces.Add(id);
        }

        private bool TryCell(float x, float z, out int cx, out int cz)
        {
            var o = _config.Overworld;
            var cell = Math.Max(1f, o.RevealCellSize);
            cx = (int)Math.Floor((x - o.MapOriginX) / cell);
            cz = (int)Math.Floor((z - o.MapOriginZ) / cell);
            return cx >= 0 && cz >= 0 && cx < _cellsX && cz < _cellsZ;
        }

        private bool GetBit(int index) => (_revealed[index >> 3] & (1 << (index & 7))) != 0;

        /// <summary>Uncovers every cell whose centre is within <paramref name="radius"/> of the point. Returns whether anything new showed.</summary>
        private bool Reveal(float x, float z, float radius)
        {
            EnsureMap();
            if (_revealed == null || radius <= 0f) return false;
            var o = _config.Overworld;
            var cell = Math.Max(1f, o.RevealCellSize);
            var changed = false;
            var minX = (int)Math.Floor((x - radius - o.MapOriginX) / cell);
            var maxX = (int)Math.Floor((x + radius - o.MapOriginX) / cell);
            var minZ = (int)Math.Floor((z - radius - o.MapOriginZ) / cell);
            var maxZ = (int)Math.Floor((z + radius - o.MapOriginZ) / cell);
            var r2 = radius * radius;
            for (var cz = Math.Max(0, minZ); cz <= Math.Min(_cellsZ - 1, maxZ); cz++)
            for (var cx = Math.Max(0, minX); cx <= Math.Min(_cellsX - 1, maxX); cx++)
            {
                var px = o.MapOriginX + (cx + 0.5f) * cell - x;
                var pz = o.MapOriginZ + (cz + 0.5f) * cell - z;
                if (px * px + pz * pz > r2) continue;
                var index = cz * _cellsX + cx;
                if (GetBit(index)) continue;
                _revealed[index >> 3] |= (byte)(1 << (index & 7));
                changed = true;
            }
            if (changed) MapFogVersion++;
            return changed;
        }

        private float RevealRadiusOf(PlaceKind kind)
        {
            var o = _config.Overworld;
            return kind == PlaceKind.Castle ? o.CastleReveal : kind == PlaceKind.Town ? o.TownReveal : o.VillageReveal;
        }

        /// <summary>Each few ticks: the ground round each hunter in the overworld, the places they have come to, and the start of the world.</summary>
        private void UpdateMap(int tick)
        {
            if (!HasMap) return;
            EnsureMap();
            var o = _config.Overworld;
            if (!_mapStarted)
            {
                _mapStarted = true;
                if (_config.Hub != null) Reveal(_config.Hub.Centre.X, _config.Hub.Centre.Z, o.GuildTownReveal);
                foreach (var site in o.Gates)
                    if (site != null && (site.KnownFromStart || IsGateFound(site.GateId))) Reveal(site.Entrance.X, site.Entrance.Z, o.KnownGateReveal);
            }
            if (tick % RevealEveryTicks != 0 || !InOverworld) return;
            foreach (var player in _players)
            {
                if (player.Away || !player.IsAlive) continue;
                Reveal(player.Position.X, player.Position.Z, o.WalkReveal);
                foreach (var place in o.Places)
                {
                    if (place == null || _foundPlaces.Contains(place.Id)) continue;
                    if (Flat(player.Position - place.Position).Length > place.Radius) continue;
                    _foundPlaces.Add(place.Id);
                    Reveal(place.Position.X, place.Position.Z, RevealRadiusOf(place.Kind));
                }
            }
        }

        // --- Snapshots ----------------------------------------------------------------------------

        /// <param name="withFog">False leaves the fog's bits out (a length of 0): the world that restores it keeps its own (ticket 148).</param>
        private void WriteMap(System.IO.BinaryWriter w, bool withFog)
        {
            EnsureMap();
            w.Write(_cellsX);
            w.Write(_cellsZ);
            w.Write(_mapStarted);
            w.Write(_foundPlaces.Count);
            foreach (var id in _foundPlaces) w.Write(id);
            var bits = withFog ? _revealed : null;
            w.Write(bits?.Length ?? 0);
            if (bits != null) w.Write(bits);
        }

        private sealed class ParsedMap
        {
            public int CellsX, CellsZ;
            public bool Started;
            public readonly List<string> Found = new List<string>();
            public byte[] Bits;
        }

        private ParsedMap ReadMap(System.IO.BinaryReader r)
        {
            var map = new ParsedMap { CellsX = r.ReadInt32(), CellsZ = r.ReadInt32(), Started = r.ReadBoolean() };
            for (int i = 0, n = ReadCount(r); i < n; i++) map.Found.Add(r.ReadString());
            var length = r.ReadInt32();
            if (length < 0 || length > 1 << 24) throw new FormatException("Impossible map size.");
            map.Bits = r.ReadBytes(length);
            if (map.Bits.Length != length) throw new FormatException("The map is cut short.");
            return map;
        }

        private void ApplyMap(ParsedMap map)
        {
            EnsureMap();
            _mapStarted = map.Started;
            if (_revealed == null) return;
            if (map.Bits.Length == _revealed.Length)
            {
                Array.Copy(map.Bits, _revealed, map.Bits.Length);
                MapFogVersion++;
            }
            else if (map.Bits.Length != 0) return; // another map: keep this world's own
            // (no bits: the fog was left out of this snapshot, so this world keeps its own; the places found still come)
            _foundPlaces.Clear();
            foreach (var id in map.Found) _foundPlaces.Add(id);
        }
    }
}
