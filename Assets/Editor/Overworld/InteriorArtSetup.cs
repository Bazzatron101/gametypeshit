using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Placeholder art for buildings you walk into (ticket 172), made from simple shapes in code and labelled AI: each enterable kind's shell
    /// (four walls with a door gap in the front, and a floor), its roof on its own (hidden while a hunter is inside), a door that swings, and
    /// the furniture the interior kits name. Running it again remakes the meshes in place; a kind given real art keeps it.
    /// </summary>
    public static class InteriorArtSetup
    {
        public const float WallThickness = 0.3f;
        public const float DoorWidth = 1.6f;
        public const float DoorHeight = 2.3f;

        /// <summary>Each enterable kind's walls and roof, in metres (one storey: a tall house is one tall room).</summary>
        private static readonly Dictionary<string, (float wall, float roof)> Heights = new Dictionary<string, (float, float)>
        {
            ["guild-hall"] = (5f, 3.2f), ["inn"] = (5.5f, 2.6f), ["shop"] = (3.2f, 2f), ["house"] = (3f, 2f), ["cottage"] = (2.6f, 1.8f), ["long-house"] = (3f, 2.2f),
            ["keep"] = (9f, 0.8f), ["two-storey-house"] = (5.5f, 2.4f), ["small-cottage"] = (2.4f, 1.7f), ["smithy"] = (3.2f, 1.8f), ["chapel"] = (5f, 3.4f),
            ["stables"] = (2.6f, 1.6f), ["barn"] = (3.6f, 3.2f), ["warehouse"] = (4.2f, 2.2f), ["workshop"] = (3f, 1.8f), ["market-hall"] = (4f, 2.2f),
            ["sawmill"] = (3.6f, 2f), ["woodyard"] = (3f, 1.6f), ["smelter"] = (3.6f, 1.8f), ["net-shed"] = (2.6f, 1.6f), ["granary"] = (3.6f, 2f),
            ["farmhouse"] = (3f, 2.4f), ["windmill"] = (6f, 3f),
        };

        /// <summary>Gives every enterable building kind its shell, roof and door, and the environment its furniture. Called by <see cref="EnvironmentArtSetup.SetUp"/>.</summary>
        public static void Dress(EnvironmentAsset environment, System.Func<string, Material> material)
        {
            foreach (var kind in environment.buildings)
            {
                if (kind == null || kind.instanced || !Interiors.IsEnterable(kind.role)) continue;
                if (kind.roof != null && kind.door != null && kind.mesh != null && !kind.mesh.name.EndsWith("Shell_AI")) continue; // real art: kept
                var (wall, roof) = Heights.TryGetValue(kind.id, out var h) ? h : (3f, 2f);
                var name = string.Concat(kind.id.Split('-').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
                kind.mesh = Save(name + "Shell", Shell(kind.footprint.x, kind.footprint.y, wall));
                kind.roof = Save(name + "Roof", Roof(kind.id, kind.footprint.x, kind.footprint.y, wall, roof));
                kind.door = Save("Door", Door());
                kind.wallHeight = wall;
                if (kind.materials == null || kind.materials.Length < 4) // a shell has four parts: walls, roof, door and floor, trim
                {
                    var list = (kind.materials ?? new Material[0]).ToList();
                    while (list.Count < 4) list.Add(list.Count == 2 ? material("Door") : list.Count > 0 ? list[0] : material("Plaster"));
                    kind.materials = list.ToArray();
                }
            }
            var kinds = new List<EnvironmentAsset.InteriorKind>();
            foreach (var id in Interiors.Kinds)
            {
                var (mesh, names) = Furniture(id);
                var existing = environment.Interior(id);
                if (existing != null && existing.mesh != null && !existing.mesh.name.EndsWith("_AI")) { kinds.Add(existing); continue; } // real art: kept
                kinds.Add(new EnvironmentAsset.InteriorKind
                {
                    id = id, mesh = Save("Furniture" + string.Concat(id.Split('-').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1))), mesh),
                    materials = names.Select(material).ToArray(),
                });
            }
            environment.interiors = kinds.ToArray();
            EditorUtility.SetDirty(environment);
        }

        private static Mesh Save(string name, Mesh made)
        {
            var path = $"{EnvironmentArtSetup.MeshFolder}/Env_{name}_AI.asset";
            made.name = $"Env_{name}_AI";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            Mesh mesh;
            if (existing == null)
            {
                AssetDatabase.CreateAsset(made, path);
                mesh = made;
            }
            else
            {
                existing.Clear();
                existing.vertices = made.vertices;
                existing.normals = made.normals;
                existing.subMeshCount = made.subMeshCount;
                for (var i = 0; i < made.subMeshCount; i++) existing.SetTriangles(made.GetTriangles(i), i);
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(made);
                mesh = existing;
            }
            AssetDatabase.SetLabels(mesh, new[] { EnvironmentArtSetup.AiLabel });
            return mesh;
        }

        /// <summary>
        /// The walls (submesh 0), nothing of the roof (1), the floor and the door's frame (2) and the corner posts (3), standing on the footprint
        /// with its door on +Z. The walls' outer faces lie on the footprint's edge; the door gap is in the middle of the front wall.
        /// </summary>
        public static Mesh Shell(float width, float depth, float wallHeight)
        {
            var kit = new EnvironmentArtSetup.MeshKit(4);
            var hx = width / 2f;
            var hz = depth / 2f;
            var t = WallThickness;
            kit.Box(0, new Vector3(-hx, 0f, -hz), new Vector3(hx, wallHeight, -hz + t)); // back
            kit.Box(0, new Vector3(-hx, 0f, -hz), new Vector3(-hx + t, wallHeight, hz)); // left
            kit.Box(0, new Vector3(hx - t, 0f, -hz), new Vector3(hx, wallHeight, hz)); // right
            var door = DoorWidth / 2f;
            kit.Box(0, new Vector3(-hx, 0f, hz - t), new Vector3(-door, wallHeight, hz)); // front, either side of the door
            kit.Box(0, new Vector3(door, 0f, hz - t), new Vector3(hx, wallHeight, hz));
            kit.Box(0, new Vector3(-door, DoorHeight, hz - t), new Vector3(door, wallHeight, hz)); // over it
            kit.Box(2, new Vector3(-hx + t, 0f, -hz + t), new Vector3(hx - t, 0.06f, hz - t)); // the floor
            kit.Box(2, new Vector3(-door - 0.12f, 0f, hz - t - 0.02f), new Vector3(-door, DoorHeight, hz + 0.04f)); // the frame
            kit.Box(2, new Vector3(door, 0f, hz - t - 0.02f), new Vector3(door + 0.12f, DoorHeight, hz + 0.04f));
            kit.Box(2, new Vector3(-door - 0.12f, DoorHeight, hz - t - 0.02f), new Vector3(door + 0.12f, DoorHeight + 0.14f, hz + 0.04f));
            foreach (var x in new[] { -hx, hx })
            foreach (var z in new[] { -hz, hz })
                kit.Box(3, new Vector3(x - 0.15f, 0f, z - 0.15f), new Vector3(x + 0.15f, wallHeight, z + 0.15f));
            // Windows: dark panes in the side walls, inside and out.
            for (var z = -hz + 1.6f; z < hz - 1.4f; z += 2.6f)
            foreach (var side in new[] { -1f, 1f })
                kit.Box(3, new Vector3(side * hx - 0.02f - (side > 0 ? 0f : 0f), 1.1f, z - 0.45f), new Vector3(side * hx + 0.02f, 1.9f, z + 0.45f));
            return kit.Build();
        }

        /// <summary>A building's roof on its own, so it can hide while someone is inside: a gable for most, battlements for a keep, a tower and spire for a chapel, a chimney for a smithy, sails for a mill.</summary>
        public static Mesh Roof(string id, float width, float depth, float wallHeight, float roofHeight)
        {
            var kit = new EnvironmentArtSetup.MeshKit(1);
            var hx = width / 2f;
            var hz = depth / 2f;
            if (id == "keep")
            {
                kit.Box(0, new Vector3(-hx, wallHeight, -hz), new Vector3(hx, wallHeight + 0.3f, hz));
                for (var x = -hx; x < hx - 0.4f; x += 1.2f)
                foreach (var z in new[] { -hz, hz - 0.5f })
                    kit.Box(0, new Vector3(x, wallHeight + 0.3f, z), new Vector3(x + 0.6f, wallHeight + 1.1f, z + 0.5f));
                return kit.Build();
            }
            kit.Gable(0, width + 0.6f, depth + 0.8f, wallHeight, roofHeight);
            switch (id)
            {
                case "chapel":
                    kit.Box(0, new Vector3(-1.3f, wallHeight, -hz + 0.3f), new Vector3(1.3f, wallHeight + roofHeight + 3f, -hz + 2.6f)); // the bell tower, at the back
                    kit.Cone(0, new Vector3(0f, wallHeight + roofHeight + 3f, -hz + 1.45f), 1.6f, 3f, 4, Mathf.PI / 4f);
                    break;
                case "smithy":
                case "smelter":
                case "house":
                case "farmhouse":
                case "inn":
                    kit.Box(0, new Vector3(hx - 1.6f, wallHeight, -hz + 0.6f), new Vector3(hx - 0.8f, wallHeight + roofHeight + 1f, -hz + 1.4f)); // a chimney
                    break;
                case "windmill":
                    kit.Box(0, new Vector3(-0.2f, wallHeight + 0.5f, hz + 0.3f), new Vector3(0.2f, wallHeight + 0.9f, hz + 0.6f));
                    foreach (var a in new[] { 0f, 90f, 180f, 270f })
                    {
                        var r = a * Mathf.Deg2Rad;
                        var tip = new Vector3(Mathf.Cos(r) * 4f, wallHeight + 0.7f + Mathf.Sin(r) * 4f, hz + 0.7f);
                        kit.Box(0, Vector3.Min(new Vector3(0f, wallHeight + 0.7f, hz + 0.65f), tip) - new Vector3(0.15f, 0.15f, 0f),
                            Vector3.Max(new Vector3(0f, wallHeight + 0.7f, hz + 0.75f), tip) + new Vector3(0.15f, 0.15f, 0f));
                    }
                    break;
            }
            return kit.Build();
        }

        /// <summary>A door leaf, hinged at its left edge (the origin), closed along +X, facing +Z.</summary>
        public static Mesh Door()
        {
            var kit = new EnvironmentArtSetup.MeshKit(1);
            kit.Box(0, new Vector3(0f, 0f, -0.04f), new Vector3(DoorWidth, DoorHeight - 0.02f, 0.04f));
            kit.Box(0, new Vector3(DoorWidth - 0.25f, 1f, 0.04f), new Vector3(DoorWidth - 0.15f, 1.1f, 0.1f)); // the handle
            return kit.Build();
        }

        /// <summary>A piece of furniture on a 1 × 1 m footprint (stretched to each piece's size), and the colours of its parts.</summary>
        public static (Mesh mesh, string[] materials) Furniture(string id)
        {
            var kit = new EnvironmentArtSetup.MeshKit(2);
            void Box(int sub, float x0, float y0, float z0, float x1, float y1, float z1) => kit.Box(sub, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            void Legs(float top)
            {
                foreach (var x in new[] { -0.45f, 0.38f })
                foreach (var z in new[] { -0.45f, 0.38f }) Box(0, x, 0f, z, x + 0.07f, top, z + 0.07f);
            }
            switch (id)
            {
                case "counter":
                case "bar":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 0.95f, 0.5f); Box(1, -0.52f, 0.95f, -0.52f, 0.52f, 1.02f, 0.52f);
                    return (kit.Build(), new[] { "Timber", "DarkTimber" });
                case "altar":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 1f, 0.5f); Box(1, -0.45f, 1f, -0.3f, 0.45f, 1.03f, 0.5f);
                    return (kit.Build(), new[] { "Stone", "Banner" });
                case "table":
                case "long-table":
                case "workbench":
                case "saw-bench":
                    Box(0, -0.5f, 0.72f, -0.5f, 0.5f, 0.8f, 0.5f); Legs(0.72f);
                    if (id == "saw-bench") Box(1, -0.3f, 0.8f, -0.02f, 0.3f, 1.1f, 0.02f);
                    return (kit.Build(), new[] { "Timber", "Iron" });
                case "chair":
                    Box(0, -0.5f, 0.42f, -0.5f, 0.5f, 0.48f, 0.5f); Legs(0.42f); Box(0, -0.5f, 0.48f, -0.5f, 0.5f, 0.95f, -0.4f);
                    return (kit.Build(), new[] { "Timber", "Timber" });
                case "bed":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 0.42f, 0.5f); Box(1, -0.45f, 0.42f, -0.45f, 0.45f, 0.55f, 0.3f); Box(1, -0.4f, 0.42f, 0.32f, 0.4f, 0.6f, 0.46f);
                    return (kit.Build(), new[] { "Timber", "Whitewash" });
                case "barrel":
                    kit.Prism(0, Vector3.zero, 0.45f, 0.42f, 0.9f, 8); Box(1, -0.47f, 0.2f, -0.47f, 0.47f, 0.25f, 0.47f);
                    return (kit.Build(), new[] { "Timber", "Iron" });
                case "hearth":
                case "forge":
                case "furnace":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, id == "hearth" ? 1f : 0.9f, 0.5f); Box(1, -0.3f, 0.15f, 0.45f, 0.3f, 0.65f, 0.51f);
                    if (id != "hearth") Box(0, -0.35f, 0.9f, -0.5f, 0.35f, id == "furnace" ? 2.6f : 2.2f, 0f);
                    return (kit.Build(), new[] { "Stone", id == "hearth" ? "Shadow" : "LampGlass" });
                case "anvil":
                    Box(0, -0.25f, 0f, -0.3f, 0.25f, 0.5f, 0.3f); Box(0, -0.5f, 0.5f, -0.35f, 0.5f, 0.75f, 0.35f);
                    return (kit.Build(), new[] { "Iron", "Iron" });
                case "weapon-rack":
                case "tool-rack":
                case "axe-rack":
                    Box(0, -0.5f, 0f, -0.2f, -0.42f, 1.6f, 0.2f); Box(0, 0.42f, 0f, -0.2f, 0.5f, 1.6f, 0.2f); Box(0, -0.5f, 1.2f, -0.2f, 0.5f, 1.28f, 0.2f);
                    for (var x = -0.3f; x < 0.35f; x += 0.2f) Box(1, x, 0.2f, -0.05f, x + 0.04f, 1.45f, 0.05f);
                    return (kit.Build(), new[] { "Timber", "Iron" });
                case "shelf":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 1.8f, -0.42f); foreach (var y in new[] { 0.4f, 0.9f, 1.4f }) Box(0, -0.5f, y, -0.5f, 0.5f, y + 0.05f, 0.5f);
                    Box(1, -0.4f, 0.45f, -0.3f, -0.1f, 0.7f, 0.2f); Box(1, 0.05f, 0.95f, -0.3f, 0.35f, 1.15f, 0.2f);
                    return (kit.Build(), new[] { "Timber", "Banner" });
                case "goods":
                case "crate":
                case "fish-box":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, id == "fish-box" ? 0.4f : 0.7f, 0.5f);
                    Box(1, -0.4f, id == "fish-box" ? 0.4f : 0.7f, -0.4f, 0.4f, id == "fish-box" ? 0.48f : 0.75f, 0.4f);
                    return (kit.Build(), new[] { "Timber", id == "fish-box" ? "Fish" : id == "goods" ? "Wheat" : "Timber" });
                case "sacks":
                    kit.Blob(0, new Vector3(-0.2f, 0.3f, 0f), new Vector3(0.3f, 0.3f, 0.35f), 91); kit.Blob(0, new Vector3(0.22f, 0.28f, 0.05f), new Vector3(0.28f, 0.28f, 0.3f), 92);
                    return (kit.Build(), new[] { "Whitewash", "Whitewash" });
                case "pew":
                    Box(0, -0.5f, 0.42f, -0.5f, 0.5f, 0.48f, 0.5f); Box(0, -0.5f, 0.48f, -0.5f, 0.5f, 0.95f, -0.35f); Box(0, -0.5f, 0f, -0.1f, -0.44f, 0.42f, 0.1f); Box(0, 0.44f, 0f, -0.1f, 0.5f, 0.42f, 0.1f);
                    return (kit.Build(), new[] { "DarkTimber", "DarkTimber" });
                case "candles":
                    kit.Prism(0, Vector3.zero, 0.3f, 0.3f, 0.8f, 6); kit.Prism(1, new Vector3(0f, 0.8f, 0f), 0.05f, 0.05f, 0.25f, 4);
                    return (kit.Build(), new[] { "Iron", "LampGlass" });
                case "banner":
                    Box(0, -0.5f, 0.6f, -0.5f, 0.5f, 2.4f, 0.5f); Box(1, -0.5f, 2.4f, -0.5f, 0.5f, 2.5f, 0.5f);
                    return (kit.Build(), new[] { "Banner", "Iron" });
                case "hay":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 0.9f, 0.5f);
                    return (kit.Build(), new[] { "Thatch", "Thatch" });
                case "stall":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 1.3f, 0.5f);
                    return (kit.Build(), new[] { "Timber", "Timber" });
                case "trough":
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 0.5f, 0.5f); Box(1, -0.42f, 0.4f, -0.35f, 0.42f, 0.46f, 0.35f);
                    return (kit.Build(), new[] { "Timber", "Water" });
                case "logs":
                    for (var i = 0; i < 3; i++)
                    {
                        var y = i < 2 ? 0.16f : 0.42f;
                        var z = i == 0 ? -0.2f : i == 1 ? 0.2f : 0f;
                        Box(0, -0.5f, y - 0.16f, z - 0.16f, 0.5f, y + 0.16f, z + 0.16f);
                    }
                    return (kit.Build(), new[] { "Log", "Log" });
                case "ore":
                    kit.Blob(0, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.28f, 0.45f), 93, 0.3f);
                    return (kit.Build(), new[] { "Ore", "Ore" });
                case "ingots":
                    for (var i = 0; i < 4; i++) Box(0, -0.4f + i * 0.2f, 0f, -0.3f, -0.25f + i * 0.2f, 0.12f, 0.3f);
                    return (kit.Build(), new[] { "Iron", "Iron" });
                case "nets":
                    Box(0, -0.5f, 0.1f, -0.1f, 0.5f, 1.4f, 0.1f);
                    return (kit.Build(), new[] { "Net", "Net" });
                case "millstone":
                    kit.Prism(0, Vector3.zero, 0.5f, 0.5f, 0.45f, 10);
                    return (kit.Build(), new[] { "Stone", "Stone" });
                case "picks":
                    Box(0, -0.4f, 0f, -0.05f, -0.35f, 1.1f, 0.05f); Box(1, -0.55f, 1f, -0.05f, -0.2f, 1.08f, 0.05f);
                    Box(0, 0.2f, 0f, -0.05f, 0.25f, 1.1f, 0.05f); Box(1, 0.05f, 1f, -0.05f, 0.4f, 1.08f, 0.05f);
                    return (kit.Build(), new[] { "Timber", "Iron" });
                default:
                    Box(0, -0.5f, 0f, -0.5f, 0.5f, 0.8f, 0.5f);
                    return (kit.Build(), new[] { "Timber", "Timber" });
            }
        }
    }
}
