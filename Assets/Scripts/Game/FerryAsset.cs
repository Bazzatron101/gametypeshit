using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one ferry to an island group (ticket 125, ADR 0036): where its two docks are, and which region must be open before it sails.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Ferry", fileName = "NewFerry")]
    public sealed class FerryAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField, Tooltip("The main island's end")] private string portName = "";
        [SerializeField] private Vector3 port;
        [SerializeField, Tooltip("The island's end")] private string harbourName = "";
        [SerializeField] private Vector3 harbour;
        [SerializeField, Min(2f), Tooltip("How close counts as being at a dock")] private float radius = 6f;
        [SerializeField, Tooltip("The region that must be open before it sails (greenmarch, riftlands...); empty: always")] private string openRegion = "";

        public string Id => id;

        public FerryDefinition ToDefinition() => new FerryDefinition
        {
            Id = id, Name = displayName, PortName = portName, HarbourName = harbourName,
            Port = new Vec3(port.x, 0f, port.z), Harbour = new Vec3(harbour.x, 0f, harbour.z), Radius = radius,
            OpenRegionId = string.IsNullOrEmpty(openRegion) ? null : openRegion,
        };

        /// <summary>For editor tooling that creates ferries in code.</summary>
        public void Set(string ferryId, string name, string fromName, Vector3 from, string toName, Vector3 to, string region)
        {
            id = ferryId; displayName = name; portName = fromName; port = from; harbourName = toName; harbour = to; openRegion = region ?? "";
        }
    }
}
