using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HunterSystem.Game;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Where things are on the continent (tickets 36, 45, 123 and 124): the towns, castles, gate spots and roads of Sicily, in world metres
    /// (x east, z north, from the map's centre, ADR 0015 and 0028). The sites are real places, in <c>SicilySites.json</c> by latitude and
    /// longitude; <c>scripts/make-sicily-roads.py</c> puts each on the nearest suitable ground and lays the roads between towns over the heights,
    /// into <c>SicilyRoads.json</c>. Change a place in the first, run the script and rebuild the continent to move it.
    /// </summary>
    public static class ContinentLayout
    {
        public const string SitesPath = "Assets/Editor/Overworld/SicilySites.json";
        public const string RoadsPath = "Assets/Editor/Overworld/SicilyRoads.json";

        public readonly struct Place
        {
            public readonly string Name;
            /// <summary>World X/Z in metres.</summary>
            public readonly Vector2 Position;
            public readonly bool Castle;
            /// <summary>What the place lives by (ticket 85); Auto works it out from the land round it at bake time.</summary>
            public readonly SettlementTrade Trade;
            /// <summary>What the place was called on the drawn map (ticket 36), for the notes.</summary>
            public readonly string Was;
            public Place(string name, Vector2 position, bool castle = false, SettlementTrade trade = SettlementTrade.Auto, string was = null)
            {
                Name = name; Position = position; Castle = castle; Trade = trade; Was = was;
            }
        }

        public readonly struct GateSpot
        {
            public readonly string Name;
            public readonly Vector2 Position;
            public readonly string Region;
            public readonly bool Known;
            /// <summary>The gate asset's id when the gate is in the game; null for a spot only.</summary>
            public readonly string GateId;
            /// <summary>What the gate board calls the gate (the real place and what it is, ticket 124); its id stays the same.</summary>
            public readonly string GateName;
            public readonly string Was;
            public GateSpot(string name, Vector2 position, string region, bool known, string gateId = null, string gateName = null, string was = null)
            {
                Name = name; Position = position; Region = region; Known = known; GateId = gateId; GateName = gateName; Was = was;
            }
        }

        public readonly struct Road
        {
            public readonly string Name;
            /// <summary>The road's points, world X/Z in metres, from its first town to its last.</summary>
            public readonly Vector2[] Points;
            public Road(string name, Vector2[] points) { Name = name; Points = points; }
        }

        // --- The files ---------------------------------------------------------------------------------

        [Serializable] private sealed class PlaceDto { public string name; public double lat, lon; public bool castle; public string was; }
        [Serializable] private sealed class GateDto { public string name; public double lat, lon; public string region; public bool known; public string gateId, gateName, was; }
        [Serializable] private sealed class SitesFile { public PlaceDto guildTown; public PlaceDto[] places; public GateDto[] gates; }
        [Serializable] private sealed class SiteDto { public string name; public float x, z, movedMetres; }
        [Serializable] private sealed class PointDto { public float x, z; }
        [Serializable] private sealed class RoadDto { public string name; public PointDto[] points; public int lengthMetres; }
        [Serializable] private sealed class RoadsFile { public SiteDto[] sites; public RoadDto[] roads; }

        private static string Read(string path)
        {
            var full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
            if (!File.Exists(full)) throw new FileNotFoundException($"{path} is missing: run python scripts/make-sicily-roads.py", full);
            return File.ReadAllText(full);
        }

        private static readonly SitesFile Sites = JsonUtility.FromJson<SitesFile>(Read(SitesPath));
        private static readonly RoadsFile Laid = JsonUtility.FromJson<RoadsFile>(Read(RoadsPath));

        private static Vector2 Where(string name)
        {
            var site = Laid.sites.FirstOrDefault(s => s.name == name);
            if (site == null) throw new InvalidOperationException($"{name} has no position in {RoadsPath}: run python scripts/make-sicily-roads.py");
            return new Vector2(site.x, site.z);
        }

        /// <summary>The guild town: the hub, on the west coast (Trapani).</summary>
        public static readonly Place GuildTown = new Place(Sites.guildTown.name, Where(Sites.guildTown.name));

        public static readonly Place[] Settlements = Sites.places.Select(p => new Place(p.name, Where(p.name), p.castle, SettlementTrade.Auto, p.was)).ToArray();

        public static readonly GateSpot[] Gates = Sites.gates.Select(g =>
            new GateSpot(g.name, Where(g.name), g.region, g.known, string.IsNullOrEmpty(g.gateId) ? null : g.gateId, string.IsNullOrEmpty(g.gateName) ? null : g.gateName, g.was)).ToArray();

        public static readonly Road[] Roads = Laid.roads.Select(r => new Road(r.name, r.points.Select(p => new Vector2(p.x, p.z)).ToArray())).ToArray();

        /// <summary>The way a crossing is measured: the guild town (Trapani) to Taormina on the east coast.</summary>
        public static readonly string[] CrossingRoads = { "Greenmarch road", "Main road" };

        /// <summary>How far each site was moved off its real place to stand on ground that can be built on, in metres (for the log and the ticket's comment).</summary>
        public static IEnumerable<(string name, float metres)> MovedSites() => Laid.sites.Where(s => s.movedMetres > 200f).Select(s => (s.name, s.movedMetres));

        /// <summary>The region a point is in (ticket 84): that of the nearest gate spot.</summary>
        public static string RegionNear(Vector2 position)
        {
            var best = "greenmarch";
            var distance = float.MaxValue;
            foreach (var gate in Gates)
            {
                var d = (gate.Position - position).sqrMagnitude;
                if (d < distance && !string.IsNullOrEmpty(gate.Region)) { distance = d; best = gate.Region; }
            }
            return best;
        }

        /// <summary>The crossing's way through the roads, in world X/Z, in order.</summary>
        public static List<Vector2> CrossingPath()
        {
            var path = new List<Vector2>();
            foreach (var name in CrossingRoads)
            {
                var points = Roads.First(r => r.Name == name).Points.ToList();
                if (path.Count > 0 && Vector2.Distance(path[path.Count - 1], points[0]) < 60f) points.RemoveAt(0); // roads that meet at a town end 16 m from its middle
                path.AddRange(points);
            }
            return path;
        }
    }
}
