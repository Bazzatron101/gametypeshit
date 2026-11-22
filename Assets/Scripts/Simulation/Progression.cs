using System;

namespace HunterSystem.Simulation
{
    /// <summary>The six hunter stats.</summary>
    public enum Stat
    {
        Strength,
        Agility,
        Vitality,
        Intelligence,
        Sense,
        Luck,
    }

    /// <summary>Read-only set of the six stat values.</summary>
    public readonly struct PlayerStats
    {
        public static readonly int Count = Enum.GetValues(typeof(Stat)).Length;

        private readonly int[] _values;

        internal PlayerStats(int[] values) => _values = (int[])values.Clone();

        /// <summary>0 for an empty snapshot (default struct) rather than throwing.</summary>
        public int this[Stat stat] => _values != null ? _values[(int)stat] : 0;
    }

    /// <summary>
    /// Levels and stat points. The curve and the cap are data: raising the cap for the S-rank
    /// story or a DLC is a data change plus more curve entries.
    /// </summary>
    public sealed class ProgressionDefinition
    {
        /// <summary>The highest level a player can reach.</summary>
        public int LevelCap { get; set; } = 95;

        /// <summary>
        /// XP needed to go from each level to the next: entry 0 is level 1 to 2. Needs at least
        /// <see cref="LevelCap"/> - 1 entries.
        /// </summary>
        public int[] XpToNextLevel { get; set; } = DefaultCurve(95);

        /// <summary>Free stat points granted on each level-up, on top of (future) class bonuses.</summary>
        public int FreePointsPerLevel { get; set; } = 3;

        /// <summary>
        /// What enemy health and damage are at each gate level (ticket 116), as a percentage of the enemy's own numbers, which are its level 1
        /// numbers: entry 0 is level 1 (always 100, so E-rank level 1 gates play as they always did), entry 19 level 20. Retuning one level
        /// retunes every gate at it. Past the end, the last entry.
        /// </summary>
        public int[] EnemyHealthPercentByLevel { get; set; } = DefaultEnemyHealthTable();
        public int[] EnemyDamagePercentByLevel { get; set; } = DefaultEnemyDamageTable();

        /// <summary>The percentage in a table at <paramref name="level"/> (from 1); 100 with no table.</summary>
        public static int PercentAt(int[] table, int level) =>
            table == null || table.Length == 0 ? 100 : table[Math.Clamp(level, 1, table.Length) - 1];

        /// <summary>First-pass health table: a quarter more a level, so a level-20 gate has about 70 times a level-1 gate's health.</summary>
        public static int[] DefaultEnemyHealthTable()
        {
            var table = new int[GameLevelCap];
            for (var i = 0; i < table.Length; i++) table[i] = (int)Math.Round(100 * Math.Pow(1.25, i));
            return table;
        }

        /// <summary>First-pass damage table: an eighth more a level.</summary>
        public static int[] DefaultEnemyDamageTable()
        {
            var table = new int[GameLevelCap];
            for (var i = 0; i < table.Length; i++) table[i] = (int)Math.Round(100 * Math.Pow(1.125, i));
            return table;
        }

        /// <summary>The first level of the rank's band, or 1 for no rank or an unknown one.</summary>
        public int FirstLevelOf(string rankId)
        {
            var index = RankIndexOf(rankId);
            return index >= 0 ? Ranks[index].FirstLevel : 1;
        }

        /// <summary>The last level of the rank's band: one before the next rank's first, or the cap for the last rank.</summary>
        public int LastLevelOf(string rankId)
        {
            var index = RankIndexOf(rankId);
            if (index < 0) return LevelCap;
            return index + 1 < Ranks.Length ? Math.Max(Ranks[index].FirstLevel, Ranks[index + 1].FirstLevel - 1) : LevelCap;
        }

        /// <summary>Every stat starts here; stat effects count points above it.</summary>
        public int StartingStatValue { get; set; } = 10;

        /// <summary>
        /// The guild's ranks, lowest first, each with the level its band starts at (ticket 25). The first
        /// rank is every new hunter's. Provisional bands from the spec: E 1, D 16, C 36, B 56, A 76, S 96
        /// (S is past the main game's cap of 95 until the S story raises it).
        /// </summary>
        public RankDefinition[] Ranks { get; set; } = DefaultRanks();

        /// <summary>The spec's provisional bands, with the regions ticket 36 opens at each promotion.</summary>
        public static RankDefinition[] DefaultRanks() => new[]
        {
            new RankDefinition { Id = "E", FirstLevel = 1 },
            new RankDefinition { Id = "D", FirstLevel = 16, OpensRegions = new[] { "fenward" }, GrantsMount = true },
            new RankDefinition { Id = "C", FlightCeiling = 10f, FirstLevel = 36 },
            new RankDefinition { Id = "B", FlightCeiling = 20f, FirstLevel = 56, OpensRegions = new[] { "ashen" } },
            new RankDefinition { Id = "A", FlightCeiling = 35f, FirstLevel = 76 },
            new RankDefinition { Id = "S", FlightCeiling = 60f, FirstLevel = 96 },
        };

        /// <summary>The game's level cap (ticket 112, from ADR 0026): 20, like D&D, so enemies are easy to tune fairly.</summary>
        public const int GameLevelCap = 20;

        /// <summary>Free stat points per level at the game's cap: 15, so a level-20 hunter ends about as strong as a level-95 one was meant to.</summary>
        public const int GameFreePointsPerLevel = 15;

        /// <summary>
        /// The game's rank bands at cap 20 (ticket 112): E 1, D 5, C 9, B 13, A 17, S 20. Bands no longer promote (ticket 109);
        /// they say which levels a rank's gates are tuned for.
        /// </summary>
        public static RankDefinition[] GameRanks() => new[]
        {
            new RankDefinition { Id = "E", FirstLevel = 1 },
            new RankDefinition { Id = "D", FirstLevel = 5, OpensRegions = new[] { "fenward" }, GrantsMount = true },
            new RankDefinition { Id = "C", FlightCeiling = 10f, FirstLevel = 9 },
            new RankDefinition { Id = "B", FlightCeiling = 20f, FirstLevel = 13, OpensRegions = new[] { "ashen" } },
            new RankDefinition { Id = "A", FlightCeiling = 35f, FirstLevel = 17 },
            new RankDefinition { Id = "S", FlightCeiling = 60f, FirstLevel = 20 },
        };

        /// <summary>
        /// The game's XP curve at cap 20: 19 entries. Each band takes about as long to climb as the old 95-level band did
        /// (the XP across the new band equals the sum of the old band's, split evenly): E's four levels are the old 1 to 15,
        /// D's four the old 16 to 35, C's the old 36 to 55, B's the old 56 to 75, and A's three the old 76 to 94.
        /// </summary>
        public static int[] GameCurve() => new[]
        {
            5977, 5977, 5977, 5977, 45602, 45602, 45601, 45601, 113266, 113266, 113265, 113265,
            202088, 202087, 202087, 202087, 387737, 387737, 387737,
        };

        /// <summary>
        /// Where an old 95-level band's levels now start (ticket 112): the old level's band, as the new band's first level.
        /// Used to remap charge unlock levels. Old E (1 to 15) is 1, D (16 to 35) 5, C (36 to 55) 9, B (56 to 75) 13, A (76 and up) 17.
        /// </summary>
        public static int RemapOldLevelByBand(int oldLevel) =>
            oldLevel < 16 ? 1 : oldLevel < 36 ? 5 : oldLevel < 56 ? 9 : oldLevel < 76 ? 13 : 17;

        /// <summary>The index in <see cref="Ranks"/> of the band <paramref name="level"/> is in; 0 with no ranks.</summary>
        public int RankIndexAt(int level)
        {
            var index = 0;
            for (var i = 0; i < (Ranks?.Length ?? 0); i++)
                if (Ranks[i] != null && level >= Ranks[i].FirstLevel) index = i;
            return index;
        }

        /// <summary>The index of the rank with <paramref name="rankId"/>, or -1.</summary>
        public int RankIndexOf(string rankId) => rankId == null || Ranks == null ? -1 : Array.FindIndex(Ranks, r => r?.Id == rankId);

        /// <summary>A gentle power curve: 50 XP for level 2, rising to about 70,000 for level 95.</summary>
        public static int[] DefaultCurve(int levelCap)
        {
            var curve = new int[Math.Max(0, levelCap - 1)];
            for (var level = 1; level < levelCap; level++)
                curve[level - 1] = (int)Math.Round(50 * Math.Pow(level, 1.6));
            return curve;
        }
    }

    /// <summary>
    /// A guild rank (ticket 25): the licence the guild grants, and the level band it covers. Rank is a
    /// licence, not a power: reaching the band is the promotion. The host's promotion is the host's
    /// world's (it opens regions and plays the promotion scene); every character's own rank is its level's band.
    /// </summary>
    public sealed class RankDefinition
    {
        /// <summary>The rank's letter, also its id: "E", "D", ... Never change it once worlds have it.</summary>
        public string Id { get; set; }

        /// <summary>The first level of this rank's band.</summary>
        public int FirstLevel { get; set; } = 1;

        /// <summary>Regions whose guilds start giving work when the host's world is promoted to this rank.</summary>
        public string[] OpensRegions { get; set; } = Array.Empty<string>();

        /// <summary>Whether a character reaching this rank gets their first mount (ADR 0015: it comes with D).</summary>
        public bool GrantsMount { get; set; }

        /// <summary>
        /// How high above the ground a flying hunter of this rank may go, in metres (ticket 90). At or below the
        /// skimming height (<see cref="SimulationConfig.FlightSkimHeight"/>) they only skim; above it they climb and dive freely.
        /// </summary>
        public float FlightCeiling { get; set; }
    }

    /// <summary>
    /// What each stat point above <see cref="ProgressionDefinition.StartingStatValue"/> does.
    /// Sense raises skills that scale with it (the Cleric's heals, ticket 56); Luck has no effect yet.
    /// </summary>
    public sealed class StatEffectsDefinition
    {
        /// <summary>Damage multiplier per Strength point, for attacks and Strength skills (0.05 = +5%).</summary>
        public float DamagePerStrength { get; set; } = 0.05f;

        /// <summary>Damage multiplier per Intelligence point for skills that scale with Intelligence (0.05 = +5%).</summary>
        public float DamagePerIntelligence { get; set; } = 0.05f;

        /// <summary>Damage multiplier per Agility point for skills and weapon attacks that scale with Agility, such as the bow (0.05 = +5%).</summary>
        public float DamagePerAgility { get; set; } = 0.05f;

        /// <summary>Damage or healing multiplier per Sense point for skills that scale with Sense, such as the Cleric's heals (0.05 = +5%; ticket 56).</summary>
        public float DamagePerSense { get; set; } = 0.05f;

        /// <summary>Max health gained per Vitality point.</summary>
        public int HealthPerVitality { get; set; } = 10;

        /// <summary>Max mana gained per Intelligence point (ticket 118).</summary>
        public int ManaPerIntelligence { get; set; }

        /// <summary>Move speed multiplier gained per Agility point (0.02 = +2%).</summary>
        public float MoveSpeedPerAgility { get; set; } = 0.02f;
    }
}
