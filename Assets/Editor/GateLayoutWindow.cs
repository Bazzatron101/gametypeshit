using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Hunter System &gt; Gate Layout (ticket 74): a gate seen from above while you edit it. It shows rooms (labelled, side
    /// rooms tinted, turned ones marked), doorways, spawns coloured by race, bosses, checkpoints and the entrance. Problems
    /// from the content check are listed underneath, and the rooms they are about are outlined in red. It follows the
    /// gate selected in the Project window and redraws as its assets change. Click a room to find its piece and
    /// encounter. Scroll to zoom, drag to pan. Editor only.
    /// </summary>
    public sealed class GateLayoutWindow : EditorWindow
    {
        private static readonly Color Background = new Color(0.13f, 0.13f, 0.14f);
        private static readonly Color RoomFill = new Color(0.36f, 0.38f, 0.42f);
        private static readonly Color SideRoomFill = new Color(0.30f, 0.36f, 0.50f);
        private static readonly Color UnplacedFill = new Color(0.40f, 0.20f, 0.20f);
        private static readonly Color DoorwayFill = new Color(0.55f, 0.57f, 0.60f);
        private static readonly Color RoomEdge = new Color(0.08f, 0.08f, 0.09f);
        private static readonly Color ProblemEdge = new Color(0.95f, 0.25f, 0.20f);
        private static readonly Color HoverEdge = new Color(1f, 0.85f, 0.3f);
        private static readonly Color CheckpointColor = new Color(0.35f, 0.9f, 0.45f);
        private static readonly Color EntranceColor = new Color(1f, 0.85f, 0.3f);

        [SerializeField] private GateDefinitionAsset gate;
        [SerializeField] private bool followSelection = true;
        [SerializeField] private float zoom = 1f;
        [SerializeField] private Vector2 pan;
        private Vector2 _problemsScroll;
        private int _hovered = -1;

        [MenuItem("Hunter System/Gate Layout")]
        public static void Open() => GetWindow<GateLayoutWindow>("Gate Layout").Show();

        /// <summary>Opens the window on <paramref name="asset"/>.</summary>
        public static GateLayoutWindow ShowGate(GateDefinitionAsset asset)
        {
            var window = GetWindow<GateLayoutWindow>("Gate Layout");
            window.gate = asset;
            window.Repaint();
            return window;
        }

        public GateDefinitionAsset Gate => gate;

        private void OnEnable()
        {
            wantsMouseMove = true;
            Selection.selectionChanged += FollowSelection;
            Undo.undoRedoPerformed += Repaint;
            FollowSelection();
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= FollowSelection;
            Undo.undoRedoPerformed -= Repaint;
        }

        // Ten times a second while the window is open: edits in the Inspector show without saving.
        private void OnInspectorUpdate() => Repaint();

        private void FollowSelection()
        {
            if (!followSelection || !(Selection.activeObject is GateDefinitionAsset selected) || selected == gate) return;
            gate = selected;
            pan = Vector2.zero;
            zoom = 1f;
            Repaint();
        }

        private int _floor;
        private uint _seed; // which roll of a shuffled gate is drawn (ticket 78)

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var picked = (GateDefinitionAsset)EditorGUILayout.ObjectField(gate, typeof(GateDefinitionAsset), false, GUILayout.Width(260f));
                if (picked != gate)
                {
                    gate = picked;
                    pan = Vector2.zero;
                    zoom = 1f;
                }
                followSelection = GUILayout.Toggle(followSelection, "Follow selection", EditorStyles.toolbarButton);
                if (GUILayout.Button("Fit", EditorStyles.toolbarButton)) { pan = Vector2.zero; zoom = 1f; }
                GUILayout.FlexibleSpace();
                GUILayout.Label("Click a room to find its piece. Scroll to zoom, drag to pan.", EditorStyles.miniLabel);
            }

            if (gate == null)
            {
                EditorGUILayout.HelpBox("Pick a gate, or select one in the Project window.", MessageType.Info);
                return;
            }

            GatePicture picture;
            if (_floor >= gate.FloorCount) _floor = 0;
            if (gate.FloorCount > 1) // ticket 117: one floor at a time
                _floor = GUILayout.Toolbar(_floor, Enumerable.Range(1, gate.FloorCount).Select(f => $"Floor {f}").ToArray());
            if (gate.Shuffled)
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    GUILayout.Label($"Shuffled gate: layout for seed {_seed}", EditorStyles.miniLabel);
                    if (GUILayout.Button("Roll another layout", EditorStyles.toolbarButton, GUILayout.Width(130f))) _seed = (uint)new System.Random().Next(1, int.MaxValue);
                    if (GUILayout.Button("Sample (seed 0)", EditorStyles.toolbarButton, GUILayout.Width(100f))) _seed = 0u;
                }
            try { picture = GatePicture.Of(gate, _floor, gate.Shuffled ? _seed : (uint?)null); }
            catch (System.Exception e)
            {
                EditorGUILayout.HelpBox($"This gate cannot be drawn: {e.Message}", MessageType.Error);
                return;
            }

            var problemsHeight = picture.Problems.Count == 0 ? 24f : Mathf.Min(140f, 22f + 18f * picture.Problems.Count);
            var area = GUILayoutUtility.GetRect(10f, 10000f, 10f, 10000f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            area.height = Mathf.Max(40f, area.height - problemsHeight);
            Draw(area, picture);

            GUILayout.BeginArea(new Rect(area.x, area.yMax, area.width, problemsHeight));
            if (picture.Problems.Count == 0)
            {
                GUILayout.Label($"{gate.DisplayName}: no problems. {(picture.IsStraightLine ? "A straight line (no doorways)." : $"{picture.Rooms.Count} rooms, {picture.Doorways.Count} doorways.")}", EditorStyles.miniBoldLabel);
            }
            else
            {
                GUILayout.Label($"{picture.Problems.Count} problem(s): the content check will fail this gate", EditorStyles.miniBoldLabel);
                _problemsScroll = GUILayout.BeginScrollView(_problemsScroll);
                foreach (var problem in picture.Problems) EditorGUILayout.HelpBox(problem, MessageType.Error);
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }

        private void Draw(Rect area, GatePicture picture)
        {
            EditorGUI.DrawRect(area, Background);
            var bounds = picture.Bounds;
            if (!bounds.HasValue) return;
            var b = bounds.Value;
            var width = Mathf.Max(1f, b.MaxX - b.MinX);
            var depth = Mathf.Max(1f, b.MaxZ - b.MinZ);
            var scale = 0.9f * Mathf.Min(area.width / width, area.height / depth) * zoom;
            var middle = new Vector2((b.MinX + b.MaxX) / 2f, (b.MinZ + b.MaxZ) / 2f);

            // +X is right, +Z (away from the entrance) is up.
            Vector2 Screen(float x, float z) => area.center + pan + new Vector2((x - middle.x) * scale, -(z - middle.y) * scale);
            Rect ScreenRect(RoomRect r)
            {
                var a = Screen(r.MinX, r.MaxZ);
                var c = Screen(r.MaxX, r.MinZ);
                return Rect.MinMaxRect(a.x, a.y, c.x, c.y);
            }

            HandleInput(area, picture, ScreenRect);

            GUI.BeginClip(area);
            var offset = -area.position;
            Rect Local(Rect r) => new Rect(r.position + offset, r.size);
            Vector3 Point(Vec3 p) => (Vector3)(Screen(p.X, p.Z) + offset);

            foreach (var doorway in picture.Doorways)
            {
                var r = Local(ScreenRect(doorway));
                if (r.width < 1f) r.width = 1f;
                if (r.height < 1f) r.height = 1f;
                EditorGUI.DrawRect(r, DoorwayFill);
            }

            var label = new GUIStyle(EditorStyles.whiteMiniLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            foreach (var room in picture.Rooms)
            {
                var r = Local(ScreenRect(room.Rect));
                var fill = !room.Placed ? UnplacedFill : room.SideRoom ? SideRoomFill : RoomFill;
                var edge = room.Index == _hovered ? HoverEdge : room.HasProblem ? ProblemEdge : RoomEdge;
                Handles.DrawSolidRectangleWithOutline(r, fill, edge);
                if (room.Shaped != null) // the floor inside the box (ticket 75), over a dimmed box
                {
                    EditorGUI.DrawRect(r, new Color(0f, 0f, 0f, 0.35f));
                    if (room.Shaped.IsRound)
                    {
                        Handles.color = fill;
                        Handles.DrawSolidDisc(Point(room.Shaped.Centre), Vector3.forward, room.Shaped.Radius * scale);
                    }
                    else foreach (var part in room.Shaped.Rects) Handles.DrawSolidRectangleWithOutline(Local(ScreenRect(part)), fill, edge);
                }
                if (room.HasProblem) Handles.DrawSolidRectangleWithOutline(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), Color.clear, edge);

                var text = room.Name;
                if (room.Encounter != null) text += $"\n{room.Encounter.name}";
                if (room.Turned) text += "\n(turned)";
                if (room.SideRoom) text += "\n(side room)";
                if (!room.Placed) text += "\n(not placed)";
                if (r.width > 40f && r.height > 24f) GUI.Label(r, text, label);
            }

            foreach (var feature in picture.Features) // cover, traps, chests, ledges and stairs (ticket 76)
            {
                switch (feature.Kind)
                {
                    case RoomFeatureKind.Cover:
                        Handles.color = new Color(0.6f, 0.6f, 0.65f);
                        Handles.DrawSolidDisc(Point(feature.At), Vector3.forward, Mathf.Max(3f, feature.Radius * scale));
                        break;
                    case RoomFeatureKind.Trap:
                        Handles.color = new Color(0.95f, 0.3f, 0.2f);
                        Handles.DrawWireDisc(Point(feature.At), Vector3.forward, Mathf.Max(4f, feature.Radius * scale));
                        Handles.DrawLine(Point(feature.At) + new Vector3(-4f, -4f), Point(feature.At) + new Vector3(4f, 4f));
                        Handles.DrawLine(Point(feature.At) + new Vector3(-4f, 4f), Point(feature.At) + new Vector3(4f, -4f));
                        break;
                    case RoomFeatureKind.Chest:
                        EditorGUI.DrawRect(new Rect(Point(feature.At).x - 4f, Point(feature.At).y - 3f, 8f, 6f), new Color(0.95f, 0.8f, 0.2f));
                        break;
                    default: // a ledge or stairs: an outline in tan, stairs with a line across them
                        var fr = Local(ScreenRect(feature.Rect));
                        Handles.DrawSolidRectangleWithOutline(fr, new Color(0.7f, 0.6f, 0.4f, 0.25f), new Color(0.8f, 0.7f, 0.45f));
                        if (feature.Kind == RoomFeatureKind.Stairs) Handles.DrawLine(new Vector3(fr.x, fr.center.y), new Vector3(fr.xMax, fr.center.y));
                        break;
                }
            }
            foreach (var checkpoint in picture.Checkpoints)
            {
                Handles.color = CheckpointColor;
                Handles.DrawWireDisc(Point(checkpoint), Vector3.forward, Mathf.Max(4f, picture.CheckpointRadius * scale));
                Handles.DrawSolidDisc(Point(checkpoint), Vector3.forward, 3f);
            }

            foreach (var spawn in picture.Spawns) DrawMark(spawn, Point(spawn.At), Mathf.Max(3f, 0.45f * scale), false);
            foreach (var boss in picture.Bosses) DrawMark(boss, Point(boss.At), Mathf.Max(6f, 1.2f * scale), true);

            if (picture.Entrance.HasValue)
            {
                var at = Point(picture.Entrance.Value);
                Handles.color = EntranceColor;
                Handles.DrawAAConvexPolygon(at + new Vector3(0f, -8f), at + new Vector3(-6f, 4f), at + new Vector3(6f, 4f));
                GUI.Label(new Rect(at.x - 40f, at.y + 4f, 80f, 16f), "entrance", new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.UpperCenter, normal = { textColor = EntranceColor } });
            }
            Handles.color = Color.white;
            GUI.EndClip();
        }

        private static void DrawMark(GatePicture.Mark mark, Vector3 at, float radius, bool boss)
        {
            Handles.color = mark.Color;
            Handles.DrawSolidDisc(at, Vector3.forward, radius);
            Handles.color = mark.Outside ? ProblemEdge : boss ? Color.black : RoomEdge;
            Handles.DrawWireDisc(at, Vector3.forward, radius + (mark.Outside ? 2f : 0.5f));
            if (boss) GUI.Label(new Rect(at.x - 60f, at.y + radius + 1f, 120f, 16f), $"BOSS: {mark.Name}", new GUIStyle(EditorStyles.whiteMiniLabel) { alignment = TextAnchor.UpperCenter });
        }

        private void HandleInput(Rect area, GatePicture picture, System.Func<RoomRect, Rect> screenRect)
        {
            var e = Event.current;
            if (!area.Contains(e.mousePosition)) return;
            switch (e.type)
            {
                case EventType.ScrollWheel:
                    zoom = Mathf.Clamp(zoom * (e.delta.y > 0f ? 0.9f : 1.1f), 0.2f, 8f);
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    pan += e.delta;
                    e.Use();
                    break;
                case EventType.MouseMove:
                    var over = picture.Rooms.LastOrDefault(r => screenRect(r.Rect).Contains(e.mousePosition));
                    var hovered = over?.Index ?? -1;
                    if (hovered != _hovered) { _hovered = hovered; Repaint(); }
                    break;
                case EventType.MouseDown when e.button == 0 && e.clickCount == 1:
                    var clicked = picture.Rooms.LastOrDefault(r => screenRect(r.Rect).Contains(e.mousePosition));
                    if (clicked == null) break;
                    if (clicked.Piece != null) EditorGUIUtility.PingObject(clicked.Piece);
                    if (clicked.Encounter != null) EditorGUIUtility.PingObject(clicked.Encounter);
                    break;
            }
        }
    }
}
