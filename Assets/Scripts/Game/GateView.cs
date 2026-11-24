using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Draws the running gate in greybox: a floor for each room and doorway, walls around the
    /// outside (with the ways between rooms left open), and a pillar at each checkpoint that lights
    /// up once the party has reached it. Built from the gate's layout whenever a gate starts, so any
    /// layout of kit pieces (a straight line, or turns, branches and loops: ticket 73) draws
    /// without a hand-made scene.
    /// </summary>
    public sealed class GateView : MonoBehaviour
    {
        private const float WallHeight = 3f;
        private const float WallThickness = 0.3f;
        private const float FloorLift = 0.02f; // just above the scene's own floor, so the rooms read

        [SerializeField] private Material floorMaterial;
        [SerializeField] private Material wallMaterial;
        [SerializeField] private Material checkpointMaterial;
        [SerializeField] private Material checkpointActiveMaterial;
        [SerializeField] private Material portalMaterial;
        private GameObject _portal;

        /// <summary>True while the portal home is shown (for tests).</summary>
        public bool PortalShown => _portal != null && _portal.activeSelf;

        private SimulationRunner _runner;
        private GateThemeKitAsset _kit;
        private Material _kitFloor, _kitWall, _kitDoorway;

        /// <summary>The material for floors: the theme kit's (ticket 77), or the scene's own.</summary>
        private Material FloorM => _kitFloor != null ? _kitFloor : floorMaterial;
        private Material WallM => _kitWall != null ? _kitWall : wallMaterial;
        private Material DoorwayM => _kitDoorway != null ? _kitDoorway : FloorM;

        private static Material KitMaterial(string kitName, string part, Color colour)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Material(shader) { name = $"{kitName} {part}_AI", color = colour };
        }

        /// <summary>The gate's theme kit (ticket 77): the content's kit the gate names, or none.</summary>
        public GateThemeKitAsset Kit => _kit;
        private GateState _builtFor;
        private Transform _root;
        private readonly List<Renderer> _checkpoints = new List<Renderer>();

        /// <summary>How many checkpoint pillars are drawn (for tests).</summary>
        public int CheckpointCount => _checkpoints.Count;

        /// <summary>True while a gate's rooms are drawn.</summary>
        public bool IsBuilt => _root != null;

        private int _builtFloor = -1;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void LateUpdate()
        {
            var gate = _runner != null && _runner.World != null ? _runner.World.Gate : null;
            if (gate != _builtFor && (gate == null || _builtFor == null || gate.Definition.Id != _builtFor.Definition.Id || gate.Floor != _builtFloor))
            {
                Clear();
                if (gate != null) Build(gate);
            }
            _builtFor = gate;
            if (gate == null) return;
            for (var c = 0; c < _checkpoints.Count; c++)
                _checkpoints[c].sharedMaterial = gate.IsCheckpointActivated(c) ? checkpointActiveMaterial : checkpointMaterial;
            ShowPortal(gate.ReturnPortal);
        }

        /// <summary>A ring of light where the way home opens after a clear.</summary>
        private void ShowPortal(Vec3? at)
        {
            if (_portal == null && at.HasValue)
            {
                _portal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _portal.name = "Portal home";
                Destroy(_portal.GetComponent<Collider>());
                _portal.transform.SetParent(_root, worldPositionStays: false);
                _portal.transform.localScale = new Vector3(3f, 0.05f, 3f);
                _portal.GetComponent<Renderer>().sharedMaterial = portalMaterial;
            }
            if (_portal == null) return;
            _portal.SetActive(at.HasValue);
            if (at.HasValue) _portal.transform.position = new Vector3(at.Value.X, 0.06f, at.Value.Z);
        }

        private void Clear()
        {
            _portal = null;
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            _checkpoints.Clear();
        }

        private void Build(GateState gate)
        {
            _root = new GameObject($"Gate ({gate.Definition.Name})").transform;
            _kit = _runner != null && _runner.Content != null ? _runner.Content.ThemeKitById(gate.Definition.ThemeId) : null;
            _kitFloor = _kit != null ? KitMaterial(_kit.DisplayName, "floor", _kit.Floor) : null;
            _kitWall = _kit != null ? KitMaterial(_kit.DisplayName, "wall", _kit.Wall) : null;
            _kitDoorway = _kit != null ? KitMaterial(_kit.DisplayName, "doorway", _kit.Doorway) : null;
            _builtFloor = gate.Floor; // a new floor is a new picture (ticket 117)
            var layout = gate.Layout;
            var rooms = layout.Rooms;
            for (var i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                var centre = room.Centre;
                var floor = layout.Floors[i];
                if (floor.IsRound || floor.Rects.Count > 1 || (floor.Rects.Count == 1 && !SameRect(floor.Rects[0], room))) // a shaped room (ticket 75)
                {
                    BuildShapedRoom(layout, i, floor);
                    continue;
                }
                Box($"Room {i} floor", new Vector3(centre.X, FloorLift - 0.05f, centre.Z), new Vector3(room.MaxX - room.MinX, 0.1f, room.MaxZ - room.MinZ), FloorM);

                // Each side is walled except where a doorway opens it (in a straight-line gate: where the next room's width overlaps).
                SideWall($"Room {i} north wall", layout, i, RoomSide.North, room.MinX, room.MaxX, x => new Vector2(x, room.MaxZ));
                SideWall($"Room {i} south wall", layout, i, RoomSide.South, room.MinX, room.MaxX, x => new Vector2(x, room.MinZ));
                SideWall($"Room {i} east wall", layout, i, RoomSide.East, room.MinZ, room.MaxZ, z => new Vector2(room.MaxX, z));
                SideWall($"Room {i} west wall", layout, i, RoomSide.West, room.MinZ, room.MaxZ, z => new Vector2(room.MinX, z));
            }

            // Ticket 73: a doorway across the wall between two rooms has its own floor, walled down both sides.
            for (var d = 0; d < layout.Doorways.Count; d++)
            {
                var floor = layout.Doorways[d].Floor;
                var width = floor.MaxX - floor.MinX;
                var depth = floor.MaxZ - floor.MinZ;
                if (width < 1e-3f || depth < 1e-3f) continue; // rooms that touch: nothing between them to draw
                var c = floor.Centre;
                Box($"Doorway {d} floor", new Vector3(c.X, FloorLift - 0.05f, c.Z), new Vector3(width, 0.1f, depth), DoorwayM);
                var side = layout.Doorways[d].SideOfA;
                if (side == RoomSide.North || side == RoomSide.South)
                {
                    Wall($"Doorway {d} west side", floor.MinX, floor.MinZ, floor.MinX, floor.MaxZ);
                    Wall($"Doorway {d} east side", floor.MaxX, floor.MinZ, floor.MaxX, floor.MaxZ);
                }
                else
                {
                    Wall($"Doorway {d} south side", floor.MinX, floor.MinZ, floor.MaxX, floor.MinZ);
                    Wall($"Doorway {d} north side", floor.MinX, floor.MaxZ, floor.MaxX, floor.MaxZ);
                }
            }

            if (_kit != null) ScatterProps(layout);

            foreach (var checkpoint in gate.Layout.Checkpoints)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"Checkpoint {_checkpoints.Count}";
                Destroy(pillar.GetComponent<Collider>());
                pillar.transform.SetParent(_root, worldPositionStays: false);
                pillar.transform.position = new Vector3(checkpoint.Position.X, 1.25f, checkpoint.Position.Z);
                pillar.transform.localScale = new Vector3(0.5f, 1.25f, 0.5f);
                var renderer = pillar.GetComponent<Renderer>();
                renderer.sharedMaterial = checkpointMaterial;
                _checkpoints.Add(renderer);
            }

            foreach (var (label, where) in new[] { ("Stairs down", gate.StairsDown), ("Stairs up", gate.StairsUp) }) // ticket 117: flat discs, placeholder shapes
            {
                if (!where.HasValue) continue;
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = $"{label}_AI";
                Destroy(disc.GetComponent<Collider>());
                disc.transform.SetParent(_root, worldPositionStays: false);
                disc.transform.position = new Vector3(where.Value.X, 0.05f, where.Value.Z);
                disc.transform.localScale = new Vector3(gate.Definition.StairsRadius * 2f, 0.05f, gate.Definition.StairsRadius * 2f);
                disc.GetComponent<Renderer>().sharedMaterial = checkpointMaterial;
            }
        }

        /// <summary>
        /// One side of a room, from <paramref name="from"/> to <paramref name="to"/> along it, with a gap for each doorway in
        /// that side. <paramref name="at"/> turns a distance along the side into a point on the ground (X, Z).
        /// </summary>
        /// <summary>
        /// The kit's props along the room edges (ticket 77): the same places every time (a hash of the room and the prop), on a part of the floor, tucked
        /// against the wall, so they dress the room without standing in the way. Flat placeholder shapes.
        /// </summary>
        private void ScatterProps(GateLayout layout)
        {
            var n = 0;
            for (var room = 0; room < layout.Rooms.Count; room++)
            {
                var floor = layout.Floors[room];
                foreach (var prop in _kit.Props)
                {
                    for (var k = 0; k < prop.perRoom; k++)
                    {
                        var h = (uint)((room + 1) * 73856093 ^ ((int)prop.kind + 1) * 19349663 ^ (k + 1) * 83492791);
                        var rects = floor.IsRound ? null : floor.Rects;
                        RoomRect r;
                        if (rects == null) { var b = layout.Rooms[room]; r = new RoomRect(floor.Centre.X - floor.Radius * 0.6f, floor.Centre.X + floor.Radius * 0.6f, floor.Centre.Z - floor.Radius * 0.6f, floor.Centre.Z + floor.Radius * 0.6f); }
                        else r = rects[(int)(h % (uint)rects.Count)];
                        var inset = 0.7f;
                        var wide = r.MaxX - r.MinX > 2f * inset + 0.1f && r.MaxZ - r.MinZ > 2f * inset + 0.1f;
                        if (!wide) continue;
                        // Along one of the four edges, at a place between the corners.
                        var along = (h >> 8) % 1000 / 1000f;
                        var edge = (int)((h >> 4) % 4);
                        var x = edge == 0 ? Mathf.Lerp(r.MinX + inset, r.MaxX - inset, along) : edge == 1 ? Mathf.Lerp(r.MinX + inset, r.MaxX - inset, along) : edge == 2 ? r.MinX + inset : r.MaxX - inset;
                        var z = edge == 0 ? r.MinZ + inset : edge == 1 ? r.MaxZ - inset : Mathf.Lerp(r.MinZ + inset, r.MaxZ - inset, along);
                        if (!floor.Contains(new Vec3(x, 0f, z))) continue; // the edge of a circle, or a notch
                        if (layout.Checkpoints.Any(c => c.Room == room && Mathf.Abs(c.Position.X - x) < 1.5f && Mathf.Abs(c.Position.Z - z) < 1.5f)) continue;
                        MakeProp(prop.kind, $"Room {room} {prop.kind} {n++}", new Vector3(x, 0f, z), h);
                    }
                }
            }
        }

        private void MakeProp(KitProp kind, string propName, Vector3 at, uint seed)
        {
            var colour = _kit.Wall * 1.6f + new Color(0.1f, 0.08f, 0.04f);
            switch (kind)
            {
                case KitProp.Torch:
                    Box(propName + " post", at + new Vector3(0f, 0.6f, 0f), new Vector3(0.12f, 1.2f, 0.12f), KitMaterial(_kit.DisplayName, "torch post", new Color(0.3f, 0.2f, 0.1f)));
                    Box(propName + " flame", at + new Vector3(0f, 1.3f, 0f), new Vector3(0.28f, 0.34f, 0.28f), KitMaterial(_kit.DisplayName, "torch flame", new Color(1f, 0.6f, 0.15f)));
                    break;
                case KitProp.BonePile:
                    for (var i = 0; i < 3; i++)
                        Box(propName + " bone " + i, at + new Vector3(0.12f * i - 0.1f, 0.08f + 0.07f * i, 0.05f * (i % 2)), new Vector3(0.5f - 0.1f * i, 0.1f, 0.12f), KitMaterial(_kit.DisplayName, "bone", new Color(0.85f, 0.82f, 0.7f)));
                    break;
                case KitProp.Stalagmite:
                {
                    var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // a tapering post: flat placeholder
                    cone.name = propName + "_AI";
                    Destroy(cone.GetComponent<Collider>());
                    cone.transform.SetParent(_root, false);
                    var height = 0.7f + (seed % 5) * 0.2f;
                    cone.transform.position = at + new Vector3(0f, height / 2f, 0f);
                    cone.transform.localScale = new Vector3(0.45f, height / 2f, 0.45f);
                    cone.GetComponent<Renderer>().sharedMaterial = KitMaterial(_kit.DisplayName, "stone", colour);
                    break;
                }
                case KitProp.Mushroom:
                    Box(propName + " stem", at + new Vector3(0f, 0.15f, 0f), new Vector3(0.1f, 0.3f, 0.1f), KitMaterial(_kit.DisplayName, "stem", new Color(0.85f, 0.8f, 0.7f)));
                    Box(propName + " cap", at + new Vector3(0f, 0.34f, 0f), new Vector3(0.4f, 0.12f, 0.4f), KitMaterial(_kit.DisplayName, "cap", new Color(0.6f, 0.25f, 0.5f)));
                    break;
                default: // a banner on a pole
                    Box(propName + " pole", at + new Vector3(0f, 1f, 0f), new Vector3(0.08f, 2f, 0.08f), KitMaterial(_kit.DisplayName, "pole", new Color(0.3f, 0.2f, 0.1f)));
                    Box(propName + " cloth", at + new Vector3(0.25f, 1.5f, 0f), new Vector3(0.5f, 0.8f, 0.04f), KitMaterial(_kit.DisplayName, "cloth", _kit.Cover));
                    break;
            }
        }

        private static bool SameRect(RoomRect a, RoomRect b) =>
            Mathf.Abs(a.MinX - b.MinX) < 1e-3f && Mathf.Abs(a.MaxX - b.MaxX) < 1e-3f && Mathf.Abs(a.MinZ - b.MinZ) < 1e-3f && Mathf.Abs(a.MaxZ - b.MaxZ) < 1e-3f;

        /// <summary>A room that is not its whole box (ticket 75): a floor for each part or a disc, and its outline as walls with the doorways left open.</summary>
        private void BuildShapedRoom(GateLayout layout, int room, RoomFloor floor)
        {
            if (floor.IsRound)
                Disc($"Room {room} floor", new Vector3(floor.Centre.X, FloorLift - 0.05f, floor.Centre.Z), floor.Radius, FloorM);
            else
                for (var p = 0; p < floor.Rects.Count; p++)
                {
                    var r = floor.Rects[p];
                    Box($"Room {room} floor part {p}", new Vector3((r.MinX + r.MaxX) / 2f, FloorLift - 0.05f, (r.MinZ + r.MaxZ) / 2f), new Vector3(r.MaxX - r.MinX, 0.1f, r.MaxZ - r.MinZ), FloorM);
                }
            foreach (var apron in layout.Aprons)
                Box($"Room {room} doorway apron", new Vector3((apron.MinX + apron.MaxX) / 2f, FloorLift - 0.05f, (apron.MinZ + apron.MaxZ) / 2f), new Vector3(apron.MaxX - apron.MinX, 0.1f, apron.MaxZ - apron.MinZ), FloorM);
            var n = 0;
            foreach (var wall in layout.WallPieces(room)) SlantWall($"Room {room} wall {n++}", wall.x1, wall.z1, wall.x2, wall.z2);
        }

        private void Disc(string discName, Vector3 position, float radius, Material material)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = discName;
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(_root, worldPositionStays: false);
            disc.transform.position = position;
            disc.transform.localScale = new Vector3(radius * 2f, 0.05f, radius * 2f);
            disc.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>A wall piece at any angle: a box along it.</summary>
        private void SlantWall(string wallName, float fromX, float fromZ, float toX, float toZ)
        {
            var length = Mathf.Sqrt((toX - fromX) * (toX - fromX) + (toZ - fromZ) * (toZ - fromZ));
            if (length < 1e-3f) return;
            Box(wallName, new Vector3((fromX + toX) / 2f, WallHeight / 2f, (fromZ + toZ) / 2f), new Vector3(length + WallThickness * 0.5f, WallHeight, WallThickness), WallM);
            _root.GetChild(_root.childCount - 1).rotation = Quaternion.Euler(0f, -Mathf.Atan2(toZ - fromZ, toX - fromX) * Mathf.Rad2Deg, 0f);
        }

        private void SideWall(string wallName, GateLayout layout, int room, RoomSide side, float from, float to, System.Func<float, Vector2> at)
        {
            var openings = new List<(float from, float to)>();
            foreach (var doorway in layout.Doorways)
            {
                if ((doorway.A != room && doorway.B != room) || doorway.SideOf(room) != side) continue;
                var f = doorway.Floor;
                openings.Add(side == RoomSide.North || side == RoomSide.South ? (f.MinX, f.MaxX) : (f.MinZ, f.MaxZ));
            }
            openings.Sort((a, b) => a.from.CompareTo(b.from));

            var part = 0;
            var start = from;
            foreach (var (openFrom, openTo) in openings)
            {
                if (openFrom > start + 1e-3f) Segment(start, Mathf.Min(openFrom, to));
                start = Mathf.Max(start, openTo);
            }
            if (to > start + 1e-3f) Segment(start, to);

            void Segment(float a, float b)
            {
                var p = at(a);
                var q = at(b);
                Wall(openings.Count == 0 ? wallName : $"{wallName} (part {++part})", p.x, p.y, q.x, q.y); // a whole side keeps its plain name
            }
        }

        private void Wall(string wallName, float fromX, float fromZ, float toX, float toZ)
        {
            var size = new Vector3(Mathf.Abs(toX - fromX) + WallThickness, WallHeight, Mathf.Abs(toZ - fromZ) + WallThickness);
            Box(wallName, new Vector3((fromX + toX) / 2f, WallHeight / 2f, (fromZ + toZ) / 2f), size, WallM);
        }

        private void Box(string boxName, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = boxName;
            Destroy(box.GetComponent<Collider>()); // the simulation owns walls; these are only to look at
            box.transform.SetParent(_root, worldPositionStays: false);
            box.transform.position = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
