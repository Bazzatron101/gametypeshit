using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A wild animal of the overworld (ticket 171): Sicily's sheep, goats, boar, deer, hares, gulls and hawks. It grazes and wanders near
    /// where it lives, runs from a hunter who comes close and never fights back. It can be hunted like an enemy, and drops from its own
    /// small list. It is data: adding a species needs no code.
    /// </summary>
    public sealed class AnimalDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";

        /// <summary>The land it lives on, by a wild site's habitat: pasture, woods, fields, hills or coast.</summary>
        public List<string> Habitats { get; } = new List<string>();

        /// <summary>How many live together at one site: from the least to the most.</summary>
        public int HerdMin { get; set; } = 2;
        public int HerdMax { get; set; } = 4;

        public int MaxHealth { get; set; } = 20;

        /// <summary>Its grazing walk, and its run when it flees, in metres per second.</summary>
        public float MoveSpeed { get; set; } = 1.2f;
        public float FleeSpeed { get; set; } = 6f;

        /// <summary>A hunter this close makes it run; it runs until no hunter is within <see cref="CalmDistance"/>.</summary>
        public float FleeDistance { get; set; } = 12f;
        public float CalmDistance { get; set; } = 22f;

        public int XpReward { get; set; } = 2;

        /// <summary>How tall it stands, in metres.</summary>
        public float Height { get; set; } = 1f;

        /// <summary>A bird: drawn in the air above where it is. It is hunted like the rest, where it is.</summary>
        public bool Flies { get; set; }

        /// <summary>What a killed one leaves its hunter (cooking ingredients, by material id). Empty for none.</summary>
        public List<AnimalDrop> Drops { get; } = new List<AnimalDrop>();

        /// <summary>The enemy it is in the simulation: hit and killed like one, but it never attacks (<see cref="EnemyDefinition.Animal"/> set).</summary>
        public EnemyDefinition ToEnemy() => new EnemyDefinition
        {
            Name = Name, MaxHealth = Math.Max(1, MaxHealth), MoveSpeed = MoveSpeed, StopDistance = 0f, AttackDamage = 0, AttackRange = 0f,
            XpReward = XpReward, Height = Height, Animal = this,
        };
    }

    /// <summary>One entry in an animal's drop list: a material, its chance and how many.</summary>
    public sealed class AnimalDrop
    {
        public string MaterialId { get; set; }
        public int ChancePercent { get; set; } = 100;
        public int Min { get; set; } = 1;
        public int Max { get; set; } = 1;
    }

    /// <summary>Where a herd lives (ticket 171): planned at bake time from the land round it.</summary>
    public sealed class WildSite
    {
        public Vec3 Position { get; set; }

        /// <summary>pasture, woods, fields, hills or coast.</summary>
        public string Habitat { get; set; } = "fields";
    }

    /// <summary>The kinds of land animals live on (ticket 171).</summary>
    public static class Habitats
    {
        public const string Pasture = "pasture", Woods = "woods", Fields = "fields", Hills = "hills", Coast = "coast";
        public static readonly string[] All = { Pasture, Woods, Fields, Hills, Coast };
    }

    /// <summary>A wild animal's or a roaming pack's place in the world's rules, and their numbers (ticket 171). Every number is configuration.</summary>
    public sealed class WildlifeDefinition
    {
        /// <summary>How long after a herd's animal is killed before another comes, in seconds.</summary>
        public float RespawnSeconds { get; set; } = 150f;

        /// <summary>How far from its site an animal wanders while it grazes, in metres.</summary>
        public float WanderRadius { get; set; } = 25f;

        /// <summary>Seconds an animal grazes in one spot before it moves on: from the least to the most.</summary>
        public float GrazeSecondsMin { get; set; } = 12f;
        public float GrazeSecondsMax { get; set; } = 30f;
    }

    /// <summary>Small groups of a region's monsters roaming the land, not tied to a gate (ticket 171, ADR 0038). Every number is configuration.</summary>
    public sealed class RoamingPacksDefinition
    {
        /// <summary>Packs out at once in each region, at most.</summary>
        public int PacksPerRegion { get; set; } = 2;

        /// <summary>Monsters in a pack.</summary>
        public int PackSize { get; set; } = 3;

        /// <summary>A pack chases only players within this many metres of where it is roaming, and walks back otherwise.</summary>
        public float Leash { get; set; } = 40f;

        /// <summary>How long after a pack is killed before another comes, somewhere else in the region, in seconds.</summary>
        public float RespawnSeconds { get; set; } = 240f;

        /// <summary>How far from its site a pack roams, in metres, and how often it moves on, in seconds.</summary>
        public float WanderRadius { get; set; } = 90f;
        public float WanderSeconds { get; set; } = 25f;

        /// <summary>The spacing of the places a pack may roam from, in metres (a grid over the map).</summary>
        public float SiteSpacing { get; set; } = 320f;

        /// <summary>Metres a pack's site keeps from a settlement's edge, and from a gate's entrance.</summary>
        public float TownMargin { get; set; } = 80f;
        public float GateClearance { get; set; } = 80f;
    }
}
