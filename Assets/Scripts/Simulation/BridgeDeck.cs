using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A bridge over water (developer playtest, 2026-11-17): a walkable deck along a line of points, each at
    /// its own height, <see cref="HalfWidth"/> each side. The ground under it is left as it is, so a river
    /// keeps flowing under the deck; on the deck, the ground's height is the deck's (where the deck is higher)
    /// and it can be walked. The ends ramp down to the banks.
    /// </summary>
    public sealed class BridgeDeck
    {
        private readonly Vec3[] _points;
        private readonly float _minX, _maxX, _minZ, _maxZ;

        public BridgeDeck(IReadOnlyList<Vec3> points, float halfWidth)
        {
            if (points == null || points.Count < 2) throw new ArgumentException("A bridge needs at least two points.", nameof(points));
            if (halfWidth <= 0f) throw new ArgumentOutOfRangeException(nameof(halfWidth));
            _points = new Vec3[points.Count];
            for (var i = 0; i < points.Count; i++) _points[i] = points[i];
            HalfWidth = halfWidth;
            _minX = _minZ = float.PositiveInfinity;
            _maxX = _maxZ = float.NegativeInfinity;
            foreach (var p in _points)
            {
                _minX = Math.Min(_minX, p.X - halfWidth); _maxX = Math.Max(_maxX, p.X + halfWidth);
                _minZ = Math.Min(_minZ, p.Z - halfWidth); _maxZ = Math.Max(_maxZ, p.Z + halfWidth);
            }
        }

        public IReadOnlyList<Vec3> Points => _points;
        public float HalfWidth { get; }

        /// <summary>The deck's height above (x, z), or null when (x, z) is not on the deck.</summary>
        public float? HeightAt(float x, float z) => HeightAt(x, z, null);

        /// <summary>
        /// The same, looking only at the segments listed (segment i runs from point i to point i + 1), in the order given; null for
        /// all of them. Gives the same answer as all of them whenever the list holds every segment that passes within
        /// <see cref="HalfWidth"/> of (x, z), in increasing order (ticket 148: <see cref="TiledGround"/> lists them per tile).
        /// </summary>
        public float? HeightAt(float x, float z, int[] segments)
        {
            if (x < _minX || x > _maxX || z < _minZ || z > _maxZ) return null;
            float? best = null;
            var bestDistance = HalfWidth;
            var count = segments?.Length ?? _points.Length - 1;
            for (var k = 0; k < count; k++)
            {
                var i = segments == null ? k : segments[k];
                var a = _points[i];
                var b = _points[i + 1];
                var abX = b.X - a.X;
                var abZ = b.Z - a.Z;
                var lengthSq = abX * abX + abZ * abZ;
                var t = lengthSq > 0f ? Math.Max(0f, Math.Min(1f, ((x - a.X) * abX + (z - a.Z) * abZ) / lengthSq)) : 0f;
                var dx = x - (a.X + abX * t);
                var dz = z - (a.Z + abZ * t);
                var distance = (float)Math.Sqrt(dx * dx + dz * dz);
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = a.Y + (b.Y - a.Y) * t;
            }
            return best;
        }

        /// <summary>The box round segment <paramref name="i"/> widened by <see cref="HalfWidth"/>: nothing outside it is on that segment's deck.</summary>
        public (float minX, float minZ, float maxX, float maxZ) SegmentBounds(int i)
        {
            var a = _points[i];
            var b = _points[i + 1];
            return (Math.Min(a.X, b.X) - HalfWidth, Math.Min(a.Z, b.Z) - HalfWidth, Math.Max(a.X, b.X) + HalfWidth, Math.Max(a.Z, b.Z) + HalfWidth);
        }
    }
}
