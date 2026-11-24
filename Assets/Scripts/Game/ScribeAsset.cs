using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one scribe (ticket 132): where they stand and how close a hunter must be.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Scribe", fileName = "NewScribe")]
    public sealed class ScribeAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private Vector3 position;
        [SerializeField, Min(0.5f), Tooltip("How close a player stands to use them")] private float radius = 2.5f;

        public string Id => id;

        public ScribeDefinition ToDefinition() => new ScribeDefinition { Id = id, Name = displayName, Position = new Vec3(position.x, 0f, position.z), Radius = radius };

        /// <summary>For editor tooling that creates scribes in code.</summary>
        public void Set(string scribeId, string scribeName, Vector3 at, float reach)
        {
            id = scribeId;
            displayName = scribeName;
            position = at;
            radius = reach;
        }
    }
}
