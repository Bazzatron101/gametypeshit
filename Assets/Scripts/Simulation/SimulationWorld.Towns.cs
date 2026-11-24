using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// How towns develop (ticket 91). Every number is a configuration value. A town earns development points when a gate in its region is cleared for
    /// the first time and when the story moves on; a bounty claimed at its guild will add its own through <see cref="SimulationWorld.AddTownDevelopment"/>.
    /// Each level needs a set number of points. Development only grows.
    /// </summary>
    public sealed class TownDevelopmentDefinition
    {
        /// <summary>Levels above a town's generated look: an ordinary town has 2, a castle in a dangerous area up to 4.</summary>
        public int OrdinaryLevels { get; set; } = 2;
        public int DangerousCastleLevels { get; set; } = 4;

        /// <summary>A castle whose starting war damage is at least this many percent counts as being in a dangerous area.</summary>
        public int DangerousDamagePercent { get; set; } = 50;

        /// <summary>Points a gate's first clear gives every town in the gate's region, and each new story scene gives every town.</summary>
        public int PointsPerClear { get; set; } = 2;
        public int PointsPerStoryScene { get; set; } = 1;

        /// <summary>Total points needed for level 1, 2, 3 and 4.</summary>
        public int[] PointsForLevel { get; set; } = { 4, 10, 18, 28 };

        /// <summary>The war damage, in percent, of a town at the south-east corner of the map; it lessens in a straight line to nothing at the north-west corner, where the game starts.</summary>
        public int MaxWarDamagePercent { get; set; } = 80;
    }

    public sealed partial class SimulationWorld
    {
        private readonly SortedDictionary<string, int> _townPoints = new SortedDictionary<string, int>(StringComparer.Ordinal);

        private TownDevelopmentDefinition TownRules => _config.Overworld?.TownDevelopment ?? new TownDevelopmentDefinition();

        /// <summary>Every town's development points, by place id (towns with none are not listed): what the host's world saves.</summary>
        public IReadOnlyDictionary<string, int> TownDevelopment => _townPoints;

        /// <summary>Host only: the host's world's town development (from its save), replacing any here. An older world has none: every town starts at its first level.</summary>
        public void SetTownDevelopment(IEnumerable<KeyValuePair<string, int>> points)
        {
            _townPoints.Clear();
            foreach (var pair in points ?? Enumerable.Empty<KeyValuePair<string, int>>())
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0) _townPoints[pair.Key] = pair.Value;
        }

        /// <summary>The region a town stands in: the one it names, else the region of the nearest gate site.</summary>
        public string TownRegion(PlaceSite place)
        {
            if (!string.IsNullOrEmpty(place.Region)) return place.Region;
            var overworld = _config.Overworld;
            GateSite best = null;
            var bestDistance = float.MaxValue;
            foreach (var site in overworld?.Gates ?? new List<GateSite>())
            {
                if (site == null) continue;
                var d = Flat(site.Entrance - place.Position).Length;
                if (d < bestDistance) { bestDistance = d; best = site; }
            }
            return best?.Region;
        }

        /// <summary>Where a town stands on the war's line, 0 at the north-west corner of the map to 1 at the south-east (east is +X, north is +Z).</summary>
        private float WarLine(PlaceSite place)
        {
            var o = _config.Overworld;
            if (o == null || o.MapWidth <= 0f || o.MapDepth <= 0f) return 0f;
            var east = Math.Clamp((place.Position.X - o.MapOriginX) / o.MapWidth, 0f, 1f);
            var south = 1f - Math.Clamp((place.Position.Z - o.MapOriginZ) / o.MapDepth, 0f, 1f);
            return (east + south) / 2f;
        }

        /// <summary>The war damage a town starts with, in percent: the gradient, worst in the south-east.</summary>
        public int TownStartDamagePercent(PlaceSite place) => (int)Math.Round(WarLine(place) * TownRules.MaxWarDamagePercent, MidpointRounding.AwayFromZero);

        /// <summary>How many levels this town can reach: 2, or 4 for a castle in a dangerous area.</summary>
        public int TownMaxLevel(PlaceSite place)
        {
            var rules = TownRules;
            return place.Kind == PlaceKind.Castle && TownStartDamagePercent(place) >= rules.DangerousDamagePercent ? rules.DangerousCastleLevels : rules.OrdinaryLevels;
        }

        /// <summary>The development points a town has earned.</summary>
        public int TownPoints(string placeId) => _townPoints.TryGetValue(placeId ?? "", out var n) ? n : 0;

        /// <summary>A town's development level, 0 (its generated look) up to its maximum.</summary>
        public int TownLevel(string placeId)
        {
            var place = PlaceById(placeId);
            if (place == null) return 0;
            var rules = TownRules;
            var points = TownPoints(placeId);
            var level = 0;
            for (var i = 0; i < rules.PointsForLevel.Length; i++) if (points >= rules.PointsForLevel[i]) level = i + 1;
            return Math.Min(level, TownMaxLevel(place));
        }

        /// <summary>The war damage a town still shows, in percent: its start, restored step by step as it develops, gone at its top level.</summary>
        public int TownWarDamagePercent(string placeId)
        {
            var place = PlaceById(placeId);
            if (place == null) return 0;
            var max = Math.Max(1, TownMaxLevel(place));
            return TownStartDamagePercent(place) * (max - TownLevel(placeId)) / max;
        }

        /// <summary>
        /// Adds development to a town (host only): the way in for bounties claimed at its guild (ticket 36). Points never come off.
        /// </summary>
        public void AddTownDevelopment(string placeId, int points)
        {
            if (PlaceById(placeId) == null) throw new ArgumentException($"There is no place '{placeId}'.", nameof(placeId));
            if (points > 0) _townPoints[placeId] = (int)Math.Min(int.MaxValue, (long)TownPoints(placeId) + points);
        }

        /// <summary>Gives every town in a region points (a gate in it was cleared for the first time).</summary>
        private void DevelopRegion(string region, int points)
        {
            if (region == null || points <= 0) return;
            foreach (var place in _config.Overworld?.Places ?? new List<PlaceSite>())
                if (place != null && TownRegion(place) == region) AddTownDevelopment(place.Id, points);
        }

        /// <summary>Gives every town points (the story moved on).</summary>
        private void DevelopEverywhere(int points)
        {
            foreach (var place in _config.Overworld?.Places ?? new List<PlaceSite>())
                if (place != null) AddTownDevelopment(place.Id, points);
        }
    }
}
