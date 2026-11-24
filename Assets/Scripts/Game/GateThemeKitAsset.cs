using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>The small things a theme kit scatters round a room's edges (ticket 77): placeholder shapes made in code, no collision.</summary>
    public enum KitProp : byte { Torch, BonePile, Stalagmite, Mushroom, Banner }

    /// <summary>
    /// A dungeon theme kit (ticket 77): the look of a gate's floors, walls, doorways and room features, and the props along its walls. A gate names one
    /// kit, so the same room piece looks different under different kits, and changing a gate's kit is that one field. Flat colours only (ADR 0002); the
    /// shapes and materials are made in code at run time and named with the AI suffix.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Gate Theme Kit", fileName = "NewThemeKit")]
    public sealed class GateThemeKitAsset : ScriptableObject
    {
        [System.Serializable]
        public struct Prop
        {
            public KitProp kind;
            [Min(0), Tooltip("How many in each room")] public int perRoom;
        }

        [SerializeField, Tooltip("Stable, unique id; a gate names its kit by it")] private string id = "";
        [SerializeField] private string displayName = "";

        [Header("Rooms")]
        [SerializeField] private Color floor = new Color(0.35f, 0.35f, 0.38f);
        [SerializeField] private Color wall = new Color(0.22f, 0.22f, 0.25f);
        [SerializeField, Tooltip("The floor of the ways between rooms")] private Color doorway = new Color(0.3f, 0.3f, 0.33f);

        [Header("Room features (ticket 76)")]
        [SerializeField, Tooltip("Pillars and low walls")] private Color cover = new Color(0.45f, 0.45f, 0.5f);
        [SerializeField, Tooltip("Ledges and stairs")] private Color raised = new Color(0.55f, 0.5f, 0.42f);
        [SerializeField] private Color chest = new Color(0.7f, 0.5f, 0.2f);

        [Header("Props along the walls")]
        [SerializeField] private Prop[] props = new Prop[0];

        public string Id => id;
        public string DisplayName => displayName;
        public Color Floor => floor;
        public Color Wall => wall;
        public Color Doorway => doorway;
        public Color Cover => cover;
        public Color Raised => raised;
        public Color Chest => chest;
        public System.Collections.Generic.IReadOnlyList<Prop> Props => props ?? new Prop[0];

        /// <summary>For editor tooling that creates kits in code.</summary>
        public void Set(string kitId, string name, Color floorColour, Color wallColour, Color doorwayColour, Color coverColour, Color raisedColour, Color chestColour, Prop[] kitProps)
        {
            id = kitId;
            displayName = name;
            floor = floorColour;
            wall = wallColour;
            doorway = doorwayColour;
            cover = coverColour;
            raised = raisedColour;
            chest = chestColour;
            props = kitProps ?? new Prop[0];
        }
    }
}
