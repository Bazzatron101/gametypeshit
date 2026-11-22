using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one camping kit (ticket 119): wears each camp; a trader repairs it for gold.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Camping Gear", fileName = "NewCampingGear")]
    public sealed class CampingGearAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField, Range(1, 100), Tooltip("Condition points lost each camp (100 is new). Better kits wear more slowly")] private int wearPerCamp = 10;
        [SerializeField, Min(0), Tooltip("Gold to repair one point of condition")] private int repairCostPerPoint = 1;
        [SerializeField, Min(0), Tooltip("Gold a store asks for a new one")] private int price = 100;

        public string Id => id;

        public CampingGearDefinition ToDefinition() => new CampingGearDefinition
        {
            Id = id, Name = displayName, WearPerCamp = wearPerCamp, RepairCostPerPoint = repairCostPerPoint, Price = price,
        };

        /// <summary>For editor tooling that creates camping gear in code.</summary>
        public void Set(string kitId, string name, int wear, int repairCost, int gold)
        {
            id = kitId;
            displayName = name;
            wearPerCamp = wear;
            repairCostPerPoint = repairCost;
            price = gold;
        }
    }
}
