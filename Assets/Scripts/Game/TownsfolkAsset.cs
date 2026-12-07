using System;
using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The townsfolk as authored (ticket 171): the species they are drawn as, their lines by role, and their numbers. One asset, on the content.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Townsfolk", fileName = "Townsfolk")]
    public sealed class TownsfolkAsset : ScriptableObject
    {
        [Serializable]
        public sealed class RoleLines
        {
            [Tooltip("townsperson, farmer, fisher, woodcutter, miner or shopkeeper")] public string role = "townsperson";
            [TextArea] public string[] lines = new string[0];
        }

        [SerializeField, Tooltip("The species they are drawn as (ticket 81's, and others)")] private string[] species = { "kangaroo", "koala", "wombat", "quokka", "cockatoo", "platypus", "tasmanian-devil", "sugar-glider", "echidna", "emu" };
        [SerializeField] private RoleLines[] lines = new RoleLines[0];
        [SerializeField, Min(0)] private int guildTownCount = 26;
        [SerializeField, Min(0)] private int castleCount = 16;
        [SerializeField, Min(0)] private int villageCount = 9;
        [SerializeField, Min(0), Tooltip("More people per development level (ticket 91), in percent")] private int percentPerLevel = 20;
        [SerializeField, Range(0, 100), Tooltip("Fewer people at full war damage, in percent")] private int warDamageCutPercent = 50;
        [SerializeField, Range(0, 100), Tooltip("Share who work the place's trade")] private int workerPercent = 35;
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.3f;
        [SerializeField, Min(0f)] private float stepAsideDistance = 1.8f;
        [SerializeField, Min(0.5f)] private float talkReach = 2.5f;
        [SerializeField, Range(0f, 24f)] private float morningHour = 6.5f;
        [SerializeField, Range(0f, 24f)] private float nightHour = 21f;
        [SerializeField, Range(0f, 24f)] private float workStartHour = 7f;
        [SerializeField, Range(0f, 24f)] private float workEndHour = 17f;
        [SerializeField, Min(0f)] private float pauseSecondsMin = 5f;
        [SerializeField, Min(0f)] private float pauseSecondsMax = 20f;

        public System.Collections.Generic.IReadOnlyList<string> Species => species;
        public System.Collections.Generic.IReadOnlyList<RoleLines> Lines => lines;

        public TownsfolkDefinition ToDefinition()
        {
            var d = new TownsfolkDefinition
            {
                GuildTownCount = guildTownCount, CastleCount = castleCount, VillageCount = villageCount, PercentPerLevel = percentPerLevel,
                WarDamageCutPercent = warDamageCutPercent, WorkerPercent = workerPercent, WalkSpeed = walkSpeed, StepAsideDistance = stepAsideDistance,
                TalkReach = talkReach, MorningHour = morningHour, NightHour = nightHour, WorkStartHour = workStartHour, WorkEndHour = workEndHour,
                PauseSecondsMin = pauseSecondsMin, PauseSecondsMax = Mathf.Max(pauseSecondsMin, pauseSecondsMax),
            };
            d.Species.AddRange((species ?? new string[0]).Where(s => !string.IsNullOrEmpty(s)));
            foreach (var role in lines ?? new RoleLines[0])
                if (role != null && !string.IsNullOrEmpty(role.role))
                    d.Lines[role.role] = (role.lines ?? new string[0]).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
            return d;
        }

        /// <summary>For editor tooling: the lines, set once.</summary>
        public void SetLines(RoleLines[] byRole) => lines = byRole ?? new RoleLines[0];
    }
}
