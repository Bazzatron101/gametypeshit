using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// The small perk a pet brings (ticket 81, ADR 0024). Each is a nudge, not a build-decider; its numbers
    /// are the pet's <see cref="PetDefinition.PerkAmount"/> and <see cref="PetDefinition.PerkThreshold"/>.
    /// A new pet picks one of these, so adding a pet needs no code.
    /// </summary>
    public enum PetPerk : byte
    {
        None = 0,

        /// <summary>The hunter's hits push ordinary enemies back. Amount: metres. Bosses stand firm.</summary>
        Knockback = 1,

        /// <summary>Hits on an enemy at or below Threshold % of its health do Amount % more damage.</summary>
        FinishingBlow = 2,

        /// <summary>The way down from a jump is slower: it lasts Amount % longer than the way up.</summary>
        Glide = 3,

        /// <summary>A hit from behind (an enemy outside the front half of the hunter's facing) does Amount % less damage.</summary>
        ThickHide = 4,

        /// <summary>After Threshold seconds without hitting or being hit, regains Amount % of max health each second.</summary>
        RestfulHealing = 5,

        /// <summary>Skills cool down Amount % faster.</summary>
        QuickThinking = 6,

        /// <summary>Senses hidden things from Amount % further away: hidden gates now; hidden enemies and traps when they exist.</summary>
        KeenSenses = 7,

        /// <summary>Counts Amount more Luck points in a gate's clear draw (on top of the Luck stat, ticket 61).</summary>
        Lucky = 8,
    }

    /// <summary>
    /// A pet (tickets 155, 157, ADR 0033): an animal that follows its hunter, nips the hunter's foe a little, and brings one small perk
    /// whose numbers grow with the pet's level. Pets are data: a new one needs no code, only a perk and where it comes from.
    /// </summary>
    public sealed class PetDefinition
    {
        /// <summary>Stable, unique. Saves and snapshots refer to it; never rename it once players have hunters.</summary>
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }

        public PetPerk Perk { get; set; }

        /// <summary>The perk's size; see <see cref="PetPerk"/> for what it means for each.</summary>
        public float PerkAmount { get; set; }

        /// <summary>The perk's condition, for the perks that have one (see <see cref="PetPerk"/>).</summary>
        public float PerkThreshold { get; set; }

        /// <summary>The perk's size grows by this many percent of the base for each level above the first (ticket 157): a high-level pet is still a small extra.</summary>
        public float PerkGrowthPercent { get; set; } = 10f;

        /// <summary>The look to draw (the animal): the pet's id when empty. The game layer's.</summary>
        public string Animal { get; set; }

        /// <summary>The ingredient a wild one takes as an offer (ticket 133 material id); null when it cannot be tamed.</summary>
        public string TameIngredientId { get; set; }

        /// <summary>The region its wild ones roam, such as "greenmarch"; null for a pet that is only a reward.</summary>
        public string WildRegion { get; set; }

        /// <summary>The perk's amount at <paramref name="level"/> (1 up): the base, plus <see cref="PerkGrowthPercent"/> of it per level above the first.</summary>
        public float AmountAt(int level) => PerkAmount * (1f + PerkGrowthPercent / 100f * Math.Max(0, level - 1));

        public override string ToString() => Id;

        /// <summary>
        /// The eight pets the game ships with (tickets 81, 157). The game content holds its own editable copy;
        /// this is its starting point and what tests and bare scenes use.
        /// </summary>
        public static PetDefinition[] Standard() => new[]
        {
            new PetDefinition { Id = "kangaroo", TameIngredientId = "wild-fennel", WildRegion = "greenmarch", Name = "Kangaroo", Perk = PetPerk.Knockback, PerkAmount = 1.2f,
                Description = "Powerful legs and a solid tail. Hits push ordinary enemies back." },
            new PetDefinition { Id = "tasmanian-devil", Name = "Tasmanian devil", Perk = PetPerk.FinishingBlow, PerkAmount = 15f, PerkThreshold = 30f,
                Description = "Small, loud and relentless. Hits on badly hurt enemies do more damage." },
            new PetDefinition { Id = "sugar-glider", TameIngredientId = "almond", WildRegion = "fenward", Name = "Sugar glider", Perk = PetPerk.Glide, PerkAmount = 60f,
                Description = "Light and quick. Glides on the way down from a jump." },
            new PetDefinition { Id = "wombat", TameIngredientId = "flour", WildRegion = "brokenstone", Name = "Wombat", Perk = PetPerk.ThickHide, PerkAmount = 20f,
                Description = "Built like a barrel, with a hard rump. Takes less damage from behind." },
            new PetDefinition { Id = "koala", TameIngredientId = "lemon", WildRegion = "saltreach", Name = "Koala", Perk = PetPerk.RestfulHealing, PerkAmount = 1f, PerkThreshold = 6f,
                Description = "Calm and unhurried. Slowly regains health out of a fight." },
            new PetDefinition { Id = "cockatoo", TameIngredientId = "olive", WildRegion = "greenmarch", Name = "Cockatoo", Perk = PetPerk.QuickThinking, PerkAmount = 8f,
                Description = "Clever and noisy. Skills cool down a little faster." },
            new PetDefinition { Id = "platypus", TameIngredientId = "fish-fillet", WildRegion = "fenward", Name = "Platypus", Perk = PetPerk.KeenSenses, PerkAmount = 50f,
                Description = "Feels the world through its bill. Senses hidden things from further away." },
            new PetDefinition { Id = "quokka", TameIngredientId = "orange", WildRegion = "saltreach", Name = "Quokka", Perk = PetPerk.Lucky, PerkAmount = 5f,
                Description = "Always smiling, somehow. Slightly better drops." },
        };

        /// <summary>Checks a game's pet: ids unique and present, numbers in range. Throws an <see cref="ArgumentException"/> naming the problem.</summary>
        public static void Validate(IReadOnlyList<PetDefinition> pet)
        {
            var ids = new HashSet<string>();
            foreach (var s in pet ?? Array.Empty<PetDefinition>())
            {
                if (s == null) throw new ArgumentException("A pet is missing.");
                if (string.IsNullOrEmpty(s.Id)) throw new ArgumentException("A pet has no id.");
                if (!ids.Add(s.Id)) throw new ArgumentException($"Pet '{s.Id}' is defined twice.");
                if (s.PerkGrowthPercent < 0f) throw new ArgumentException($"Pet '{s.Id}': its perk cannot shrink with level.");
                if ((s.TameIngredientId == null) != (s.WildRegion == null)) throw new ArgumentException($"Pet '{s.Id}': a wild pet needs both an ingredient and a region.");
                if (s.PerkAmount < 0f || s.PerkThreshold < 0f) throw new ArgumentException($"Pet '{s.Id}': its perk numbers cannot be negative.");
                if (s.Perk == PetPerk.ThickHide && s.PerkAmount > 100f) throw new ArgumentException($"Pet '{s.Id}': it cannot take more than 100% less damage.");
                if (s.Perk == PetPerk.QuickThinking && s.PerkAmount >= 100f) throw new ArgumentException($"Pet '{s.Id}': cooldowns cannot be 100% faster.");
            }
        }
    }
}
