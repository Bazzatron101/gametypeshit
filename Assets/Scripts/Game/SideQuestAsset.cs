using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Authoring asset for one side quest (ticket 161, ADR 0035): who asks, where it is found, what it asks and what it gives. Its words are blank
    /// "write me" markers until the developer writes them (ADR 0009).
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Side quest", fileName = "NewSideQuest")]
    public sealed class SideQuestAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id. A world's save refers to it; never rename it once players have started it")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField, Tooltip("The guild rank it is posted at")] private string rank = "E";
        [SerializeField, Tooltip("Who asks")] private string giver = "";
        [SerializeField, Tooltip("The giver stands in the village nearest this gate's site; leave empty for a board-only quest")] private GateDefinitionAsset giverNearGate;
        [SerializeField, Tooltip("Also offered on the gate board")] private bool onBoard;
        [SerializeField, Tooltip("Offered once this gate is cleared in the world; empty: from the start")] private GateDefinitionAsset afterGate;
        [SerializeField, Tooltip("The gate to run and clear; empty for an errand only")] private GateDefinitionAsset gate;
        [SerializeField, Tooltip("A hub errand: bring this material; empty for none")] private MaterialDefinitionAsset errandMaterial;
        [SerializeField, Min(0)] private int errandCount;
        [SerializeField, Tooltip("Only the host goes in; guests stay behind and no bots come")] private bool solo;
        [SerializeField, Min(0)] private int rewardGold = 100;
        [SerializeField, Tooltip("A town that grows when it is done (a place id); empty for none")] private string rewardPlaceId = "";
        [SerializeField, Min(0)] private int rewardTownPoints;
        [SerializeField, TextArea, Tooltip("What the giver says when asking")] private string offerText = "[side quest offer: write me]";
        [SerializeField, TextArea, Tooltip("What the giver says when thanked")] private string thanksText = "[side quest thanks: write me]";

        public string Id => id;
        public string DisplayName => displayName;
        public string Giver => giver;
        public string OfferText => offerText;
        public string ThanksText => thanksText;

        public SideQuestDefinition ToDefinition() => new SideQuestDefinition
        {
            Id = id, Name = displayName, Rank = rank, Giver = giver, GiverNearGateId = giverNearGate != null ? giverNearGate.Id : null, OnBoard = onBoard,
            AfterGateId = afterGate != null ? afterGate.Id : null, GateId = gate != null ? gate.Id : null,
            ErrandMaterialId = errandMaterial != null ? errandMaterial.Id : null, ErrandCount = errandCount, Solo = solo,
            RewardGold = rewardGold, RewardPlaceId = string.IsNullOrEmpty(rewardPlaceId) ? null : rewardPlaceId, RewardTownPoints = rewardTownPoints,
        };

        /// <summary>For editor tooling: a quest made before ticket 162 has no town points; give it some. Any value the developer set stays.</summary>
        public bool FillTownPointsIfUnset(int points)
        {
            if (rewardTownPoints > 0) return false;
            rewardTownPoints = points;
            return true;
        }

        /// <summary>For editor tooling that creates side quests in code.</summary>
        public void Set(string questId, string name, string guildRank, string whoAsks, GateDefinitionAsset villageNearGate, GateDefinitionAsset after, GateDefinitionAsset toRun, int gold, int townPoints = 0)
        {
            rewardTownPoints = townPoints;
            id = questId; displayName = name; rank = guildRank; giver = whoAsks; giverNearGate = villageNearGate; afterGate = after; gate = toRun; rewardGold = gold;
        }
    }
}
