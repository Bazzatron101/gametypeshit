using System;
using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Buildings you walk into (ticket 172). Every building of a settlement is a shell with a door in its front (+Z) wall and an inside that is
    /// part of the overworld, so there is no loading. This works out, from a building alone, what the ground under it is (its walls, its door
    /// gap and its floor, the same on every machine since the bake writes it into the tiles) and what furniture its inside has, laid out by
    /// rules for its role like the town props (ticket 87): along the walls, never in the doorway or the way from the door to the counter.
    /// Each piece is a kind drawn instanced near the camera; the larger ones block the ground as props do.
    /// </summary>
    public static class Interiors
    {
        /// <summary>How far each side of a footprint's edge its wall blocks the ground, in metres. The band is 1.4 m across, wide enough that
        /// the ground's ~1 m cells always make an unbroken wall at any angle.</summary>
        public const float WallBand = 0.7f;

        /// <summary>Half the door gap's width, in metres, and how far the apron in front of it is levelled to the floor.</summary>
        public const float DoorHalfWidth = 1.0f;
        public const float ApronDepth = 3f;

        /// <summary>Half the clear way from the door to the back (and the counter), in metres.</summary>
        public const float AisleHalfWidth = 0.6f;

        /// <summary>The roles whose buildings you walk into: every building of a settlement (not props, fields, walls or towers).</summary>
        private static readonly HashSet<string> EnterableRoles = new HashSet<string>
        {
            "house", "inn", "shop", "smithy", "chapel", "hall", "market", "barn", "stables", "warehouse", "workshop", "granary",
            FarmFields.Farmhouse, FarmFields.Windmill, "sawmill", "woodyard", "smelter", "net-shed", "keep",
        };

        /// <summary>
        /// The businesses (ticket 172): each has a counter and a shopkeeper who sells. The trade buildings that make goods (a sawmill, a smelter,
        /// a net shed, a granary, a windmill) sell what they make. A market stall (a town prop) is a business too.
        /// </summary>
        private static readonly HashSet<string> BusinessRoles = new HashSet<string>
        {
            "shop", "market", "smithy", "inn", "chapel", "workshop", "sawmill", "woodyard", "smelter", "net-shed", "granary", FarmFields.Windmill, TownProps.Stall,
        };

        public static bool IsEnterable(string role) => role != null && EnterableRoles.Contains(role);
        public static bool IsBusiness(string role) => role != null && BusinessRoles.Contains(role);

        /// <summary>One piece of furniture, in the building's own frame: x to its right, z towards its door, metres from its middle.</summary>
        public readonly struct Piece
        {
            public readonly string Kind;
            public readonly Vector2 Local;
            /// <summary>Degrees about Y in the building's frame; 0 faces the door.</summary>
            public readonly float Yaw;
            public readonly Vector2 Size;
            public readonly bool Blocks;

            public Piece(string kind, Vector2 local, float yaw, Vector2 size, bool blocks)
            {
                Kind = kind; Local = local; Yaw = yaw; Size = size; Blocks = blocks;
            }
        }

        /// <summary>A building's inside: its furniture, and where its keeper and customers stand (a business), all in its own frame.</summary>
        public sealed class Plan
        {
            public readonly List<Piece> Pieces = new List<Piece>();

            /// <summary>The middle of the counter, behind which the keeper stands; and a spot in front of it for customers. Only for a business.</summary>
            public bool HasCounter;
            public Vector2 Counter;
            public Vector2 Keeper;
            public Vector2 Customer;

            /// <summary>A free spot inside, clear of the furniture: where townsfolk stand indoors.</summary>
            public Vector2 Inside;

            /// <summary>Half the inside's width and depth (between the walls' bands), in metres.</summary>
            public Vector2 HalfInside;
        }

        /// <summary>
        /// The inside of a building of <paramref name="role"/> and <paramref name="footprint"/>, for a place living by <paramref name="trade"/>,
        /// laid out the same way every time from <paramref name="seed"/> (the building's id). Pieces go along the walls, back first, clear of
        /// the doorway and of the way down the middle; a business's counter stands across the back third.
        /// </summary>
        public static Plan PlanFor(string role, SettlementTrade trade, Vector2 footprint, int seed)
        {
            var plan = new Plan();
            var hx = Mathf.Max(0.6f, footprint.x / 2f - WallBand);
            var hz = Mathf.Max(0.6f, footprint.y / 2f - WallBand);
            plan.HalfInside = new Vector2(hx, hz);
            plan.Inside = new Vector2(0f, hz * 0.35f);
            var placed = new List<Piece>();
            var rects = new List<Rect>();
            // The doorway and the way down the middle stay clear.
            var keepClear = new List<Rect> { new Rect(-DoorHalfWidth, hz - 1.3f, 2f * DoorHalfWidth, 1.4f), new Rect(-AisleHalfWidth, -hz, 2f * AisleHalfWidth, 2f * hz) };

            if (IsBusiness(role) && role != TownProps.Stall)
            {
                plan.HasCounter = true;
                var kind = role == "chapel" ? "altar" : role == "inn" ? "bar" : "counter";
                if (hz >= 2.6f && hx >= 2f)
                {
                    // The counter across the back, from a gap by the left wall (the keeper's way round it) towards the right; the keeper stands
                    // behind it, customers in front, and the way down the middle reaches it.
                    const float gap = 1.8f; // at least √2 cells wide at any angle, so the ground's cells always leave a way through
                    var minX = -hx + gap;
                    var maxX = Mathf.Min(hx, minX + 2.6f);
                    var counterZ = -hz + 1.9f;
                    var middle = (minX + maxX) / 2f;
                    plan.Counter = new Vector2(middle, counterZ);
                    plan.Keeper = new Vector2(middle, -hz + 0.85f);
                    plan.Customer = new Vector2(middle, counterZ + 0.95f);
                    var counter = new Piece(kind, plan.Counter, 0f, new Vector2(maxX - minX, 0.6f), true);
                    placed.Add(counter);
                    rects.Add(RectOf(counter, 0f));
                    keepClear.Add(new Rect(-hx, -hz, 2f * hx, counterZ - 0.3f + hz)); // behind the counter: the keeper's
                    keepClear.Add(new Rect(-hx, counterZ - 0.3f, gap, 1.8f)); // the gap round it, and in front of the gap
                    keepClear.Add(new Rect(-hx, counterZ + 0.3f, (middle + 0.9f) + hx, 1.2f)); // in front of the counter, from the gap to the customers
                }
                else
                {
                    // Too small for a counter: the keeper stands at the back, customers just in front.
                    plan.Keeper = new Vector2(0f, -hz + 0.95f); // a cell's width in from the wall, so its cell is never the wall's
                    plan.Customer = new Vector2(0f, Mathf.Min(hz - 1.4f, -hz + 2f));
                    plan.Counter = plan.Keeper;
                    keepClear.Add(new Rect(-0.9f, -hz, 1.8f, 2.6f));
                }
            }
            plan.Inside = FreeSpot(hx, hz, plan);

            var kit = Kit(role, trade);
            var random = (uint)seed;
            foreach (var (kind, size, blocks) in kit)
            {
                random = Mix(random);
                // Try the left and right walls (back to front), then the back wall's corners, starting on a side picked by the seed.
                var startRight = (random & 1u) == 1u;
                if (TryAlongWalls(kind, size, blocks, hx, hz, startRight, rects, keepClear, out var piece))
                {
                    placed.Add(piece);
                    rects.Add(RectOf(piece, 0.08f));
                }
            }
            plan.Pieces.AddRange(placed);
            return plan;
        }

        private static Vector2 FreeSpot(float hx, float hz, Plan plan) =>
            plan.HasCounter ? new Vector2(0f, Mathf.Min(hz - 1.4f, plan.Customer.y + 0.3f)) : new Vector2(0f, Mathf.Clamp(hz * 0.2f, -hz + 0.5f, hz - 1.4f));

        private static bool TryAlongWalls(string kind, Vector2 size, bool blocks, float hx, float hz, bool startRight, List<Rect> taken, List<Rect> keepClear, out Piece piece)
        {
            for (var pass = 0; pass < 2; pass++)
            {
                var right = (pass == 0) == startRight;
                var side = right ? 1f : -1f;
                // Against a side wall: its long side along the wall (turned to face the room).
                var along = Mathf.Max(size.x, size.y);
                var across = Mathf.Min(size.x, size.y);
                var x = side * (hx - across / 2f - 0.05f);
                for (var z = -hz + along / 2f + 0.05f; z + along / 2f <= hz - 0.05f; z += 0.35f)
                {
                    var candidate = new Piece(kind, new Vector2(x, z), right ? -90f : 90f, new Vector2(along, across), blocks);
                    if (Fits(candidate, hx, hz, taken, keepClear)) { piece = candidate; return true; }
                }
            }
            // Against the back wall, either side of the middle.
            for (var pass = 0; pass < 2; pass++)
            {
                var side = (pass == 0) == startRight ? 1f : -1f;
                var z = -hz + size.y / 2f + 0.05f;
                for (var x = side * (hx - size.x / 2f - 0.05f); Mathf.Abs(x) >= AisleHalfWidth + size.x / 2f - 0.01f; x -= side * 0.35f)
                {
                    var candidate = new Piece(kind, new Vector2(x, z), 0f, size, blocks);
                    if (Fits(candidate, hx, hz, taken, keepClear)) { piece = candidate; return true; }
                }
            }
            piece = default;
            return false;
        }

        private static bool Fits(Piece piece, float hx, float hz, List<Rect> taken, List<Rect> keepClear)
        {
            var rect = RectOf(piece, 0f);
            if (rect.xMin < -hx - 1e-3f || rect.xMax > hx + 1e-3f || rect.yMin < -hz - 1e-3f || rect.yMax > hz + 1e-3f) return false;
            foreach (var r in taken) if (r.Overlaps(rect)) return false;
            foreach (var r in keepClear) if (r.Overlaps(rect)) return false;
            return true;
        }

        /// <summary>A piece's rectangle in the building's frame (pieces are turned only by quarter turns), grown by <paramref name="grow"/>.</summary>
        public static Rect RectOf(Piece piece, float grow)
        {
            var turned = Mathf.Abs(Mathf.DeltaAngle(piece.Yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(piece.Yaw, -90f)) < 1f;
            var w = (turned ? piece.Size.y : piece.Size.x) + 2f * grow;
            var d = (turned ? piece.Size.x : piece.Size.y) + 2f * grow;
            return new Rect(piece.Local.x - w / 2f, piece.Local.y - d / 2f, w, d);
        }

        /// <summary>
        /// What each role's inside holds, largest first (so the big pieces get the room), with the trade's own things in homes (ticket 85):
        /// nets in a fishing town, ore and picks in a mining town, axes and logs in a lumber town, sacks in a farming one.
        /// </summary>
        public static List<(string kind, Vector2 size, bool blocks)> Kit(string role, SettlementTrade trade)
        {
            var kit = new List<(string, Vector2, bool)>();
            void Add(string kind, float w, float d, bool blocks) => kit.Add((kind, new Vector2(w, d), blocks));
            switch (role)
            {
                case "inn":
                    Add("table", 1.2f, 0.8f, true); Add("table", 1.2f, 0.8f, true); Add("bed", 0.9f, 1.9f, true); Add("barrel", 0.6f, 0.6f, true);
                    Add("barrel", 0.6f, 0.6f, true); Add("chair", 0.45f, 0.45f, false); Add("chair", 0.45f, 0.45f, false); Add("hearth", 1.2f, 0.6f, true);
                    break;
                case "smithy":
                    Add("forge", 1.4f, 1.1f, true); Add("anvil", 0.8f, 0.5f, true); Add("weapon-rack", 1.5f, 0.4f, true); Add("tool-rack", 1.2f, 0.35f, false); Add("barrel", 0.6f, 0.6f, true);
                    break;
                case "shop":
                case "market":
                    Add("shelf", 1.4f, 0.45f, true); Add("shelf", 1.4f, 0.45f, true); Add("goods", 0.8f, 0.8f, true); Add("crate", 0.7f, 0.7f, true); Add("sacks", 0.8f, 0.6f, false);
                    break;
                case "chapel":
                    Add("pew", 2f, 0.5f, true); Add("pew", 2f, 0.5f, true); Add("pew", 2f, 0.5f, true); Add("pew", 2f, 0.5f, true); Add("candles", 0.4f, 0.4f, false); Add("candles", 0.4f, 0.4f, false);
                    break;
                case "hall":
                case "keep":
                    Add("long-table", 3.2f, 0.9f, true); Add("long-table", 3.2f, 0.9f, true); Add("banner", 1.2f, 0.15f, false); Add("banner", 1.2f, 0.15f, false); Add("chair", 0.45f, 0.45f, false); Add("hearth", 1.4f, 0.6f, true);
                    break;
                case "barn":
                case "stables":
                    Add("hay", 1.2f, 0.9f, true); Add("hay", 1.2f, 0.9f, true); Add("stall", 2f, 0.15f, true); Add("stall", 2f, 0.15f, true); Add("tool-rack", 1.2f, 0.35f, false); Add("trough", 1.5f, 0.5f, true);
                    break;
                case "warehouse":
                case "granary":
                    Add("crate", 0.9f, 0.9f, true); Add("crate", 0.9f, 0.9f, true); Add("sacks", 1f, 0.7f, true); Add("sacks", 1f, 0.7f, true); Add("crate", 0.9f, 0.9f, true); Add("barrel", 0.6f, 0.6f, true);
                    break;
                case "workshop":
                    Add("workbench", 1.6f, 0.7f, true); Add("tool-rack", 1.2f, 0.35f, false); Add("crate", 0.7f, 0.7f, true); Add("shelf", 1.2f, 0.45f, true);
                    break;
                case "sawmill":
                case "woodyard":
                    Add("saw-bench", 2f, 0.8f, true); Add("logs", 1.6f, 0.8f, true); Add("logs", 1.6f, 0.8f, true); Add("axe-rack", 1f, 0.3f, false);
                    break;
                case "smelter":
                    Add("furnace", 1.4f, 1.2f, true); Add("ore", 0.9f, 0.7f, true); Add("ingots", 0.8f, 0.5f, true); Add("tool-rack", 1.2f, 0.35f, false);
                    break;
                case "net-shed":
                    Add("nets", 1.4f, 0.4f, false); Add("nets", 1.4f, 0.4f, false); Add("barrel", 0.6f, 0.6f, true); Add("fish-box", 0.9f, 0.6f, true);
                    break;
                case FarmFields.Windmill:
                    Add("millstone", 1.4f, 1.4f, true); Add("sacks", 1f, 0.7f, true); Add("sacks", 1f, 0.7f, true);
                    break;
                default: // a house or farmhouse
                    Add("bed", 0.9f, 1.9f, true); Add("table", 1.1f, 0.8f, true); Add("hearth", 1.2f, 0.6f, true); Add("shelf", 1f, 0.4f, true);
                    Add("chair", 0.45f, 0.45f, false); Add("chair", 0.45f, 0.45f, false);
                    switch (trade)
                    {
                        case SettlementTrade.Fishing: Add("nets", 1.2f, 0.35f, false); break;
                        case SettlementTrade.Mining: Add("ore", 0.7f, 0.5f, false); Add("picks", 0.8f, 0.3f, false); break;
                        case SettlementTrade.Lumber: Add("logs", 1.2f, 0.6f, false); Add("axe-rack", 0.8f, 0.3f, false); break;
                        default: Add("sacks", 0.8f, 0.6f, false); break;
                    }
                    break;
            }
            return kit;
        }

        /// <summary>Every kind of furniture any inside may hold, for the art and the content check.</summary>
        public static readonly string[] Kinds =
        {
            "counter", "bar", "altar", "table", "bed", "barrel", "chair", "hearth", "forge", "anvil", "weapon-rack", "tool-rack", "shelf", "goods", "crate", "sacks",
            "pew", "candles", "long-table", "banner", "hay", "stall", "trough", "workbench", "saw-bench", "logs", "axe-rack", "furnace", "ore", "ingots", "nets",
            "fish-box", "millstone", "picks",
        };

        // --- A building's ground ----------------------------------------------------------------------------

        /// <summary>What a spot of ground is, by a building (ticket 172).</summary>
        public enum Cell : byte { Outside = 0, Wall = 1, Door = 2, Floor = 3, Furniture = 4 }

        /// <summary>A point in a building's frame: x to its right, z towards its door.</summary>
        public static Vector2 ToLocal(OverworldAsset.BuildingData b, float x, float z)
        {
            TownPlanner.Axes(b.yaw, out var right, out var forward);
            var d = new Vector2(x - b.position.x, z - b.position.z);
            return new Vector2(Vector2.Dot(d, right), Vector2.Dot(d, forward));
        }

        /// <summary>A point in a building's frame, in the world (x, z).</summary>
        public static Vector2 ToWorld(OverworldAsset.BuildingData b, Vector2 local)
        {
            TownPlanner.Axes(b.yaw, out var right, out var forward);
            return new Vector2(b.position.x, b.position.z) + right * local.x + forward * local.y;
        }

        /// <summary>
        /// What the ground at world (x, z) is for an enterable building: its wall band (both sides of the footprint's edge), the door gap in the
        /// front wall, its floor, or furniture that blocks; <see cref="Cell.Outside"/> past the band.
        /// </summary>
        public static Cell CellAt(OverworldAsset.BuildingData b, Plan plan, float x, float z)
        {
            var l = ToLocal(b, x, z);
            var hx = b.footprint.x / 2f;
            var hz = b.footprint.y / 2f;
            var ax = Mathf.Abs(l.x);
            var az = Mathf.Abs(l.y);
            if (ax > hx + WallBand || az > hz + WallBand) return Cell.Outside;
            if (ax < hx - WallBand && az < hz - WallBand)
            {
                if (plan != null)
                    foreach (var piece in plan.Pieces)
                        if (piece.Blocks && RectOf(piece, 0f).Contains(l)) return Cell.Furniture;
                return Cell.Floor;
            }
            if (l.y > 0f && az >= hz - WallBand && ax <= DoorHalfWidth) return Cell.Door; // the gap in the front wall
            return Cell.Wall;
        }

        /// <summary>
        /// The ground's height for a building at world (x, z): its floor inside the footprint, eased back to <paramref name="ground"/> over the
        /// apron in front of the door, so the way in is walkable; null where the building does not change it.
        /// </summary>
        public static float? LevelAt(OverworldAsset.BuildingData b, float x, float z, float ground)
        {
            var l = ToLocal(b, x, z);
            var hx = b.footprint.x / 2f;
            var hz = b.footprint.y / 2f;
            var floor = b.position.y;
            if (Mathf.Abs(l.x) <= hx && Mathf.Abs(l.y) <= hz) return floor;
            if (Mathf.Abs(l.x) <= DoorHalfWidth + 0.6f && l.y > hz && l.y <= hz + ApronDepth)
            {
                var t = (l.y - hz) / ApronDepth;
                return Mathf.Lerp(floor, ground, t * t * (3f - 2f * t));
            }
            return null;
        }

        /// <summary>A stable id for a building, from what it is and where it stands: what its inside is laid out from.</summary>
        public static int IdOf(OverworldAsset.BuildingData b) =>
            (int)EnvironmentScatter.Hash(Mathf.RoundToInt(b.position.x * 4f), Mathf.RoundToInt(b.position.z * 4f), (b.kindId ?? "").Length, 172);

        private static uint Mix(uint h)
        {
            unchecked
            {
                h ^= h >> 16; h *= 0x7FEB352Du;
                h ^= h >> 15; h *= 0x846CA68Bu;
                h ^= h >> 16;
                return h + 0x9E3779B9u;
            }
        }
    }
}
