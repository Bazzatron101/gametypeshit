using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one food (ticket 119): bought at stores, kept forever, spent at camp as rations.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Food", fileName = "NewFood")]
    public sealed class FoodAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField, Min(1), Tooltip("How many rations one item counts as")] private int rations = 1;
        [SerializeField, Min(0), Tooltip("Gold a store asks for one")] private int price = 10;

        public string Id => id;

        public FoodDefinition ToDefinition() => new FoodDefinition { Id = id, Name = displayName, Rations = rations, Price = price };

        /// <summary>For editor tooling that creates food in code.</summary>
        public void Set(string foodId, string name, int rationCount, int gold)
        {
            id = foodId;
            displayName = name;
            rations = rationCount;
            price = gold;
        }
    }
}
