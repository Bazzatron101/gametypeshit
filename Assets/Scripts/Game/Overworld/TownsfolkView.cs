using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace HunterSystem.Game
{
    /// <summary>
    /// Draws the townsfolk (ticket 171) and lets a hunter talk to them. Each is a placeholder animal-folk made from simple shapes (labelled AI):
    /// a body in their role's clothes, and a head, ears and snout in their species' colours. They are drawn with GPU instancing, one call per
    /// species and role, and only near the camera, so a full town keeps its frame time. Press E beside one and they say their line for today;
    /// a quest giver's E is the side quest's (ticket 161), and a shopkeeper's the shop's (ticket 172).
    /// </summary>
    public sealed class TownsfolkView : MonoBehaviour
    {
        /// <summary>Townsfolk further than this from the camera are not drawn, in metres.</summary>
        public float DrawDistance = 120f;

        private const int MaxPerCall = 1023;
        private SimulationRunner _runner;
        private readonly List<TownspersonState> _folk = new List<TownspersonState>();
        private readonly Dictionary<int, Vector3> _shown = new Dictionary<int, Vector3>();
        private readonly Dictionary<(int species, string role), List<Matrix4x4>> _groups = new Dictionary<(int, string), List<Matrix4x4>>();
        private readonly Dictionary<int, (Mesh mesh, RenderParams fur)> _species = new Dictionary<int, (Mesh, RenderParams)>();
        private readonly Dictionary<string, RenderParams> _clothes = new Dictionary<string, RenderParams>();
        private GUIStyle _style;
        private string _saying;
        private float _sayingUntil;

        /// <summary>How many townsfolk were drawn last frame (tests).</summary>
        public int DrawnCount { get; private set; }

        /// <summary>The line said last (tests), or null.</summary>
        public string LastLine => _saying;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void LateUpdate()
        {
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
            var world = _runner != null ? _runner.World : null;
            if (world == null || !world.InOverworld) { DrawnCount = 0; return; }
            world.CopyTownsfolk(_folk);
            var eye = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            foreach (var list in _groups.Values) list.Clear();
            var seen = new HashSet<int>();
            DrawnCount = 0;
            foreach (var p in _folk)
            {
                seen.Add(p.Id);
                if (p.Activity == TownsfolkActivity.Indoors) continue;
                var target = new Vector3(p.Position.X, p.Position.Y, p.Position.Z);
                if (!_shown.TryGetValue(p.Id, out var at) || (at - target).sqrMagnitude > 25f) at = target; // new, or moved far: no slide
                at = Vector3.Lerp(at, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
                _shown[p.Id] = at;
                if ((at - eye).sqrMagnitude > DrawDistance * DrawDistance) continue;
                var bob = p.Activity == TownsfolkActivity.Walking ? Mathf.Abs(Mathf.Sin(Time.time * 7f + p.Id)) * 0.05f : 0f;
                var sit = p.Activity == TownsfolkActivity.Sitting ? -0.35f : 0f;
                var facing = new Vector3(p.Facing.X, 0f, p.Facing.Z);
                var turn = facing.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(facing, Vector3.up) : Quaternion.identity;
                var key = (p.Species, p.Role ?? TownsfolkRoles.Townsperson);
                if (!_groups.TryGetValue(key, out var group)) _groups[key] = group = new List<Matrix4x4>();
                group.Add(Matrix4x4.TRS(at + Vector3.up * (bob + sit), turn, Vector3.one));
                DrawnCount++;
            }
            if (_shown.Count > seen.Count * 2 + 32) // forget those gone
            {
                var gone = new List<int>();
                foreach (var id in _shown.Keys) if (!seen.Contains(id)) gone.Add(id);
                foreach (var id in gone) _shown.Remove(id);
            }
            foreach (var pair in _groups)
            {
                if (pair.Value.Count == 0) continue;
                var (mesh, fur) = Species(pair.Key.species, world);
                var clothes = Clothes(pair.Key.role);
                for (var start = 0; start < pair.Value.Count; start += MaxPerCall)
                {
                    var count = Mathf.Min(MaxPerCall, pair.Value.Count - start);
                    Graphics.RenderMeshInstanced(clothes, mesh, 0, pair.Value, count, start);
                    Graphics.RenderMeshInstanced(fur, mesh, 1, pair.Value, count, start);
                }
            }
            Talk(world);
        }

        /// <summary>E beside a townsperson (no shop or quest of theirs in reach): they say today's line.</summary>
        private void Talk(SimulationWorld world)
        {
            var me = _runner.LocalPlayerId;
            var keys = Keyboard.current;
            if (!me.HasValue || !world.HasPlayer(me.Value) || keys == null) return;
            var near = world.TownspersonInReach(me.Value);
            if (near == null || near.Value.QuestId != null || world.ShopInReach(me.Value) != null) return;
            if (keys.eKey.wasPressedThisFrame) Say(world, near.Value.Id);
        }

        /// <summary>The townsperson says their line (the E key's work, and tests').</summary>
        public void Say(SimulationWorld world, int townspersonId)
        {
            _saying = world.TownsfolkLine(townspersonId) ?? "...";
            _sayingUntil = Time.time + 5f;
        }

        private void OnGUI()
        {
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value) || !world.InOverworld) return;
            using var uiScale = UiScale.Begin();
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            if (_saying != null && Time.time < _sayingUntil)
            {
                GUI.Label(new Rect(UiScale.Width / 2f - 320f, UiScale.Height * 0.7f, 640f, 60f), "“" + _saying + "”", _style);
                return;
            }
            var near = world.TownspersonInReach(me.Value);
            if (near == null || near.Value.QuestId != null || world.ShopInReach(me.Value) != null) return;
            GUI.Label(new Rect(0f, UiScale.Height - 180f, UiScale.Width, 24f), $"Press E to talk to the {Describe(world, near.Value)}", _style);
        }

        private static string Describe(SimulationWorld world, TownspersonState p)
        {
            var species = world.TownsfolkSpecies;
            var name = species.Count > 0 ? species[p.Species % species.Count].Replace('-', ' ') : "local";
            return p.Role == TownsfolkRoles.Townsperson || p.Role == null ? name : $"{name} {p.Role.Replace('-', ' ')}";
        }

        // --- Looks ---------------------------------------------------------------------------------------

        private (Mesh mesh, RenderParams fur) Species(int index, SimulationWorld world)
        {
            if (_species.TryGetValue(index, out var built)) return built;
            var ids = world.TownsfolkSpecies;
            var id = ids.Count > 0 ? ids[index % ids.Count] : "kangaroo";
            var mesh = TownsfolkLooks.BuildMesh(id);
            var material = new Material(TownsfolkLooks.LitShader) { name = "Townsfolk fur " + id + "_AI", enableInstancing = true, color = TownsfolkLooks.FurColour(id) };
            material.SetColor("_BaseColor", TownsfolkLooks.FurColour(id));
            built = (mesh, new RenderParams(material) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true });
            _species[index] = built;
            return built;
        }

        private RenderParams Clothes(string role)
        {
            if (_clothes.TryGetValue(role, out var p)) return p;
            var colour = TownsfolkLooks.ClothesColour(role);
            var material = new Material(TownsfolkLooks.LitShader) { name = "Townsfolk clothes " + role + "_AI", enableInstancing = true, color = colour };
            material.SetColor("_BaseColor", colour);
            p = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true };
            _clothes[role] = p;
            return p;
        }
    }

    /// <summary>Placeholder townsfolk and wild animals (ticket 171): simple shapes put together in code, named with an "_AI" suffix.</summary>
    public static class TownsfolkLooks
    {
        public static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        public static Color FurColour(string species) => species switch
        {
            "echidna" => new Color(0.32f, 0.25f, 0.2f),
            "emu" => new Color(0.36f, 0.32f, 0.28f),
            _ => PetLooks.Colour(species),
        };

        public static Color ClothesColour(string role) => role switch
        {
            TownsfolkRoles.Farmer => new Color(0.45f, 0.55f, 0.25f),
            TownsfolkRoles.Fisher => new Color(0.25f, 0.4f, 0.6f),
            TownsfolkRoles.Woodcutter => new Color(0.55f, 0.3f, 0.2f),
            TownsfolkRoles.Miner => new Color(0.4f, 0.4f, 0.42f),
            TownsfolkRoles.Shopkeeper => new Color(0.5f, 0.3f, 0.55f),
            TownsfolkRoles.QuestGiver => new Color(0.85f, 0.7f, 0.3f),
            _ => new Color(0.78f, 0.7f, 0.55f),
        };

        /// <summary>An upright animal-folk about 1.5 m tall, standing at its origin and facing +Z: submesh 0 its clothes (the body), 1 its fur.</summary>
        public static Mesh BuildMesh(string species)
        {
            var tall = species == "kangaroo" || species == "emu" ? 1.15f : species == "wombat" || species == "echidna" || species == "quokka" ? 0.88f : 1f;
            var parts = new List<(PrimitiveType shape, Vector3 at, Vector3 scale, Vector3 angles, int sub)>
            {
                (PrimitiveType.Capsule, new Vector3(0f, 0.62f * tall, 0f), new Vector3(0.5f, 0.55f * tall, 0.42f), Vector3.zero, 0), // body, clothed
                (PrimitiveType.Sphere, new Vector3(0f, 1.3f * tall, 0.04f), new Vector3(0.36f, 0.34f, 0.36f), Vector3.zero, 1), // head
                (PrimitiveType.Sphere, new Vector3(0f, 1.25f * tall, 0.22f), new Vector3(0.16f, 0.12f, 0.2f), Vector3.zero, 1), // snout
                (PrimitiveType.Capsule, new Vector3(-0.3f, 0.75f * tall, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0f, 0f, 10f), 1), // arms
                (PrimitiveType.Capsule, new Vector3(0.3f, 0.75f * tall, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0f, 0f, -10f), 1),
            };
            switch (species)
            {
                case "koala":
                    parts.Add((PrimitiveType.Sphere, new Vector3(-0.2f, 1.45f * tall, 0f), new Vector3(0.2f, 0.18f, 0.08f), Vector3.zero, 1));
                    parts.Add((PrimitiveType.Sphere, new Vector3(0.2f, 1.45f * tall, 0f), new Vector3(0.2f, 0.18f, 0.08f), Vector3.zero, 1));
                    break;
                case "cockatoo":
                case "emu":
                    parts.Add((PrimitiveType.Capsule, new Vector3(0f, 1.52f * tall, -0.02f), new Vector3(0.06f, 0.14f, 0.06f), new Vector3(-20f, 0f, 0f), 1)); // crest
                    break;
                case "platypus":
                    parts.Add((PrimitiveType.Cube, new Vector3(0f, 1.24f * tall, 0.3f), new Vector3(0.2f, 0.05f, 0.2f), Vector3.zero, 1)); // bill
                    break;
                default:
                    parts.Add((PrimitiveType.Capsule, new Vector3(-0.1f, 1.5f * tall, 0f), new Vector3(0.07f, 0.13f, 0.05f), new Vector3(0f, 0f, 12f), 1)); // ears
                    parts.Add((PrimitiveType.Capsule, new Vector3(0.1f, 1.5f * tall, 0f), new Vector3(0.07f, 0.13f, 0.05f), new Vector3(0f, 0f, -12f), 1));
                    break;
            }
            if (species == "kangaroo" || species == "quokka" || species == "tasmanian-devil")
                parts.Add((PrimitiveType.Capsule, new Vector3(0f, 0.3f, -0.35f), new Vector3(0.14f, 0.35f, 0.14f), new Vector3(-55f, 0f, 0f), 1)); // tail
            return Combine("Townsfolk " + species + "_AI", parts);
        }

        /// <summary>One mesh from primitive parts, each in its own submesh's list.</summary>
        public static Mesh Combine(string name, List<(PrimitiveType shape, Vector3 at, Vector3 scale, Vector3 angles, int sub)> parts)
        {
            var subs = 0;
            foreach (var p in parts) subs = Mathf.Max(subs, p.sub + 1);
            var combines = new List<CombineInstance>[subs];
            for (var s = 0; s < subs; s++) combines[s] = new List<CombineInstance>();
            foreach (var p in parts)
                combines[p.sub].Add(new CombineInstance { mesh = PrimitiveMesh(p.shape), transform = Matrix4x4.TRS(p.at, Quaternion.Euler(p.angles), p.scale) });
            var perSub = new CombineInstance[subs];
            for (var s = 0; s < subs; s++)
            {
                var m = new Mesh();
                m.CombineMeshes(combines[s].ToArray(), true, true);
                perSub[s] = new CombineInstance { mesh = m, transform = Matrix4x4.identity };
            }
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(perSub, false, false);
            foreach (var c in perSub) Object.Destroy(c.mesh);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static readonly Dictionary<PrimitiveType, Mesh> Primitives = new Dictionary<PrimitiveType, Mesh>();

        private static Mesh PrimitiveMesh(PrimitiveType shape)
        {
            if (Primitives.TryGetValue(shape, out var mesh) && mesh != null) return mesh;
            var go = GameObject.CreatePrimitive(shape);
            mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            Primitives[shape] = mesh;
            return mesh;
        }

        /// <summary>
        /// Dresses an enemy view as a wild animal (ticket 171): its capsule hidden and a four-legged animal or a bird built in its place, so its hit
        /// flash and defeat still work on the body it hangs from. A bird is drawn in the air above where it is.
        /// </summary>
        public static void DressAsAnimal(EnemyView view, AnimalDefinition animal)
        {
            var body = view.GetComponentInChildren<Renderer>();
            if (body == null || animal == null) return;
            body.enabled = false;
            var look = new GameObject(animal.Id + "_AI");
            look.transform.SetParent(body.transform, false);
            var parent = body.transform.lossyScale;
            look.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, parent.x), 1f / Mathf.Max(0.01f, parent.y), 1f / Mathf.Max(0.01f, parent.z));
            look.transform.position = view.transform.position + (animal.Flies ? Vector3.up * 5f : Vector3.zero);
            var colour = AnimalColour(animal.Id);
            var h = animal.Height;
            void Part(PrimitiveType shape, Vector3 at, Vector3 scale, Color c, Vector3? angles = null)
            {
                var part = GameObject.CreatePrimitive(shape);
                part.name = "Part_AI";
                Object.Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(look.transform, false);
                part.transform.localPosition = at;
                part.transform.localScale = scale;
                part.transform.localEulerAngles = angles ?? Vector3.zero;
                part.GetComponent<Renderer>().material.color = c;
            }
            if (animal.Flies)
            {
                Part(PrimitiveType.Capsule, Vector3.zero, new Vector3(0.2f, 0.25f, 0.2f), colour, new Vector3(90f, 0f, 0f));
                Part(PrimitiveType.Cube, Vector3.zero, new Vector3(1.1f, 0.03f, 0.3f), Color.Lerp(colour, Color.black, 0.2f));
                Part(PrimitiveType.Sphere, new Vector3(0f, 0.05f, 0.25f), Vector3.one * 0.14f, colour);
                look.AddComponent<Circling>();
                return;
            }
            var legs = h * 0.45f;
            var bodyLength = animal.Id == "hare" ? 0.45f : animal.Id == "deer" ? 1.2f : 1f;
            var bodyFat = animal.Id == "sheep" ? 0.7f : animal.Id == "hare" ? 0.3f : animal.Id == "boar" ? 0.6f : 0.5f;
            Part(PrimitiveType.Capsule, new Vector3(0f, legs + bodyFat * 0.45f, 0f), new Vector3(bodyFat, bodyLength * 0.5f, bodyFat), colour, new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Sphere, new Vector3(0f, legs + bodyFat * 0.7f, bodyLength * 0.55f), Vector3.one * Mathf.Max(0.2f, bodyFat * 0.55f), Color.Lerp(colour, Color.black, 0.15f));
            foreach (var x in new[] { -0.18f, 0.18f })
            foreach (var z in new[] { -bodyLength * 0.3f, bodyLength * 0.3f })
                Part(PrimitiveType.Cylinder, new Vector3(x * bodyFat * 2f, legs / 2f, z), new Vector3(0.08f, legs / 2f, 0.08f), Color.Lerp(colour, Color.black, 0.35f));
            switch (animal.Id)
            {
                case "goat":
                case "deer":
                    foreach (var x in new[] { -0.08f, 0.08f })
                        Part(PrimitiveType.Capsule, new Vector3(x, legs + bodyFat + 0.25f, bodyLength * 0.55f), new Vector3(0.04f, 0.18f, 0.04f), new Color(0.85f, 0.8f, 0.7f), new Vector3(-25f, 0f, x * 200f));
                    break;
                case "boar":
                    foreach (var x in new[] { -0.08f, 0.08f })
                        Part(PrimitiveType.Capsule, new Vector3(x, legs + 0.15f, bodyLength * 0.75f), new Vector3(0.03f, 0.08f, 0.03f), new Color(0.95f, 0.92f, 0.85f), new Vector3(60f, 0f, 0f));
                    break;
                case "hare":
                    foreach (var x in new[] { -0.05f, 0.05f })
                        Part(PrimitiveType.Capsule, new Vector3(x, legs + 0.35f, bodyLength * 0.5f), new Vector3(0.05f, 0.16f, 0.03f), colour);
                    break;
            }
        }

        public static Color AnimalColour(string id) => id switch
        {
            "sheep" => new Color(0.92f, 0.9f, 0.84f),
            "goat" => new Color(0.55f, 0.45f, 0.35f),
            "boar" => new Color(0.3f, 0.25f, 0.22f),
            "deer" => new Color(0.6f, 0.4f, 0.25f),
            "hare" => new Color(0.65f, 0.55f, 0.4f),
            "gull" => new Color(0.95f, 0.95f, 0.95f),
            "hawk" => new Color(0.45f, 0.35f, 0.25f),
            _ => new Color(0.6f, 0.55f, 0.5f),
        };

        /// <summary>A bird's slow circle over where it is.</summary>
        private sealed class Circling : MonoBehaviour
        {
            private Vector3 _centre;
            private float _phase;

            private void Start()
            {
                _centre = transform.localPosition;
                _phase = transform.position.x * 0.37f + transform.position.z * 0.11f;
            }

            private void Update()
            {
                var t = Time.time * 0.6f + _phase;
                transform.localPosition = _centre + new Vector3(Mathf.Cos(t) * 3f, Mathf.Sin(t * 1.7f) * 0.5f, Mathf.Sin(t) * 3f);
                transform.localRotation = Quaternion.Euler(0f, -t * Mathf.Rad2Deg, Mathf.Sin(t) * 15f);
            }
        }
    }
}
