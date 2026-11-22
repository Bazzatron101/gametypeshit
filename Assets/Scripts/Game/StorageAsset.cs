using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one storage chest (ticket 144): where it stands and how close a hunter must be.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Storage Chest", fileName = "NewChest")]
    public sealed class StorageAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private Vector3 position;
        [SerializeField, Min(0.5f), Tooltip("How close a player stands to use it")] private float radius = 2.5f;

        public string Id => id;

        public StorageDefinition ToDefinition() => new StorageDefinition
        {
            Id = id, Name = displayName, Position = new Vec3(position.x, 0f, position.z), Radius = radius,
        };

        /// <summary>For editor tooling that creates chests in code.</summary>
        public void Set(string chestId, string chestName, Vector3 at, float reach)
        {
            id = chestId;
            displayName = chestName;
            position = at;
            radius = reach;
        }
    }
}
