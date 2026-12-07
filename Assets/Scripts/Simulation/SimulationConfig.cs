using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>Tunable simulation values. Configuration, not code constants.</summary>
    public sealed class SimulationConfig
    {
        /// <summary>Simulation ticks per second.</summary>
        public int TickRate { get; set; } = 60;

        /// <summary>Player movement speed in metres per second at full input.</summary>
        public float PlayerMoveSpeed { get; set; } = 5f;

        /// <summary>A mounted rider's speed in metres per second (ticket 42: 2× sprint). Sprint and agility do not change it.</summary>
        public float MountSpeed { get; set; } = 16f;

        /// <summary>How many coats a hunter can pick for their horse (ticket 156): they are numbered 1 to this.</summary>
        public int HorseCoatCount { get; set; } = 6;

        /// <summary>Holding sprint: move speed as a percentage of walking.</summary>
        public int SprintSpeedPercent { get; set; } = 160;

        /// <summary>A base jump's peak, in metres. Too low to clear an enemy; classes raise it per player.</summary>
        public float JumpHeight { get; set; } = 0.9f;

        /// <summary>How long a jump lasts, take-off to landing.</summary>
        public float JumpSeconds { get; set; } = 0.6f;

        public int PlayerMaxHealth { get; set; } = 100;

        /// <summary>A hunter's mana with no Intelligence above the start (ticket 118). 0 means skills must cost nothing.</summary>
        public int PlayerMaxMana { get; set; }

        /// <summary>One game day, in minutes of play (ticket 141).</summary>
        public float DayLengthMinutes { get; set; } = 60f;

        /// <summary>The hour a new world starts at (ticket 141): 7 is morning.</summary>
        public int StartHour { get; set; } = 7;

        /// <summary>Out of a gate, health and mana refill fully over this many seconds (ticket 118). 0 turns it off.</summary>
        public float OutOfGateRefillSeconds { get; set; }

        /// <summary>A hunter revived in a gate comes back with this percentage of their health, and no mana (ticket 118).</summary>
        public int ReviveHealthPercent { get; set; } = 100;

        /// <summary>Move speed while charging a skill, as a percentage of normal.</summary>
        public int ChargeMoveSpeedPercent { get; set; } = 40;

        /// <summary>
        /// Holding a key shorter than this still counts as a tap: the charge only starts building
        /// once the grace has passed, so a quick press fires the normal skill.
        /// </summary>
        public float ChargeTapGraceSeconds { get; set; } = 0.15f;

        public AttackDefinition LightAttack { get; set; } = new AttackDefinition();

        public AttackDefinition HeavyAttack { get; set; } = new AttackDefinition
        {
            Damage = 25, Range = 2.5f, ArcDegrees = 90f, WindupSeconds = 0.35f, CooldownSeconds = 1f,
        };

        public SoftLockOnDefinition SoftLockOn { get; set; } = new SoftLockOnDefinition();

        public DodgeDefinition Dodge { get; set; } = new DodgeDefinition();

        public ProgressionDefinition Progression { get; set; } = new ProgressionDefinition();

        public StatEffectsDefinition StatEffects { get; set; } = new StatEffectsDefinition();

        /// <summary>Tags skills and modifiers may use; anything else is rejected as a typo.</summary>
        public IReadOnlyCollection<string> KnownTags { get; set; } = SkillTags.Standard;

        /// <summary>Every skill in the game. Starters (unlock level 1) fill the bar in this order.</summary>
        public IReadOnlyList<SkillDefinition> Skills { get; set; } = Array.Empty<SkillDefinition>();

        /// <summary>Every piece of gear in the game (ticket 23). Gear is named by id in saves and snapshots, so host and clients must hold the same list; gates' pools name pieces from it.</summary>
        public IReadOnlyList<GearDefinition> Gear { get; set; } = Array.Empty<GearDefinition>();

        /// <summary>
        /// Every new player starts knowing every skill of their class and every shared one (no scroll to read). Off in the game, where
        /// skills come only from scrolls (ticket 113); the test arena and tests turn it on to try skills without finding them first.
        /// </summary>
        public bool KnowEverySkillAtStart { get; set; }

        /// <summary>The chance, per player per gate clear, that a scroll drops from the gate's list on top of the usual reward (ticket 114): 33 is about one in three clears.</summary>
        public int ScrollChancePercent { get; set; } = 33;

        /// <summary>The gear recipes and the smiths who know them (ticket 130).</summary>
        public IReadOnlyList<GearRecipeDefinition> GearRecipes { get; set; } = Array.Empty<GearRecipeDefinition>();
        public IReadOnlyList<SmithDefinition> Smiths { get; set; } = Array.Empty<SmithDefinition>();

        /// <summary>The meal recipes (ticket 134) and the inn kitchens where hunters cook.</summary>
        public IReadOnlyList<MealRecipeDefinition> MealRecipes { get; set; } = Array.Empty<MealRecipeDefinition>();
        public IReadOnlyList<KitchenDefinition> Kitchens { get; set; } = Array.Empty<KitchenDefinition>();

        /// <summary>The scroll fusions (ticket 132), found by trying at a scribe.</summary>
        public IReadOnlyList<FusionDefinition> Fusions { get; set; } = Array.Empty<FusionDefinition>();

        /// <summary>The scribes who fuse scrolls (ticket 132).</summary>
        public IReadOnlyList<ScribeDefinition> Scribes { get; set; } = Array.Empty<ScribeDefinition>();

        /// <summary>Every scroll in the game (ticket 113), each teaching one skill to the classes and specialties it is locked to.</summary>
        public IReadOnlyList<ScrollDefinition> Scrolls { get; set; } = Array.Empty<ScrollDefinition>();

        /// <summary>The crafting materials (ticket 127).</summary>
        /// <summary>How close a hunter stands to gather at a spot (ticket 128), in metres.</summary>
        public float GatherReach { get; set; } = 2.5f;

        /// <summary>The potions (ticket 142).</summary>
        public IReadOnlyList<PotionDefinition> Potions { get; set; } = Array.Empty<PotionDefinition>();

        /// <summary>Seconds between one potion and the next (ticket 142).</summary>
        public float PotionCooldownSeconds { get; set; } = 20f;

        /// <summary>Food and camping gear (ticket 119).</summary>
        public IReadOnlyList<FoodDefinition> Foods { get; set; } = Array.Empty<FoodDefinition>();
        public IReadOnlyList<CampingGearDefinition> CampingGear { get; set; } = Array.Empty<CampingGearDefinition>();

        /// <summary>Camping (ticket 120): a kit at or above this condition makes a good camp.</summary>
        public int GoodGearPercent { get; set; } = 30;

        /// <summary>A camp with a worn kit (below the good condition) leaves hunters with this much of their damage until the next camp.</summary>
        public int WornGearDamagePercent { get; set; } = 85;

        /// <summary>A camp with no kit at all leaves hunters with this much damage.</summary>
        public int NoGearDamagePercent { get; set; } = 70;

        /// <summary>A camp with no kit at all gives back this share of what it would (the food share, then this).</summary>
        public int NoGearHealingPercent { get; set; } = 50;

        /// <summary>How long a party can be awake in a gate before fatigue sets in (ticket 121), in minutes.</summary>
        public float AwakeLimitMinutes { get; set; } = 20f;

        /// <summary>Fatigue leaves hunters with this much of their damage.</summary>
        public int FatigueDamagePercent { get; set; } = 70;

        /// <summary>Fatigue stretches a dodge's recovery to this percentage of its usual time (150 is half as long again).</summary>
        public int FatigueDodgeRecoveryPercent { get; set; } = 150;

        public IReadOnlyList<StorageDefinition> Storages { get; set; } = Array.Empty<StorageDefinition>();

        public IReadOnlyList<MaterialDefinition> Materials { get; set; } = Array.Empty<MaterialDefinition>();

        /// <summary>The odds of each rarity in a gate's clear draw, and how gate rank and Luck tip them (ticket 61).</summary>
        public RarityOddsDefinition RarityOdds { get; set; } = new RarityOddsDefinition();

        /// <summary>Stores that buy duplicates, wherever they stand in the world (ticket 22).</summary>
        public IReadOnlyList<ShopDefinition> Shops { get; set; } = Array.Empty<ShopDefinition>();

        /// <summary>The classes a character can be (ticket 24). Skills name their class by id.</summary>
        public IReadOnlyList<ClassDefinition> Classes { get; set; } = Array.Empty<ClassDefinition>();

        /// <summary>How high every hunter's eyes are above their feet, in metres: where the first-person camera sits (tickets 138, 155).</summary>
        public float HunterEyeHeight { get; set; } = 1.6f;

        /// <summary>The pets there are (tickets 81, 157). Saves and snapshots name them by id, so host and clients must hold the same list.</summary>
        public IReadOnlyList<PetDefinition> Pets { get; set; } = PetDefinition.Standard();

        /// <summary>Pieces of gear (and camping kits, and scrolls) a hunter's bag holds before a shop will not sell them another (ticket 172).</summary>
        public int BagCapacity { get; set; } = 40;

        /// <summary>The most of one material, potion or food a hunter carries before a shop will not sell them another (ticket 172).</summary>
        public int StackLimit { get; set; } = 999;

        /// <summary>Sicily's wild animals (ticket 171). Snapshots name them by id, so host and clients must hold the same list.</summary>
        public IReadOnlyList<AnimalDefinition> Animals { get; set; } = Array.Empty<AnimalDefinition>();

        /// <summary>The townsfolk's numbers and lines (ticket 171).</summary>
        public TownsfolkDefinition Townsfolk { get; set; } = new TownsfolkDefinition();

        /// <summary>Side quests (ticket 161).</summary>
        public IReadOnlyList<SideQuestDefinition> SideQuests { get; set; } = Array.Empty<SideQuestDefinition>();

        /// <summary>Ferries to the islands (ticket 125).</summary>
        public IReadOnlyList<FerryDefinition> Ferries { get; set; } = Array.Empty<FerryDefinition>();

        /// <summary>The pet with this id, or null.</summary>
        public PetDefinition PetById(string id)
        {
            if (id == null || Pets == null) return null;
            foreach (var p in Pets) if (p != null && p.Id == id) return p;
            return null;
        }

        /// <summary>Experience a pet needs for its first level-up; each further one needs this times its level (ticket 157).</summary>
        public int PetXpPerLevel { get; set; } = 20;

        /// <summary>The highest level a pet reaches.</summary>
        public int PetMaxLevel { get; set; } = 10;

        /// <summary>The chance, as a percentage, that a wild pet accepts the food it is offered.</summary>
        public int PetTameChancePercent { get; set; } = 40;

        /// <summary>A pet's nip at level 1, in damage (it grows with the pet's perk growth).</summary>
        public int PetNipDamage { get; set; } = 3;

        /// <summary>Seconds between a pet's nips.</summary>
        public float PetNipIntervalSeconds { get; set; } = 2.5f;

        /// <summary>How far from the hunter a pet reaches a foe, in metres.</summary>
        public float PetNipRange { get; set; } = 8f;

        /// <summary>A pet nips only within this many seconds of its hunter fighting, and cannot be swapped inside it.</summary>
        public float PetQuietSeconds { get; set; } = 5f;

        /// <summary>A skill by id: one of <see cref="Skills"/>, or a weapon attack's hit (ticket 46). Null when there is none.</summary>
        public SkillDefinition FindSkill(string id)
        {
            if (id == null) return null;
            foreach (var s in Skills ?? Array.Empty<SkillDefinition>()) if (s != null && s.Id == id) return s;
            foreach (var g in Gear ?? Array.Empty<GearDefinition>())
            {
                if (g?.LightAttack?.Hit?.Id == id) return g.LightAttack.Hit;
                if (g?.HeavyAttack?.Hit?.Id == id) return g.HeavyAttack.Hit;
            }
            return null;
        }

        /// <summary>The class with this id, or null (none given, or not one of the game's).</summary>
        public ClassDefinition ClassById(string id)
        {
            if (id == null || Classes == null) return null;
            foreach (var c in Classes) if (c != null && c.Id == id) return c;
            return null;
        }

        /// <summary>The specialty with this id, from any class (ticket 26), or null.</summary>
        public SpecialtyDefinition SpecialtyById(string id)
        {
            if (id == null || Classes == null) return null;
            foreach (var c in Classes)
                if (c != null)
                    foreach (var s in c.Specialties)
                        if (s != null && s.Id == id) return s;
            return null;
        }

        /// <summary>
        /// Every elite in the game (ticket 68). Snapshots name elites by id, so host and clients must hold the same list;
        /// gates name theirs from it.
        /// </summary>
        public IReadOnlyList<EliteDefinition> Elites { get; set; } = Array.Empty<EliteDefinition>();

        /// <summary>Every gate in the game. Like skills, gates are named by id in snapshots, so host and clients must hold the same list.</summary>
        public IReadOnlyList<GateDefinition> Gates { get; set; } = Array.Empty<GateDefinition>();

        /// <summary>
        /// The ground outside the hub and gates (ticket 37): the overworld's heightmap, or null for flat
        /// open ground (the arena, tests). Host and clients must hold the same ground, like skills and gates.
        /// </summary>
        public IGround Ground { get; set; }

        /// <summary>
        /// The walkable world (ticket 38), or null for a game without one. With it, the hub is the guild
        /// town in the world rather than a walled room, so a game with an overworld needs a hub.
        /// </summary>
        public OverworldDefinition Overworld { get; set; }

        /// <summary>The hub the party gathers in between gates, or null for a game without one (tests, the arena).</summary>
        public HubDefinition Hub { get; set; }

        /// <summary>Party-size scaling of the enemies that gates spawn (ticket 27). The default changes nothing.</summary>
        public PartyScalingDefinition PartyScaling { get; set; } = new PartyScalingDefinition();

        /// <summary>After this many clears of a gate, the guild shows its whole reward list (ticket 143).</summary>
        public int RewardRevealClears { get; set; } = 5;

        /// <summary>Text-only story scenes and what makes each one play (ticket 20).</summary>
        public IReadOnlyList<StorySceneDefinition> StoryScenes { get; set; } = Array.Empty<StorySceneDefinition>();
    }
}
