using System.Linq;
using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The one list of everything in the game: player tuning, progression, skills, modifiers, gear, enemies, bosses and gates. Every
    /// scene (the greybox, the test arena, later gates) points at this asset instead of keeping its
    /// own lists, so content is defined once. The content validation test checks that no asset of
    /// these types sits outside it.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Game Content", fileName = "GameContent")]
    public sealed class GameContentAsset : ScriptableObject
    {
        [SerializeField] private PlayerTuningAsset playerTuning;
        [SerializeField] private ProgressionAsset progression;
        [SerializeField, Tooltip("The classes a new character picks from, in the order shown")] private ClassDefinitionAsset[] classes = new ClassDefinitionAsset[0];
        [SerializeField, Tooltip("Starters (unlock level 1) fill the bar in this order")] private SkillDefinitionAsset[] skills = new SkillDefinitionAsset[0];
        [SerializeField] private ModifierDefinitionAsset[] modifiers = new ModifierDefinitionAsset[0];
        [SerializeField, Tooltip("Food (ticket 119)")] private FoodAsset[] foods = new FoodAsset[0];
        [SerializeField, Tooltip("Camping gear (ticket 119)")] private CampingGearAsset[] campingGear = new CampingGearAsset[0];
        [SerializeField, Tooltip("Potions (ticket 142)")] private PotionAsset[] potions = new PotionAsset[0];
        [SerializeField, Tooltip("Chests where a hunter keeps items (ticket 144)")] private StorageAsset[] storages = new StorageAsset[0];
        [SerializeField, Range(0, 100), Tooltip("Per player per clear, the chance a scroll drops from the gate's list (ticket 114): 33 is about one clear in three")] private int scrollChancePercent = 33;
        [SerializeField, Tooltip("The forge minigame's numbers (ticket 146); empty uses the built-in first pass")] private ForgeTuningAsset forgeTuning;
        [SerializeField, Tooltip("Dungeon theme kits (ticket 77): the look a gate can name")] private GateThemeKitAsset[] themeKits = new GateThemeKitAsset[0];
        [SerializeField, Tooltip("Lighting moods (ticket 80): the overworld's, and those a gate can name")] private LightingMoodAsset[] lightingMoods = new LightingMoodAsset[0];
        [SerializeField, Tooltip("Gear recipes (ticket 130)")] private GearRecipeAsset[] gearRecipes = new GearRecipeAsset[0];
        [SerializeField, Tooltip("Smiths who craft gear (ticket 130)")] private SmithAsset[] smiths = new SmithAsset[0];
        [SerializeField, Tooltip("Meal recipes (ticket 134)")] private MealRecipeAsset[] mealRecipes = new MealRecipeAsset[0];
        [SerializeField, Tooltip("Inn kitchens (ticket 134)")] private KitchenAsset[] kitchens = new KitchenAsset[0];
        [SerializeField, Tooltip("Side quests (ticket 161)")] private SideQuestAsset[] sideQuests = new SideQuestAsset[0];
        [SerializeField, Tooltip("Ferries to the islands (ticket 125)")] private FerryAsset[] ferries = new FerryAsset[0];
        [SerializeField, Tooltip("Sicily's wild animals (ticket 171): adding one needs no code")] private AnimalDefinitionAsset[] animals = new AnimalDefinitionAsset[0];
        [SerializeField, Tooltip("The townsfolk's species, lines and numbers (ticket 171)")] private TownsfolkAsset townsfolk;
        [SerializeField, Tooltip("Scroll fusions (ticket 132)")] private FusionAsset[] fusions = new FusionAsset[0];
        [SerializeField, Tooltip("Scribes who fuse scrolls (ticket 132)")] private ScribeAsset[] scribes = new ScribeAsset[0];
        [SerializeField, Tooltip("Every scroll (ticket 113): loot that teaches one skill")] private ScrollDefinitionAsset[] scrolls = new ScrollDefinitionAsset[0];
        [SerializeField, Tooltip("Every crafting material (ticket 127)")] private MaterialDefinitionAsset[] materials = new MaterialDefinitionAsset[0];
        [SerializeField, Tooltip("Every piece of gear (ticket 23); gates' gear pools name pieces from here")] private GearDefinitionAsset[] gear = new GearDefinitionAsset[0];
        [SerializeField] private EnemyDefinitionAsset[] enemies = new EnemyDefinitionAsset[0];
        [SerializeField, Tooltip("Every enemy race (ticket 63); enemy and boss assets name theirs")] private RaceAsset[] races = new RaceAsset[0];
        [SerializeField, Tooltip("Every elite (ticket 68): named, tougher versions of enemies; gates name theirs from here")] private EliteDefinitionAsset[] elites = new EliteDefinitionAsset[0];
        [SerializeField, Tooltip("Every gate, each a chain of room pieces from the kit")] private GateDefinitionAsset[] gates = new GateDefinitionAsset[0];
        [SerializeField, Tooltip("Every boss; room pieces place them in gates")] private BossDefinitionAsset[] bosses = new BossDefinitionAsset[0];
        [SerializeField, Tooltip("The hub the party gathers in between gates (used by scenes that ask for it)")] private HubAsset hub;
        [SerializeField, Tooltip("The short lines a friend says during a run (ticket 52)")] private FriendLinesAsset friendLines;
        [SerializeField, Tooltip("Text-only story scenes and what makes each play")] private TextSceneAsset[] scenes = new TextSceneAsset[0];
        [SerializeField, Tooltip("How gates' enemies scale with party size")] private PartyScalingAsset partyScaling;
        [SerializeField, Tooltip("Stores that buy duplicates, wherever they stand")] private ShopAsset[] shops = new ShopAsset[0];
        [SerializeField, Tooltip("The odds of each rarity in a gate's clear draw, and how gate rank and Luck tip them (ticket 61)")] private RarityOdds rarityOdds = RarityOdds.Default;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("species"), Tooltip("Every pet (tickets 81, 157): the animals, their perks, and where they come from. Saves name them by id: never rename one")] private Pet[] pets = Pet.Standard();

        /// <summary>One pet as authored (tickets 81, 157). See <see cref="PetDefinition"/> and <see cref="PetPerk"/> for what the perk numbers mean.</summary>
        [System.Serializable]
        public struct Pet
        {
            [Tooltip("Stable, unique id. Saves and snapshots refer to it; never rename it once players have pets")] public string id;
            public string displayName;
            [TextArea, Tooltip("Shown with the pet")] public string description;
            [Tooltip("The pet's small perk")] public PetPerk perk;
            [Min(0), Tooltip("The perk's size at level 1: metres for knockback; Luck points for Lucky; a percentage for the rest")] public float perkAmount;
            [Min(0), Tooltip("FinishingBlow: the enemy's health %, at or below. RestfulHealing: quiet seconds first. Unused by the rest")] public float perkThreshold;
            [Min(0), Tooltip("How much bigger the perk is at each level above the first, as a percentage of its base")] public float perkGrowthPercent;
            [Tooltip("Which animal is drawn: empty means the id")] public string animal;
            [Tooltip("The ingredient (a material id) a wild one takes as an offer; empty when it cannot be tamed")] public string tameIngredient;
            [Tooltip("The region its wild ones roam (such as greenmarch); empty for a pet that is only a reward")] public string wildRegion;

            public PetDefinition ToDefinition() => new PetDefinition
            {
                Id = id, Name = displayName, Description = description,
                Perk = perk, PerkAmount = perkAmount, PerkThreshold = perkThreshold, PerkGrowthPercent = perkGrowthPercent,
                Animal = string.IsNullOrEmpty(animal) ? null : animal,
                TameIngredientId = string.IsNullOrEmpty(tameIngredient) ? null : tameIngredient, WildRegion = string.IsNullOrEmpty(wildRegion) ? null : wildRegion,
            };

            public static Pet From(PetDefinition d) => new Pet
            {
                id = d.Id, displayName = d.Name, description = d.Description,
                perk = d.Perk, perkAmount = d.PerkAmount, perkThreshold = d.PerkThreshold, perkGrowthPercent = d.PerkGrowthPercent,
                animal = d.Animal, tameIngredient = d.TameIngredientId, wildRegion = d.WildRegion,
            };

            /// <summary>The eight the game ships with (tickets 81, 157).</summary>
            public static Pet[] Standard() => System.Array.ConvertAll(PetDefinition.Standard(), From);
        }

        /// <summary>The rarity odds as authored (ticket 61). See <see cref="RarityOddsDefinition"/>.</summary>
        [System.Serializable]
        public struct RarityOdds
        {
            [Min(1), Tooltip("Weight of one Common item in a pool")] public int common;
            [Min(1), Tooltip("Weight of one Rare item")] public int rare;
            [Min(1), Tooltip("Weight of one Epic item")] public int epic;
            [Min(1), Tooltip("Weight of one Legendary item")] public int legendary;
            [Min(0), Tooltip("Per rank the gate is above E: each tier above Common weighs this many percent more, per tier")] public int rankBonusPercent;
            [Min(0), Tooltip("Per Luck point above the start: each tier above Common weighs this many percent more, per tier")] public int luckBonusPercent;
            [Header("A copy's stats by tier (ticket 130): what a piece's bonuses are worth at each tier, in percent")]
            [Min(0)] public int statCommon, statRare, statEpic, statLegendary;
            [Header("Crafting yourself (ticket 130): the odds after enough crafts, the crafts it takes, and the score that ruins a piece")]
            [Min(0)] public int craftedCommon, craftedRare, craftedEpic, craftedLegendary;
            [Min(0)] public int craftsForFullExperience;
            [Range(0, 100)] public int ruinScoreBelow;
            [Header("Paying the smith (ticket 131): the Common price is the recipe fee times this; Rare and Epic are these times the Common price")]
            [Min(0)] public int smithFeeMultiplier, smithRareMultiplier, smithEpicMultiplier;

            public static RarityOdds Default => new RarityOdds { common = 60, rare = 28, epic = 10, legendary = 2, rankBonusPercent = 25, luckBonusPercent = 2, statCommon = 100, statRare = 140, statEpic = 190, statLegendary = 260, craftedCommon = 25, craftedRare = 30, craftedEpic = 25, craftedLegendary = 20, craftsForFullExperience = 100, ruinScoreBelow = 25, smithFeeMultiplier = 5, smithRareMultiplier = 5, smithEpicMultiplier = 25 };

            public RarityOddsDefinition ToDefinition()
            {
                var odds = common == 0 && rare == 0 && epic == 0 && legendary == 0 ? Default : this; // never set (an asset from before ticket 61)
                return new RarityOddsDefinition
                {
                    BaseWeights = new[] { odds.common, odds.rare, odds.epic, odds.legendary },
                    RankBonusPercent = odds.rankBonusPercent, LuckBonusPercent = odds.luckBonusPercent,
                    // Fields an asset from before ticket 130 never set read as 0: they take the defaults.
                    StatPercent = new[] { odds.statCommon > 0 ? odds.statCommon : 100, odds.statRare > 0 ? odds.statRare : 140, odds.statEpic > 0 ? odds.statEpic : 190, odds.statLegendary > 0 ? odds.statLegendary : 260 },
                    CraftedWeights = odds.craftedCommon + odds.craftedRare + odds.craftedEpic + odds.craftedLegendary > 0 ? new[] { odds.craftedCommon, odds.craftedRare, odds.craftedEpic, odds.craftedLegendary } : new[] { 25, 30, 25, 20 },
                    CraftsForFullExperience = odds.craftsForFullExperience > 0 ? odds.craftsForFullExperience : 100,
                    RuinScoreBelow = odds.craftsForFullExperience > 0 ? odds.ruinScoreBelow : 25,
                    SmithFeeMultiplier = odds.smithRareMultiplier > 0 ? odds.smithFeeMultiplier : 5, SmithRareMultiplier = odds.smithRareMultiplier > 0 ? odds.smithRareMultiplier : 5,
                    SmithEpicMultiplier = odds.smithEpicMultiplier > 0 ? odds.smithEpicMultiplier : 25,
                };
            }
        }

        public PlayerTuningAsset PlayerTuning => playerTuning;
        public ProgressionAsset Progression => progression;
        public IReadOnlyList<ClassDefinitionAsset> Classes => classes;
        public IReadOnlyList<SkillDefinitionAsset> Skills => skills;
        public IReadOnlyList<ModifierDefinitionAsset> Modifiers => modifiers;
        public IReadOnlyList<GearDefinitionAsset> Gear => gear;
        public IReadOnlyList<MaterialDefinitionAsset> Materials => materials;
        public IReadOnlyList<ScrollDefinitionAsset> Scrolls => scrolls;
        public IReadOnlyList<FusionAsset> Fusions => fusions;
        public IReadOnlyList<MealRecipeAsset> MealRecipes => mealRecipes;
        public IReadOnlyList<GearRecipeAsset> GearRecipes => gearRecipes;
        public IReadOnlyList<GateThemeKitAsset> ThemeKits => themeKits;
        public IReadOnlyList<LightingMoodAsset> LightingMoods => lightingMoods;

        public LightingMoodAsset LightingMoodById(string moodId) => string.IsNullOrEmpty(moodId) ? null : System.Array.Find(lightingMoods ?? new LightingMoodAsset[0], m => m != null && m.Id == moodId);

        /// <summary>For editor tooling (ticket 80).</summary>
        public void SetLightingMoods(LightingMoodAsset[] moods) => lightingMoods = moods ?? new LightingMoodAsset[0];

        /// <summary>The theme kit with this id, or null (ticket 77).</summary>
        public GateThemeKitAsset ThemeKitById(string kitId) => string.IsNullOrEmpty(kitId) ? null : System.Array.Find(themeKits ?? new GateThemeKitAsset[0], k => k != null && k.Id == kitId);

        /// <summary>For editor tooling (ticket 77).</summary>
        public void SetThemeKits(GateThemeKitAsset[] kits) => themeKits = kits ?? new GateThemeKitAsset[0];
        public ForgeTuningAsset ForgeTuning => forgeTuning;

        /// <summary>For editor tooling (ticket 146).</summary>
        public void SetForgeTuning(ForgeTuningAsset asset) => forgeTuning = asset;
        public IReadOnlyList<SmithAsset> Smiths => smiths;

        /// <summary>For editor tooling (ticket 130).</summary>
        public void SetCrafting(GearRecipeAsset[] recipeAssets, SmithAsset[] smithAssets)
        {
            gearRecipes = recipeAssets ?? new GearRecipeAsset[0];
            smiths = smithAssets ?? new SmithAsset[0];
        }
        public IReadOnlyList<KitchenAsset> Kitchens => kitchens;
        public IReadOnlyList<FerryAsset> Ferries => ferries ?? new FerryAsset[0];

        /// <summary>For editor tooling (ticket 125).</summary>
        public void SetFerries(FerryAsset[] assets) => ferries = assets ?? new FerryAsset[0];

        public IReadOnlyList<AnimalDefinitionAsset> Animals => animals ?? new AnimalDefinitionAsset[0];
        public TownsfolkAsset Townsfolk => townsfolk;

        /// <summary>For editor tooling (ticket 171).</summary>
        public void SetWildlife(AnimalDefinitionAsset[] animalAssets, TownsfolkAsset townsfolkAsset)
        {
            animals = animalAssets ?? new AnimalDefinitionAsset[0];
            townsfolk = townsfolkAsset;
        }

        public IReadOnlyList<SideQuestAsset> SideQuests => sideQuests ?? new SideQuestAsset[0];

        /// <summary>For editor tooling (ticket 161).</summary>
        public void SetSideQuests(SideQuestAsset[] assets) => sideQuests = assets ?? new SideQuestAsset[0];

        /// <summary>For editor tooling (ticket 134).</summary>
        public void SetCooking(MealRecipeAsset[] recipeAssets, KitchenAsset[] kitchenAssets)
        {
            mealRecipes = recipeAssets ?? new MealRecipeAsset[0];
            kitchens = kitchenAssets ?? new KitchenAsset[0];
        }
        public IReadOnlyList<ScribeAsset> Scribes => scribes;

        /// <summary>For editor tooling (ticket 132).</summary>
        public void SetFusions(FusionAsset[] fusionAssets, ScribeAsset[] scribeAssets)
        {
            fusions = fusionAssets ?? new FusionAsset[0];
            scribes = scribeAssets ?? new ScribeAsset[0];
        }
        public IReadOnlyList<StorageAsset> Storages => storages;
        public IReadOnlyList<PotionAsset> Potions => potions;
        public IReadOnlyList<FoodAsset> Foods => foods;
        public IReadOnlyList<CampingGearAsset> CampingGear => campingGear;

        /// <summary>For editor tooling: food and camping gear (ticket 119).</summary>
        public void SetOutfitting(FoodAsset[] foodAssets, CampingGearAsset[] gearAssets)
        {
            foods = foodAssets ?? new FoodAsset[0];
            campingGear = gearAssets ?? new CampingGearAsset[0];
        }

        /// <summary>For editor tooling: the potions (ticket 142).</summary>
        public void SetPotions(PotionAsset[] assets) => potions = assets ?? new PotionAsset[0];

        /// <summary>For editor tooling: the chests (ticket 144).</summary>
        public void SetStorages(StorageAsset[] assets) => storages = assets ?? new StorageAsset[0];

        /// <summary>For editor tooling: the scrolls list (ticket 113).</summary>
        public void SetScrolls(ScrollDefinitionAsset[] assets) => scrolls = assets ?? new ScrollDefinitionAsset[0];

        /// <summary>For editor tooling: the materials list (ticket 127).</summary>
        public void SetMaterials(MaterialDefinitionAsset[] assets) => materials = assets ?? new MaterialDefinitionAsset[0];
        public IReadOnlyList<EnemyDefinitionAsset> Enemies => enemies;
        public IReadOnlyList<RaceAsset> Races => races ?? new RaceAsset[0];
        public IReadOnlyList<GateDefinitionAsset> Gates => gates;
        public IReadOnlyList<EliteDefinitionAsset> Elites => elites ?? new EliteDefinitionAsset[0];
        public IReadOnlyList<BossDefinitionAsset> Bosses => bosses;
        public HubAsset Hub => hub;
        public IReadOnlyList<TextSceneAsset> Scenes => scenes;

        /// <summary>The friends' short lines during runs (ticket 52); null when none are made.</summary>
        public FriendLinesAsset FriendLines => friendLines;
        public PartyScalingAsset PartyScaling => partyScaling;
        public IReadOnlyList<ShopAsset> Shops => shops;
        public IReadOnlyList<Pet> PetList => pets ?? new Pet[0];

        /// <summary>
        /// For editor tooling (ticket 157): a pet from before pets could be tamed (no growth, ingredient or region) takes those from the shipped one of
        /// its id; anything the developer filled in is kept.
        /// </summary>
        public void FillPetDefaults()
        {
            var standard = PetDefinition.Standard();
            for (var i = 0; i < pets.Length; i++)
            {
                var have = pets[i];
                var shipped = System.Array.Find(standard, d => d.Id == have.id);
                if (shipped == null || !string.IsNullOrEmpty(have.tameIngredient) || !string.IsNullOrEmpty(have.wildRegion) || have.perkGrowthPercent > 0f) continue;
                have.perkGrowthPercent = shipped.PerkGrowthPercent;
                have.tameIngredient = shipped.TameIngredientId;
                have.wildRegion = shipped.WildRegion;
                pets[i] = have;
            }
        }

        /// <summary>
        /// Fills the content parts of a simulation config. The runner and the content tests both go
        /// through here, so they see exactly the same data. Empty list entries are skipped with a warning.
        /// </summary>
        public void ApplyTo(SimulationConfig config)
        {
            if (playerTuning != null) playerTuning.ApplyTo(config);
            config.Progression = progression != null ? progression.ToProgression() : new ProgressionDefinition();
            config.StatEffects = progression != null ? progression.ToStatEffects() : new StatEffectsDefinition();

            var classList = new List<ClassDefinition>();
            foreach (var asset in classes)
            {
                if (asset == null) { Debug.LogWarning($"{name}: an empty entry in the classes list was skipped.", this); continue; }
                classList.Add(asset.ToDefinition());
            }
            config.Classes = classList.ToArray();
            config.Pets = pets != null && pets.Length > 0 ? System.Array.ConvertAll(pets, s => s.ToDefinition()) : PetDefinition.Standard(); // tickets 81, 157

            var list = new List<SkillDefinition>();
            foreach (var asset in skills)
            {
                if (asset == null) { Debug.LogWarning($"{name}: an empty entry in the skills list was skipped.", this); continue; }
                list.Add(asset.ToDefinition());
            }
            config.Skills = list.ToArray();

            // One definition per gear asset, shared by the gear list and the gates' pools.
            var gearDefinitions = new Dictionary<GearDefinitionAsset, GearDefinition>();
            var gearList = new List<GearDefinition>();
            foreach (var asset in gear ?? new GearDefinitionAsset[0])
            {
                if (asset == null) { Debug.LogWarning($"{name}: an empty entry in the gear list was skipped.", this); continue; }
                gearList.Add(asset.ToDefinition(gearDefinitions));
            }
            config.Gear = gearList.ToArray();
            var scrollDefinitions = new Dictionary<ScrollDefinitionAsset, ScrollDefinition>();
            config.Scrolls = (scrolls ?? new ScrollDefinitionAsset[0]).Where(s => s != null).Select(s => s.ToDefinition(scrollDefinitions)).ToArray();
            config.ScrollChancePercent = scrollChancePercent;
            config.GearRecipes = (gearRecipes ?? new GearRecipeAsset[0]).Where(r => r != null).Select(r => r.ToDefinition()).ToArray();
            config.Smiths = (smiths ?? new SmithAsset[0]).Where(s => s != null).Select(s => s.ToDefinition()).ToArray();
            config.MealRecipes = (mealRecipes ?? new MealRecipeAsset[0]).Where(r => r != null).Select(r => r.ToDefinition()).ToArray();
            config.Kitchens = (kitchens ?? new KitchenAsset[0]).Where(k => k != null).Select(k => k.ToDefinition()).ToArray();
            config.Ferries = (ferries ?? new FerryAsset[0]).Where(f => f != null).Select(f => f.ToDefinition()).ToArray();
            config.SideQuests = (sideQuests ?? new SideQuestAsset[0]).Where(q => q != null).Select(q => q.ToDefinition()).ToArray();
            config.Animals = (animals ?? new AnimalDefinitionAsset[0]).Where(a => a != null).Select(a => a.ToDefinition()).ToArray(); // ticket 171
            config.Townsfolk = townsfolk != null ? townsfolk.ToDefinition() : new TownsfolkDefinition();
            config.Fusions = (fusions ?? new FusionAsset[0]).Where(f => f != null).Select(f => f.ToDefinition()).ToArray();
            config.Scribes = (scribes ?? new ScribeAsset[0]).Where(s => s != null).Select(s => s.ToDefinition()).ToArray();
            config.Materials = (materials ?? new MaterialDefinitionAsset[0]).Where(m => m != null).Select(m => m.ToDefinition()).ToArray();
            config.RarityOdds = rarityOdds.ToDefinition();

            // One simulation definition per enemy asset across all gates, so snapshots write each once.
            var enemyDefinitions = new Dictionary<ScriptableObject, EnemyDefinition>();

            // Elites (ticket 68) share those enemy definitions, so a gate's goblin and an elite's base goblin are one enemy.
            var eliteDefinitions = new Dictionary<EliteDefinitionAsset, EliteDefinition>();
            var eliteList = new List<EliteDefinition>();
            foreach (var asset in elites ?? new EliteDefinitionAsset[0])
            {
                if (asset == null) { Debug.LogWarning($"{name}: an empty entry in the elites list was skipped.", this); continue; }
                eliteList.Add(eliteDefinitions[asset] = asset.ToDefinition(enemyDefinitions, gearDefinitions));
            }
            config.Elites = eliteList.ToArray();

            var gateList = new List<GateDefinition>();
            foreach (var asset in gates)
            {
                if (asset == null) { Debug.LogWarning($"{name}: an empty entry in the gates list was skipped.", this); continue; }
                gateList.Add(asset.ToDefinition(enemyDefinitions, gearDefinitions, eliteDefinitions, scrollDefinitions));
            }
            config.Gates = gateList.ToArray();
            config.Hub = hub != null ? hub.ToDefinition() : null;
            config.PartyScaling = partyScaling != null ? partyScaling.ToDefinition() : new PartyScalingDefinition();

            var sceneList = new List<StorySceneDefinition>();
            foreach (var scene in scenes)
            {
                if (scene == null) { Debug.LogWarning($"{name}: an empty entry in the scenes list was skipped.", this); continue; }
                sceneList.Add(scene.ToDefinition());
            }
            config.StoryScenes = sceneList.ToArray();

            var shopList = new List<ShopDefinition>();
            foreach (var shop in shops)
            {
                if (shop == null) { Debug.LogWarning($"{name}: an empty entry in the shops list was skipped.", this); continue; }
                shopList.Add(shop.ToDefinition());
            }
            config.Shops = shopList.ToArray();
            config.Foods = (foods ?? new FoodAsset[0]).Where(f => f != null).Select(f => f.ToDefinition()).ToArray();
            config.CampingGear = (campingGear ?? new CampingGearAsset[0]).Where(k => k != null).Select(k => k.ToDefinition()).ToArray();
            config.Potions = (potions ?? new PotionAsset[0]).Where(p => p != null).Select(p => p.ToDefinition()).ToArray();
            config.Storages = (storages ?? new StorageAsset[0]).Where(s => s != null).Select(s => s.ToDefinition()).ToArray();
        }

        /// <summary>For editor tooling: the friends' lines (ticket 52).</summary>
        public void SetFriendLines(FriendLinesAsset asset) => friendLines = asset;

        /// <summary>For editor tooling: the elite list (ticket 68).</summary>
        public void SetElites(EliteDefinitionAsset[] eliteAssets) => elites = eliteAssets ?? new EliteDefinitionAsset[0];

        /// <summary>For editor tooling: the race list (ticket 63).</summary>
        public void SetRaces(RaceAsset[] raceAssets) => races = raceAssets ?? new RaceAsset[0];

        /// <summary>For editor tooling: the gear list (ticket 61).</summary>
        public void SetGear(GearDefinitionAsset[] gearAssets) => gear = gearAssets ?? new GearDefinitionAsset[0];

        /// <summary>For editor tooling: replaces the whole content list.</summary>
        public void ReplaceContent(PlayerTuningAsset tuningAsset, ProgressionAsset progressionAsset, ClassDefinitionAsset[] classAssets, SkillDefinitionAsset[] skillAssets,
            ModifierDefinitionAsset[] modifierAssets, EnemyDefinitionAsset[] enemyAssets, GateDefinitionAsset[] gateAssets, BossDefinitionAsset[] bossAssets, HubAsset hubAsset, TextSceneAsset[] sceneAssets, PartyScalingAsset scalingAsset, ShopAsset[] shopAssets)
        {
            shops = shopAssets;
            classes = classAssets;
            partyScaling = scalingAsset;
            scenes = sceneAssets;
            hub = hubAsset;
            bosses = bossAssets;
            gates = gateAssets;
            playerTuning = tuningAsset;
            progression = progressionAsset;
            skills = skillAssets;
            modifiers = modifierAssets;
            enemies = enemyAssets;
        }
    }
}
