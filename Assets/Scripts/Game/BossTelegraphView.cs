using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Draws a boss's telegraph on the floor (ticket 18): the exact area its attack will hit, from
    /// the moment the attack starts until it lands, filling up as the hit approaches. An arc for a
    /// sweep, a disc for a slam, a lane for a charge. A travelling sweep (ticket 60) also shows its
    /// hit as a bright blade with an arrow: at the arc's starting end, pointing the way it will go,
    /// during the windup, then moving round with the hit, the ground it has passed filled in behind.
    /// Read from the world's state rather than from
    /// events, so the host, a guest and a late joiner all see the same marks at the same time.
    /// </summary>
    public sealed class BossTelegraphView : MonoBehaviour
    {
        private const float Lift = 0.04f;
        private const int ArcSegments = 32;

        [SerializeField] private Material areaMaterial;
        [SerializeField] private Material fillMaterial;
        [SerializeField, Tooltip("A travelling sweep's hit: where it starts, which way it goes, where it is now")] private Material edgeMaterial;

        private SimulationRunner _runner;
        private readonly Dictionary<EnemyId, Telegraph> _shown = new Dictionary<EnemyId, Telegraph>();
        private readonly List<EnemyId> _gone = new List<EnemyId>();

        private sealed class Telegraph
        {
            public GameObject Root;
            public MeshFilter Area, Fill, Edge;
            public BossAttackDefinition For;
            /// <summary>A travelling sweep's ground passed so far, rebuilt as the hit moves.</summary>
            public Mesh Swept;
            public float SweptTo = float.NaN;
        }

        /// <summary>How many telegraphs are on the floor now (for tests).</summary>
        public int ShownCount
        {
            get
            {
                var count = 0;
                foreach (var t in _shown.Values) if (t.Root.activeSelf) count++;
                return count;
            }
        }

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void LateUpdate()
        {
            var world = _runner != null ? _runner.World : null;
            foreach (var telegraph in _shown.Values) telegraph.Root.SetActive(false);
            if (world == null) return;

            foreach (var id in world.EnemyIds)
            {
                var enemy = world.GetEnemy(id);
                var attack = enemy.CurrentBossAttack;
                if (attack == null || enemy.IsDefeated) continue; // a running charge stays marked: its lane is still dangerous
                if (!_shown.TryGetValue(id, out var telegraph)) _shown[id] = telegraph = Create(id);
                Show(telegraph, enemy, attack, world);
            }

            _gone.Clear();
            foreach (var id in _shown.Keys) if (!world.HasEnemy(id)) _gone.Add(id);
            foreach (var id in _gone)
            {
                if (_shown[id].Swept != null) Destroy(_shown[id].Swept);
                Destroy(_shown[id].Root);
                _shown.Remove(id);
            }
        }

        private Telegraph Create(EnemyId id)
        {
            var root = new GameObject($"Telegraph (enemy {id.Value})");
            root.transform.SetParent(transform, worldPositionStays: false);
            return new Telegraph
            {
                Root = root, Area = Part(root, "Area", areaMaterial, Lift), Fill = Part(root, "Fill", fillMaterial, Lift * 2f),
                Edge = Part(root, "Sweep Edge", EdgeMaterial(), Lift * 3f),
            };
        }

        private Material _edgeFallback;

        /// <summary>The edge's material, or (in a scene built before ticket 60) a bright copy of the fill's.</summary>
        private Material EdgeMaterial()
        {
            if (edgeMaterial != null) return edgeMaterial;
            if (_edgeFallback == null && fillMaterial != null) _edgeFallback = new Material(fillMaterial) { name = "Telegraph Edge", color = new Color(1f, 0.85f, 0.25f) };
            return _edgeFallback;
        }

        private static MeshFilter Part(GameObject root, string partName, Material material, float lift)
        {
            var part = new GameObject(partName);
            part.transform.SetParent(root.transform, worldPositionStays: false);
            part.transform.localPosition = new Vector3(0f, lift, 0f);
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part.AddComponent<MeshFilter>();
        }

        private static void Show(Telegraph telegraph, EnemyState enemy, BossAttackDefinition attack, SimulationWorld world)
        {
            if (telegraph.For != attack)
            {
                telegraph.For = attack;
                telegraph.Area.sharedMesh = ShapeFor(attack);
                telegraph.Fill.sharedMesh = telegraph.Area.sharedMesh;
            }

            // A charge's lane is drawn only as far as it will really run (a wall may cut it short).
            var lane = attack.Kind == BossAttackKind.Charge && attack.Range > 0f ? Mathf.Clamp01(enemy.AttackReach / attack.Range) : 1f;
            telegraph.Area.transform.localScale = new Vector3(1f, 1f, lane);

            var root = telegraph.Root.transform;
            root.gameObject.SetActive(true);
            root.position = new Vector3(enemy.AttackOrigin.X, 0f, enemy.AttackOrigin.Z);
            root.rotation = Quaternion.LookRotation(new Vector3(enemy.AttackDirection.X, 0f, enemy.AttackDirection.Z), Vector3.up);

            // The fill grows from the boss outward as the hit approaches: full means it lands now.
            var windup = attack.WindupSeconds * (enemy.IsEnraged ? enemy.Definition.Boss.EnragedTimePercent : 100) / 100f;
            var remaining = Mathf.Max(0f, (enemy.AttackLandsAtTick - world.Tick) * world.TickDelta);
            var filled = enemy.IsCharging ? 1f : windup > 0f ? Mathf.Clamp01(1f - remaining / windup) : 1f;
            telegraph.Fill.transform.localScale = attack.Kind == BossAttackKind.Charge
                ? new Vector3(1f, 1f, Mathf.Max(0.01f, filled * lane))
                : new Vector3(Mathf.Max(0.01f, filled), 1f, Mathf.Max(0.01f, filled));

            telegraph.Edge.gameObject.SetActive(attack.Travels);
            if (!attack.Travels) return;
            // Ticket 60: the blade waits at the starting end through the windup, then travels with the hit.
            var progress = enemy.SweepProgress(world.Tick);
            telegraph.Edge.sharedMesh = EdgeShape(attack.Range, attack.SweepClockwise);
            telegraph.Edge.transform.localRotation = Quaternion.Euler(0f, attack.SweepEdgeDegrees(progress), 0f);
            if (enemy.IsSweeping)
            {
                // Behind the hit, the ground it has passed; ahead, only the dim area still to come.
                if (telegraph.Swept == null) telegraph.Swept = new Mesh { name = "Telegraph Swept" };
                var to = attack.SweepEdgeDegrees(progress);
                if (!Mathf.Approximately(telegraph.SweptTo, to))
                {
                    telegraph.SweptTo = to;
                    Wedge(telegraph.Swept, attack.SweepEdgeDegrees(0f), to, attack.Range);
                }
                telegraph.Fill.sharedMesh = telegraph.Swept;
                telegraph.Fill.transform.localScale = Vector3.one;
            }
            else
            {
                telegraph.Fill.sharedMesh = telegraph.Area.sharedMesh;
                telegraph.SweptTo = float.NaN;
            }
        }

        private static readonly Dictionary<(float, bool), Mesh> Edges = new Dictionary<(float, bool), Mesh>();

        /// <summary>
        /// A travelling sweep's hit, drawn at angle 0 (rotated round the boss to where it is): a thin blade out to the
        /// sweep's reach, leaning the way it travels, and an arrowhead just past the rim pointing that way.
        /// </summary>
        private static Mesh EdgeShape(float range, bool clockwise)
        {
            if (Edges.TryGetValue((range, clockwise), out var mesh)) return mesh;
            const float BladeDegrees = 6f;
            var sign = clockwise ? 1f : -1f;
            mesh = new Mesh { name = "Telegraph Sweep Edge" };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            WedgeInto(vertices, triangles, Mathf.Min(0f, sign * BladeDegrees), Mathf.Max(0f, sign * BladeDegrees), range, 4);
            var r = Mathf.Max(0.5f, range);
            var tip = sign * Mathf.Rad2Deg * 0.8f / r;
            AddUpFacing(vertices, triangles, OnArc(0f, r + 0.1f), OnArc(0f, r + 1f), OnArc(tip, r + 0.55f));
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Edges[(range, clockwise)] = mesh;
            return mesh;
        }

        /// <summary>Fills <paramref name="mesh"/> with the floor wedge between two angles (degrees from +Z, clockwise seen from above).</summary>
        private static void Wedge(Mesh mesh, float fromDegrees, float toDegrees, float radius)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var lo = Mathf.Min(fromDegrees, toDegrees);
            var hi = Mathf.Max(fromDegrees, toDegrees);
            WedgeInto(vertices, triangles, lo, hi, radius, Mathf.Max(1, Mathf.CeilToInt(ArcSegments * (hi - lo) / 180f)));
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static void WedgeInto(List<Vector3> vertices, List<int> triangles, float lo, float hi, float radius, int segments)
        {
            var centre = vertices.Count;
            vertices.Add(Vector3.zero);
            for (var i = 0; i <= segments; i++) vertices.Add(OnArc(lo + (hi - lo) * i / segments, radius));
            for (var i = 1; i <= segments; i++) triangles.AddRange(new[] { centre, centre + i, centre + i + 1 }); // angles rising: faces up
        }

        private static Vector3 OnArc(float degrees, float radius) =>
            new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad) * radius, 0f, Mathf.Cos(degrees * Mathf.Deg2Rad) * radius);

        /// <summary>Adds a triangle wound to face up (clockwise seen from above, Unity's front face).</summary>
        private static void AddUpFacing(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            var cross = (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
            if (cross > 0f) (b, c) = (c, b);
            var first = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.AddRange(new[] { first, first + 1, first + 2 });
        }

        // Keyed by shape, not by definition object: a guest restoring snapshots gets new definition objects every time.
        private static readonly Dictionary<(BossAttackKind, float, float, float), Mesh> Shapes = new Dictionary<(BossAttackKind, float, float, float), Mesh>();

        /// <summary>The floor area <see cref="BossAttackDefinition.Covers"/> describes, as a flat mesh facing +Z from its origin.</summary>
        private static Mesh ShapeFor(BossAttackDefinition attack)
        {
            var key = (attack.Kind, attack.Range, attack.ArcDegrees, attack.Radius);
            if (Shapes.TryGetValue(key, out var mesh)) return mesh;
            mesh = new Mesh { name = $"Telegraph {attack.Kind}" };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            switch (attack.Kind)
            {
                case BossAttackKind.Charge:
                {
                    var r = attack.Radius;
                    var length = attack.Range + r;
                    vertices.AddRange(new[] { new Vector3(-r, 0f, -r), new Vector3(r, 0f, -r), new Vector3(r, 0f, length), new Vector3(-r, 0f, length) });
                    triangles.AddRange(new[] { 0, 2, 1, 0, 3, 2 });
                    break;
                }
                default:
                {
                    var full = attack.Kind == BossAttackKind.Slam;
                    var radius = full ? attack.Radius : attack.Range;
                    var half = full ? Mathf.PI : attack.ArcDegrees * Mathf.Deg2Rad / 2f;
                    vertices.Add(Vector3.zero);
                    for (var i = 0; i <= ArcSegments; i++)
                    {
                        var angle = -half + 2f * half * i / ArcSegments;
                        vertices.Add(new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius));
                    }
                    for (var i = 1; i <= ArcSegments; i++) triangles.AddRange(new[] { 0, i, i + 1 });
                    break;
                }
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Shapes[key] = mesh;
            return mesh;
        }
    }
}
