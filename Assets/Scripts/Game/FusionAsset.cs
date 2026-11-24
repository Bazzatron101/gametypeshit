using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one scroll fusion (ticket 132): two scrolls and a catalyst make a third scroll.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Fusion", fileName = "NewFusion")]
    public sealed class FusionAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id. Saves record found fusions by it.")] private string id = "";
        [SerializeField] private ScrollDefinitionAsset scrollA;
        [SerializeField] private ScrollDefinitionAsset scrollB;
        [SerializeField, Tooltip("A dungeon material, used up")] private MaterialDefinitionAsset catalyst;
        [SerializeField, Tooltip("The scroll it makes, with its own lock")] private ScrollDefinitionAsset result;

        public string Id => id;
        public ScrollDefinitionAsset ScrollA => scrollA;
        public ScrollDefinitionAsset ScrollB => scrollB;
        public MaterialDefinitionAsset Catalyst => catalyst;
        public ScrollDefinitionAsset Result => result;

        public FusionDefinition ToDefinition() => new FusionDefinition
        {
            Id = id,
            ScrollAId = scrollA != null ? scrollA.Id : "",
            ScrollBId = scrollB != null ? scrollB.Id : "",
            CatalystId = catalyst != null ? catalyst.Id : "",
            ResultScrollId = result != null ? result.Id : "",
        };

        /// <summary>For editor tooling that creates fusions in code.</summary>
        public void Set(string fusionId, ScrollDefinitionAsset a, ScrollDefinitionAsset b, MaterialDefinitionAsset material, ScrollDefinitionAsset made)
        {
            id = fusionId;
            scrollA = a;
            scrollB = b;
            catalyst = material;
            result = made;
        }
    }
}
