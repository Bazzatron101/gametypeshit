using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>What a spot in a town is for (ticket 171).</summary>
    public enum TownSpotKind : byte
    {
        /// <summary>Just outside a building's door: walked through, never stood in.</summary>
        Door = 0,

        /// <summary>Inside a building (ticket 172): where someone goes at night, or works.</summary>
        Inside = 1,

        /// <summary>In front of a market stall.</summary>
        Stall = 2,

        /// <summary>A bench, to sit on.</summary>
        Bench = 3,

        /// <summary>Round the square.</summary>
        Square = 4,

        /// <summary>Where the town's trade is worked: a field, the docks, a stump, the mine (<see cref="TownSpot.Work"/> says which).</summary>
        Work = 5,

        /// <summary>Behind a business's counter (ticket 172): where its shopkeeper stands in the day.</summary>
        Counter = 6,
    }

    /// <summary>One place in a town townsfolk go to (ticket 171): from the settlement's plan and its props.</summary>
    public sealed class TownSpot
    {
        public TownSpotKind Kind { get; set; }
        public Vec3 Position { get; set; }

        /// <summary>The building it belongs to (its door, its inside, its counter), by its index in the overworld's buildings; -1 for none.</summary>
        public int Building { get; set; } = -1;

        /// <summary>For a <see cref="TownSpotKind.Work"/> spot: farm, fish, wood or mine. For a counter: the shop's id (ticket 172).</summary>
        public string Work { get; set; }
    }

    /// <summary>A settlement's spots (ticket 171): what its townsfolk walk between.</summary>
    public sealed class TownLayout
    {
        /// <summary>The place (<see cref="PlaceSite.Id"/>) this layout belongs to.</summary>
        public string PlaceId { get; set; }

        /// <summary>What the place lives by: farm, fish, wood, mine, or null for none (ticket 85). Its workers work at its <see cref="TownSpotKind.Work"/> spots.</summary>
        public string Work { get; set; }

        public List<TownSpot> Spots { get; } = new List<TownSpot>();
    }

    /// <summary>What a townsperson is doing now (ticket 171).</summary>
    public enum TownsfolkActivity : byte
    {
        Walking = 0,
        Standing = 1,
        Sitting = 2,
        Working = 3,

        /// <summary>Gone indoors for the night.</summary>
        Indoors = 4,
    }

    /// <summary>
    /// The townsfolk (ticket 171): animal-folk going about every settlement. Every number is configuration; the lines are data, one list per
    /// role (townsperson, farmer, fisher, woodcutter, miner, shopkeeper), so a new line needs no code.
    /// </summary>
    public sealed class TownsfolkDefinition
    {
        /// <summary>The species they are drawn as (ticket 81's, by id), picked among by a hash.</summary>
        public List<string> Species { get; } = new List<string>();

        /// <summary>Their short lines, by role; a role with none says a townsperson's.</summary>
        public Dictionary<string, List<string>> Lines { get; } = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        /// <summary>People in a place at its generated look: the guild town most, then castle towns, then villages.</summary>
        public int GuildTownCount { get; set; } = 26;
        public int CastleCount { get; set; } = 16;
        public int VillageCount { get; set; } = 9;

        /// <summary>Each development level (ticket 91) brings this many percent more.</summary>
        public int PercentPerLevel { get; set; } = 20;

        /// <summary>At full war damage a town has this many percent fewer; less damage, fewer missing.</summary>
        public int WarDamageCutPercent { get; set; } = 50;

        /// <summary>Share of a place's people who work its trade (farmers, fishers, woodcutters, miners), in percent.</summary>
        public int WorkerPercent { get; set; } = 35;

        /// <summary>Walking speed, in metres per second.</summary>
        public float WalkSpeed { get; set; } = 1.3f;

        /// <summary>A hunter this close in front makes them step aside.</summary>
        public float StepAsideDistance { get; set; } = 1.8f;

        /// <summary>How close a hunter stands to talk to one.</summary>
        public float TalkReach { get; set; } = 2.5f;

        /// <summary>The hours they come out in the morning and go in at night; workers work between the work hours.</summary>
        public float MorningHour { get; set; } = 6.5f;
        public float NightHour { get; set; } = 21f;
        public float WorkStartHour { get; set; } = 7f;
        public float WorkEndHour { get; set; } = 17f;

        /// <summary>Seconds they stay at a spot before moving on: from the least to the most.</summary>
        public float PauseSecondsMin { get; set; } = 5f;
        public float PauseSecondsMax { get; set; } = 20f;

        /// <summary>The line a townsperson in <paramref name="role"/> says, picked by <paramref name="pick"/>; null with none at all.</summary>
        public string LineFor(string role, uint pick)
        {
            if ((role == null || !Lines.TryGetValue(role, out var lines) || lines.Count == 0) && !Lines.TryGetValue(TownsfolkRoles.Townsperson, out lines)) return null;
            return lines == null || lines.Count == 0 ? null : lines[(int)(pick % (uint)lines.Count)];
        }
    }

    /// <summary>The roles a townsperson has (ticket 171).</summary>
    public static class TownsfolkRoles
    {
        public const string Townsperson = "townsperson", Farmer = "farmer", Fisher = "fisher", Woodcutter = "woodcutter", Miner = "miner",
            Shopkeeper = "shopkeeper", QuestGiver = "quest-giver";

        /// <summary>The role that works a town's trade: farm, fish, wood, mine.</summary>
        public static string ForWork(string work) => work switch
        {
            "farm" => Farmer,
            "fish" => Fisher,
            "wood" => Woodcutter,
            "mine" => Miner,
            _ => Townsperson,
        };

        public static readonly string[] Spoken = { Townsperson, Farmer, Fisher, Woodcutter, Miner, Shopkeeper };
    }

    /// <summary>Read-only view of one townsperson (ticket 171).</summary>
    public readonly struct TownspersonState
    {
        public readonly int Id;
        public readonly string PlaceId;
        public readonly int Species;
        public readonly string Role;
        public readonly Vec3 Position;
        public readonly Vec3 Facing;
        public readonly TownsfolkActivity Activity;

        /// <summary>The side quest they offer (ticket 161), or null.</summary>
        public readonly string QuestId;

        /// <summary>The shop they keep (ticket 172), or null.</summary>
        public readonly string ShopId;

        public TownspersonState(int id, string placeId, int species, string role, Vec3 position, Vec3 facing, TownsfolkActivity activity, string questId, string shopId)
        {
            Id = id; PlaceId = placeId; Species = species; Role = role; Position = position; Facing = facing; Activity = activity; QuestId = questId; ShopId = shopId;
        }
    }
}
