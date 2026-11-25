using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Where things are on the continent (tickets 36 and 45), traced from docs/maps/overworld-reference.webp:
    /// towns and castles, gate spots, and roads, in pixels on the 909 × 673 drawing. A first pass by the
    /// agent; names without one in ticket 36 are placeholders, and gate spots for gates not yet in the game
    /// are landmarks. Move a point here and rebuild the continent to change the map.
    /// </summary>
    public static class ContinentLayout
    {
        public const float DrawingWidth = 909f;
        public const float DrawingHeight = 673f;

        public readonly struct Place
        {
            public readonly string Name;
            public readonly Vector2 Pixel;
            public readonly bool Castle;
            /// <summary>What the place lives by (ticket 85); Auto works it out from the land round it at bake time.</summary>
            public readonly SettlementTrade Trade;
            public Place(string name, float x, float y, bool castle = false, SettlementTrade trade = SettlementTrade.Auto)
            {
                Name = name; Pixel = new Vector2(x, y); Castle = castle; Trade = trade;
            }
        }

        public readonly struct GateSpot
        {
            public readonly string Name;
            public readonly Vector2 Pixel;
            public readonly string Region;
            public readonly bool Known;
            /// <summary>The gate asset's id when the gate is in the game; null for a spot only.</summary>
            public readonly string GateId;
            public GateSpot(string name, float x, float y, string region, bool known, string gateId = null)
            {
                Name = name; Pixel = new Vector2(x, y); Region = region; Known = known; GateId = gateId;
            }
        }

        public readonly struct Road
        {
            public readonly string Name;
            public readonly Vector2[] Pixels;
            public Road(string name, params float[] xy)
            {
                Name = name;
                Pixels = Enumerable.Range(0, xy.Length / 2).Select(i => new Vector2(xy[2 * i], xy[2 * i + 1])).ToArray();
            }
        }

        /// <summary>The guild town: the hub, on the west island.</summary>
        public static readonly Place GuildTown = new Place("Guild town", 95f, 270f);

        public static readonly Place[] Settlements =
        {
            new Place("North-west castle (the best guild's seat)", 150f, 116f, castle: true),
            new Place("Westkeep", 270f, 357f, castle: true),
            new Place("Stiltmoor", 210f, 470f),
            new Place("Quarrygate", 495f, 215f, castle: true),
            new Place("Saltreach", 805f, 195f, castle: true),
            new Place("Ember crossing", 730f, 385f, castle: true),
            new Place("Southport", 525f, 490f),
            new Place("Farwatch", 760f, 505f, castle: true),
            new Place("Island port", 672f, 560f),
            new Place("West island village", 175f, 288f),
            new Place("Bay town", 247f, 232f),
            new Place("Greenmarch village", 302f, 292f),
            new Place("North road village", 385f, 115f),
            new Place("North-east town", 700f, 72f, castle: true),
            new Place("Midland town", 432f, 333f),
            new Place("Snowfoot village", 445f, 475f),
            new Place("Peninsula castle", 375f, 560f, castle: true),
        };

        /// <summary>The region a point on the drawing is in (ticket 84): that of the nearest gate spot.</summary>
        public static string RegionNear(Vector2 pixel)
        {
            var best = "greenmarch";
            var distance = float.MaxValue;
            foreach (var gate in Gates)
            {
                var d = (gate.Pixel - pixel).sqrMagnitude;
                if (d < distance && !string.IsNullOrEmpty(gate.Region)) { distance = d; best = gate.Region; }
            }
            return best;
        }

        public static readonly GateSpot[] Gates =
        {
            // Greenmarch
            new GateSpot("Mill cellar", 80f, 305f, "greenmarch", known: true, gateId: "goblin-warren"),
            new GateSpot("Barrow", 230f, 85f, "greenmarch", known: true),
            new GateSpot("Bridge gate", 108f, 222f, "greenmarch", known: false),
            new GateSpot("Thornwood hollow", 368f, 76f, "greenmarch", known: false, gateId: "thornwood-hollow"),
            // Fenward mire
            new GateSpot("Drowned chapel", 137f, 557f, "fenward", known: true),
            new GateSpot("Causeway gate", 270f, 417f, "fenward", known: false),
            // Brokenstone hills
            new GateSpot("Great quarry", 410f, 255f, "brokenstone", known: true),
            new GateSpot("Deep mine", 370f, 180f, "brokenstone", known: true),
            new GateSpot("Watchtower", 485f, 200f, "brokenstone", known: false),
            new GateSpot("Cairns", 365f, 445f, "brokenstone", known: false),
            // Ashen steppe
            new GateSpot("Stone ring", 700f, 230f, "ashen", known: true),
            new GateSpot("Battlefield", 575f, 210f, "ashen", known: true, gateId: "battlefield"),
            // Saltreach coast
            new GateSpot("Lighthouse", 800f, 92f, "saltreach", known: true),
            // Riftlands
            new GateSpot("Snow pass", 555f, 395f, "riftlands", known: true),
            new GateSpot("South gate", 485f, 525f, "riftlands", known: false),
            new GateSpot("The Rift", 775f, 490f, "riftlands", known: true),
            // The numbered drawing's other sites (docs/maps/overworld-gates-numbered.png), filled by the agent
            // from ticket 36's list of gates without a spot; the developer will change them as needed.
            new GateSpot("Class quest: north coast", 478f, 80f, "saltreach", known: true),        // site 3
            new GateSpot("Class quest: north-east coast", 655f, 112f, "saltreach", known: true),  // site 5
            new GateSpot("Old well", 242f, 192f, "greenmarch", known: false),                     // site 7, the spare: a farming gate
            new GateSpot("Wreck cove", 800f, 312f, "saltreach", known: false),                    // site 14
            new GateSpot("Herd grounds", 700f, 352f, "ashen", known: false),                      // site 15, moved off the snowy ridge
            new GateSpot("Peat camp", 160f, 365f, "fenward", known: false),                       // site 16
            new GateSpot("Riverbed gate", 435f, 410f, "brokenstone", known: false),               // site 18, by Quarry brook
            new GateSpot("Heron isle", 76f, 452f, "fenward", known: true),                        // site 21, the islet
            new GateSpot("Class quest: south island north", 330f, 517f, "saltreach", known: true), // site 23
            new GateSpot("Class quest: south island south", 295f, 605f, "saltreach", known: true), // site 26
        };

        public static readonly Road[] Roads =
        {
            new Road("West island road", 95, 270, 130, 285, 170, 287, 178, 272, 160, 257),
            new Road("West bridge", 160, 257, 112, 230),
            new Road("North-west road", 112, 230, 105, 207, 113, 184, 138, 160, 150, 125),
            new Road("North road", 150, 125, 195, 126, 250, 132, 300, 128, 345, 127, 400, 128, 445, 133, 505, 113, 560, 113, 600, 118, 635, 125, 675, 108, 700, 78),
            new Road("Greenmarch road", 250, 132, 245, 160, 262, 190, 247, 232, 255, 258, 285, 282, 302, 292, 298, 325, 285, 350, 270, 357),
            new Road("Main road", 270, 357, 320, 368, 370, 372, 405, 350, 432, 335, 465, 322, 485, 300, 510, 285, 532, 270, 548, 245, 575, 240, 605, 258, 640, 255, 690, 272, 725, 268, 760, 245, 790, 225, 805, 198),
            new Road("Quarrygate road", 445, 133, 470, 170, 495, 215),
            new Road("Mire road", 270, 357, 262, 385, 248, 415, 230, 442, 210, 470, 170, 470, 150, 463),
            new Road("Snowfoot road", 465, 322, 450, 350, 460, 400, 472, 425, 470, 450, 445, 475, 480, 505, 522, 490),
            new Road("Peninsula road", 522, 490, 515, 520, 520, 550, 500, 563, 440, 562, 375, 560, 345, 567),
            new Road("South bridge", 345, 567, 305, 552),
            new Road("South island road", 305, 552, 295, 600),
            new Road("East coast road", 725, 268, 735, 300, 760, 330, 790, 350),
            new Road("Ember road", 760, 330, 730, 385),
            new Road("Island road", 672, 560, 700, 540, 730, 520, 760, 505),
        };

        /// <summary>The way a crossing is measured: the guild town to Saltreach on the east coast.</summary>
        public static readonly string[] CrossingRoads = { "West island road", "West bridge", "North-west road", "North road", "Greenmarch road", "Main road" };

        /// <summary>World X/Z for a pixel on the drawing, for an area from <paramref name="areaMin"/> spanning <paramref name="areaSize"/> (north is up).</summary>
        public static Vector2 World(Vector2 pixel, Vector2 areaMin, Vector2 areaSize) =>
            new Vector2(areaMin.x + pixel.x / DrawingWidth * areaSize.x, areaMin.y + (1f - pixel.y / DrawingHeight) * areaSize.y);

        // --- Sites on Sicily (ticket 126) -------------------------------------------------------------

        /// <summary>How far inland a site must stand from the sea, and how steep the ground round it may be, in metres.</summary>
        public const float SiteMargin = 80f, SiteSlopeProbe = 40f, SiteMaxRise = 14f, SiteSearchReach = 9000f;

        /// <summary>The bare land of a source (the painted maps, no stamps), for placing sites: a square or a bridge must not be what holds a place above the sea.</summary>
        public static HeightSource BareLand(OverworldSourceAsset source) => new HeightSource
        {
            baseHeight = source.heights.baseHeight, noiseAmplitude = 0f,
            paintedHeights = source.heights.paintedHeights, paintedHeightScale = source.heights.paintedHeightScale, paintedWater = source.heights.paintedWater,
        };

        /// <summary>
        /// Where a town, castle or gate spot stands on the continent (ticket 126): its place on the drawing, mapped onto the map, and
        /// if that is in the sea, in a river or lake, too near the shore or on steep ground, the nearest ground that is not. Sicily is not the
        /// drawn island, so tickets 123 and 124 re-place the sites; this keeps today's inside the land until then. Roads are not moved.
        /// </summary>
        public static Vector2 Site(Vector2 pixel, OverworldSourceAsset source) => Site(pixel, source, BareLand(source));

        public static Vector2 Site(Vector2 pixel, OverworldSourceAsset source, HeightSource bare)
        {
            var world = World(pixel, source.origin, source.AreaSize);
            float Height(float x, float z) => bare.Sample(x, z, source.origin, source.AreaSize);
            bool Good(Vector2 p, bool flat)
            {
                var sea = source.rules.seaLevel;
                var h = Height(p.x, p.y);
                if (h < sea + 3f || bare.IsPaintedWater(p.x, p.y, source.origin, source.AreaSize)) return false;
                for (var k = 0; k < 8; k++)
                {
                    var a = k * Mathf.PI / 4f;
                    var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * SiteMargin;
                    if (Height(q.x, q.y) < sea + 1.5f || bare.IsPaintedWater(q.x, q.y, source.origin, source.AreaSize)) return false; // too near the shore
                }
                if (!flat) return true;
                var rise = Mathf.Max(Mathf.Abs(Height(p.x + SiteSlopeProbe, p.y) - Height(p.x - SiteSlopeProbe, p.y)), Mathf.Abs(Height(p.x, p.y + SiteSlopeProbe) - Height(p.x, p.y - SiteSlopeProbe)));
                return rise <= SiteMaxRise;
            }
            foreach (var flat in new[] { true, false })
            for (var r = 0f; r <= SiteSearchReach; r += 20f)
            {
                var count = r == 0f ? 1 : Mathf.CeilToInt(2f * Mathf.PI * r / 20f);
                for (var k = 0; k < count; k++)
                {
                    var a = k * 2f * Mathf.PI / count;
                    var p = world + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (Good(p, flat)) return p;
                }
            }
            return world;
        }

        /// <summary>Every site that had to move off its place on the drawing, and how far, in metres (for the log and the ticket's comment).</summary>
        public static List<(string name, float metres)> MovedSites(OverworldSourceAsset source)
        {
            var bare = BareLand(source);
            var moved = new List<(string, float)>();
            foreach (var (name, pixel) in new[] { (GuildTown.Name, GuildTown.Pixel) }.Concat(Settlements.Select(p => (p.Name, p.Pixel))).Concat(Gates.Select(g => (g.Name, g.Pixel))))
            {
                var d = Vector2.Distance(World(pixel, source.origin, source.AreaSize), Site(pixel, source, bare));
                if (d > 0.5f) moved.Add((name, d));
            }
            return moved;
        }

        /// <summary>The crossing's way through the roads, in world X/Z, in order.</summary>
        public static List<Vector2> CrossingPath(Vector2 areaMin, Vector2 areaSize)
        {
            var path = new List<Vector2>();
            foreach (var name in CrossingRoads)
            {
                var road = Roads.First(r => r.Name == name);
                var points = road.Pixels.Select(p => World(p, areaMin, areaSize)).ToList();
                if (name == "Greenmarch road")
                {
                    // The north road is followed only as far as the Greenmarch road's start.
                    var join = points[0];
                    var cut = path.FindIndex(p => Vector2.Distance(p, join) < 1f);
                    if (cut >= 0) path.RemoveRange(cut + 1, path.Count - cut - 1);
                    points.RemoveAt(0);
                }
                else if (path.Count > 0 && Vector2.Distance(path[path.Count - 1], points[0]) < 1f) points.RemoveAt(0);
                path.AddRange(points);
            }
            return path;
        }
    }
}
