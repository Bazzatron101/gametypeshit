using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>One tag a race takes more or less damage from (ticket 63): 150 is half as much again, 50 is half.</summary>
    public readonly struct RaceTagDamage
    {
        public readonly string Tag;
        public readonly int Percent;

        public RaceTagDamage(string tag, int percent)
        {
            Tag = tag;
            Percent = percent;
        }
    }

    /// <summary>
    /// What an enemy is (ticket 63): a family of enemies with a shared look and shared weaknesses, such as the
    /// Goblins or the Beasts. Enemies name their race; an enemy with none (a raid's crystal) takes every hit as it is.
    /// </summary>
    public sealed class RaceDefinition
    {
        /// <summary>Stable, unique id. Snapshots carry it.</summary>
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>The material its enemies drop (ticket 129): about one kill in four, every elite, three to five from a boss. Null for none.</summary>
        public string SpecialMaterialId { get; set; }

        /// <summary>The ingredient its enemies drop (ticket 133): game meat from beasts, fish from fish creatures. About one kill in three, every elite, two or three from a boss. Null for none.</summary>
        public string IngredientId { get; set; }

        /// <summary>A rare ingredient only elites and bosses drop (ticket 133), such as dragon pepper from dragon kin. Null for none.</summary>
        public string RareIngredientId { get; set; }

        /// <summary>The tags this race takes more or less damage from. Tags it does not list do the usual damage.</summary>
        public List<RaceTagDamage> TagDamage { get; } = new List<RaceTagDamage>();

        // The placeholder look its enemies share: a body colour (0 to 1 each), and a body shape as a stretch of
        // the usual body (1 each: the usual shape). Plain numbers, so the simulation carries no Unity assets.
        public float ColorR { get; set; } = 1f;
        public float ColorG { get; set; } = 1f;
        public float ColorB { get; set; } = 1f;
        public float BodyWidth { get; set; } = 1f;
        public float BodyHeight { get; set; } = 1f;
        public float BodyLength { get; set; } = 1f;

        /// <summary>
        /// The percentage of a hit with <paramref name="tags"/> this race takes: 100 for none of its listed tags.
        /// Several listed tags on one hit multiply together.
        /// </summary>
        public int DamagePercentFor(IReadOnlyList<string> tags)
        {
            if (tags == null || tags.Count == 0 || TagDamage.Count == 0) return 100;
            long percent = 100;
            foreach (var entry in TagDamage)
            {
                var matches = false;
                foreach (var tag in tags)
                    if (string.Equals(tag, entry.Tag, StringComparison.OrdinalIgnoreCase)) { matches = true; break; }
                if (matches) percent = percent * entry.Percent / 100;
            }
            return (int)Math.Min(int.MaxValue, Math.Max(0, percent));
        }

        /// <summary>A hit of <paramref name="damage"/> with <paramref name="tags"/>, as this race takes it (rounded to the nearest whole point).</summary>
        public int Apply(int damage, IReadOnlyList<string> tags, out int percent)
        {
            percent = DamagePercentFor(tags);
            if (percent == 100 || damage <= 0) return damage;
            return (int)Math.Min(int.MaxValue, ((long)damage * percent + 50) / 100);
        }
    }
}
