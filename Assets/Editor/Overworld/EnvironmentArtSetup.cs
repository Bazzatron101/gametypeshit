using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Placeholder art for the overworld (ticket 49): low-poly, flat-shaded meshes made in code (trees, a bush,
    /// rocks, grass, houses, the guild hall, an inn, a shop, a well, a tower, a keep) and a handful of flat
    /// materials, in Assets/Art/Environment. Every file is labelled "AI" so it can be found and replaced (search
    /// l:AI in the Project window). Running it again remakes the meshes in place, keeping their references. It
    /// also makes Assets/Data/Overworld/Environment.asset the first time, with starting numbers; after that it only
    /// fills in art for kinds that have none, so tuning and swapped-in real art survive.
    /// </summary>
    public static class EnvironmentArtSetup
    {
        public const string Folder = "Assets/Art/Environment";
        public const string MeshFolder = Folder + "/Meshes";
        public const string MaterialFolder = Folder + "/Materials";
        public const string EnvironmentPath = "Assets/Data/Overworld/Environment.asset";
        public const string AiLabel = "AI";
        private const string ShaderSource = "Assets/Art/Materials/Greybox_Player.mat";

        [MenuItem("Hunter System/Overworld/Make Placeholder Environment Art")]
        public static void SetUpFromMenu()
        {
            var environment = SetUp();
            Debug.Log($"Environment: {environment.props.Length} nature kinds and {environment.buildings.Length} buildings in {EnvironmentPath}, " +
                      $"placeholder art in {Folder} (labelled {AiLabel}). Rebuild an overworld scene to lay out the towns.");
        }

        /// <summary>For batch mode: Unity -batchmode -executeMethod HunterSystem.Editor.EnvironmentArtSetup.SetUpBatch -quit.</summary>
        public static void SetUpBatch() => SetUp();

        private static readonly Dictionary<string, Color> Colours = new Dictionary<string, Color>
        {
            ["Bark"] = new Color(0.38f, 0.26f, 0.16f),
            ["Pine"] = new Color(0.16f, 0.36f, 0.22f),
            ["Leaves"] = new Color(0.33f, 0.55f, 0.22f),
            ["Bush"] = new Color(0.26f, 0.46f, 0.2f),
            ["Rock"] = new Color(0.5f, 0.49f, 0.47f),
            ["Grass"] = new Color(0.47f, 0.66f, 0.3f),
            ["Plaster"] = new Color(0.87f, 0.82f, 0.7f),
            ["Timber"] = new Color(0.42f, 0.28f, 0.17f),
            ["Thatch"] = new Color(0.72f, 0.6f, 0.34f),
            ["Tiles"] = new Color(0.62f, 0.25f, 0.18f),
            ["Slate"] = new Color(0.3f, 0.33f, 0.4f),
            ["Stone"] = new Color(0.62f, 0.6f, 0.56f),
            ["Door"] = new Color(0.3f, 0.19f, 0.11f),
            ["Banner"] = new Color(0.2f, 0.36f, 0.72f),
            // A look per region (ticket 84).
            ["Whitewash"] = new Color(0.95f, 0.94f, 0.9f),
            ["BlueTiles"] = new Color(0.25f, 0.4f, 0.62f),
            ["Sandstone"] = new Color(0.8f, 0.66f, 0.45f),
            ["GreyStone"] = new Color(0.52f, 0.54f, 0.58f),
            ["SnowSlate"] = new Color(0.85f, 0.88f, 0.92f),
            ["Reed"] = new Color(0.6f, 0.55f, 0.32f),
            ["DarkTimber"] = new Color(0.28f, 0.2f, 0.13f),
            ["Iron"] = new Color(0.25f, 0.25f, 0.27f),
            // Colour on the ground (developer playtest, 2026-11-17): flowers and mushrooms.
            ["Stem"] = new Color(0.3f, 0.52f, 0.22f),
            ["FlowerYellow"] = new Color(0.98f, 0.84f, 0.2f),
            ["FlowerPink"] = new Color(0.93f, 0.45f, 0.66f),
            ["FlowerBlue"] = new Color(0.45f, 0.55f, 0.95f),
            ["FlowerWhite"] = new Color(0.96f, 0.95f, 0.9f),
            ["MushroomStem"] = new Color(0.9f, 0.86f, 0.76f),
            ["CapRed"] = new Color(0.82f, 0.16f, 0.12f),
            ["CapBrown"] = new Color(0.55f, 0.36f, 0.2f),
            // Trades (ticket 85).
            ["Log"] = new Color(0.55f, 0.4f, 0.24f),
            ["Shadow"] = new Color(0.06f, 0.05f, 0.05f),
            ["Ore"] = new Color(0.55f, 0.32f, 0.22f),
            ["Net"] = new Color(0.78f, 0.74f, 0.62f),
            ["Fish"] = new Color(0.7f, 0.74f, 0.78f),
            ["Hull"] = new Color(0.45f, 0.3f, 0.18f),
            // Farmland (ticket 86).
            ["Water"] = new Color(0.3f, 0.55f, 0.8f),
            ["Soil"] = new Color(0.4f, 0.28f, 0.17f),
            ["Wheat"] = new Color(0.87f, 0.73f, 0.28f),
            ["Crop"] = new Color(0.3f, 0.54f, 0.2f),
            // Ticket 173: a lamp's glass of its own (it shared the yellow flowers', which now sway), and pebbles.
            ["LampGlass"] = new Color(1f, 0.88f, 0.45f),
            ["Pebble"] = new Color(0.58f, 0.56f, 0.52f),
            ["Clover"] = new Color(0.36f, 0.58f, 0.25f),
        };

        /// <summary>
        /// Plants that sway in the wind and vary a little in colour (ticket 173): their materials use the foliage shader. The numbers are
        /// how far the top moves, in metres, and the height that moves most.
        /// </summary>
        private static readonly Dictionary<string, (float strength, float height)> Swaying = new Dictionary<string, (float, float)>
        {
            ["Pine"] = (0.22f, 9f), ["Leaves"] = (0.25f, 6f), ["Bush"] = (0.08f, 1.4f), ["Grass"] = (0.12f, 0.6f), ["Clover"] = (0.06f, 0.3f),
            ["Stem"] = (0.1f, 0.45f), ["FlowerYellow"] = (0.1f, 0.45f), ["FlowerPink"] = (0.1f, 0.45f), ["FlowerBlue"] = (0.1f, 0.45f), ["FlowerWhite"] = (0.1f, 0.45f),
            ["Wheat"] = (0.12f, 1.1f), ["Crop"] = (0.05f, 0.5f),
        };

        public const string ShaderFolder = "Assets/Art/Shaders";
        public const string GroundShaderPath = ShaderFolder + "/Ground_AI.shader";
        public const string FoliageShaderPath = ShaderFolder + "/Foliage_AI.shader";

        /// <summary>The blended ground's material (ticket 173): its shader colours the ground by the mesh's vertex colours.</summary>
        public static Material GroundMaterial()
        {
            var path = $"{MaterialFolder}/Env_Ground_AI.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(GroundShaderPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder("Assets/Art", "Environment");
                EnsureFolder(Folder, "Materials");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (shader != null && material.shader != shader) material.shader = shader;
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.06f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            AssetDatabase.SetLabels(material, new[] { AiLabel });
            return material;
        }

        public static EnvironmentAsset SetUp()
        {
            EnsureFolder("Assets/Art", "Environment");
            EnsureFolder(Folder, "Meshes");
            EnsureFolder(Folder, "Materials");
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "Overworld");

            var materials = Colours.Keys.ToDictionary(k => k, MakeMaterial);
            Material[] M(params string[] names) => names.Select(n => materials[n]).ToArray();

            // Nature: id, mesh, materials, and the starting numbers (per hectare, cover, patch size, patch group, scale, slope, clearance, sink, draw distance, shadows).
            var props = new[]
            {
                // An old forest (developer playtest, 2026-11-17): tall, dense woods, with old pines standing over the younger ones.
                Tree(Prop("pine", Save("Pine", Pine()), M("Bark", "Pine"), 110f, 0.45f, 260f, 1, 1.1f, 1.9f, 30f, 4f, 0.3f, 900f, true)),
                Tree(Prop("old-pine", Save("OldPine", OldPine()), M("Bark", "Pine"), 45f, 0.45f, 260f, 1, 0.9f, 1.35f, 28f, 5f, 0.5f, 1000f, true)),
                Tree(Prop("leafy-tree", Save("LeafyTree", LeafyTree()), M("Bark", "Leaves"), 40f, 0.45f, 220f, 2, 1.1f, 1.8f, 22f, 4f, 0.3f, 900f, true)),
                Prop("bush", Save("Bush", Bush()), M("Bush"), 60f, 0.5f, 160f, 1, 0.7f, 1.4f, 30f, 2f, 0.2f, 250f, false),
                Prop("rock", Save("Rock", Rock(3)), M("Rock"), 6f, 0.6f, 90f, 3, 0.6f, 1.6f, 45f, 2f, 0.3f, 400f, false),
                Prop("boulder", Save("Boulder", Rock(11)), M("Rock"), 1.2f, 0.5f, 140f, 4, 2f, 3.5f, 40f, 4f, 0.6f, 600f, true),
                Prop("grass", Save("Grass", GrassTuft()), M("Grass"), 900f, 0.75f, 60f, 5, 0.7f, 1.3f, 35f, 0.5f, 0.05f, 90f, false),
                // Flowers in meadow patches and mushrooms in the woods (developer playtest, 2026-11-17): colour on the ground.
                Prop("flowers-yellow", Save("FlowersYellow", Flowers(41)), M("Stem", "FlowerYellow"), 220f, 0.35f, 45f, 7, 0.8f, 1.3f, 30f, 1f, 0.02f, 140f, false),
                Prop("flowers-pink", Save("FlowersPink", Flowers(42)), M("Stem", "FlowerPink"), 180f, 0.3f, 40f, 8, 0.8f, 1.3f, 30f, 1f, 0.02f, 140f, false),
                Prop("flowers-blue", Save("FlowersBlue", Flowers(43)), M("Stem", "FlowerBlue"), 160f, 0.3f, 50f, 9, 0.8f, 1.3f, 30f, 1f, 0.02f, 140f, false),
                Prop("flowers-white", Save("FlowersWhite", Flowers(44)), M("Stem", "FlowerWhite"), 200f, 0.3f, 35f, 10, 0.8f, 1.2f, 30f, 1f, 0.02f, 140f, false),
                Prop("red-mushroom", Save("RedMushroom", Mushrooms(51)), M("MushroomStem", "CapRed"), 60f, 0.45f, 260f, 1, 0.7f, 1.4f, 30f, 1.5f, 0.02f, 110f, false),
                Prop("brown-mushroom", Save("BrownMushroom", Mushrooms(52)), M("MushroomStem", "CapBrown"), 90f, 0.45f, 260f, 1, 0.7f, 1.4f, 30f, 1.5f, 0.02f, 110f, false),
                // Large boulders under the mountains (developer playtest, 2026-11-17): only near steep ground.
                NearSteep(Prop("mountain-boulder", Save("MountainBoulder", Rock(17)), M("Rock"), 5f, 0.9f, 200f, 6, 3.5f, 7f, 40f, 4f, 1.2f, 1000f, true), 35f, 28f),
            };
            foreach (var kind in props) Vary(kind);

            // Ground cover round the camera (ticket 173): thick, small, unshadowed, thinning with distance.
            var cover = new[]
            {
                Cover("tufts", Save("CoverTuft", GrassTuft()), M("Grass"), 2.2f, 0.85f, 25f, 0, 0.5f, 1.1f, 40f, 50f),
                Cover("clover", Save("Clover", Clover()), M("Clover"), 1.2f, 0.45f, 9f, 1, 0.7f, 1.3f, 30f, 35f),
                Cover("meadow-flowers", Save("MeadowFlowers", Flowers(61)), M("Stem", "FlowerYellow"), 0.25f, 0.3f, 14f, 2, 0.6f, 1f, 28f, 45f),
                Cover("pink-flowers", Save("PinkFlowers", Flowers(62)), M("Stem", "FlowerPink"), 0.18f, 0.25f, 11f, 3, 0.6f, 1f, 28f, 45f),
                Cover("small-bushes", Save("SmallBush", SmallBush()), M("Bush"), 0.05f, 0.5f, 30f, 4, 0.5f, 0.9f, 30f, 60f),
                Cover("pebbles", Save("Pebbles", Pebbles()), M("Pebble"), 0.35f, 0.6f, 12f, 5, 0.6f, 1.4f, 45f, 35f),
            };
            var buildings = new[]
            {
                Building("guild-hall", "hall", new Vector2(12f, 9f), Save("GuildHall", Hall()), M("Stone", "Slate", "Door", "Banner")),
                Building("inn", "inn", new Vector2(9f, 7f), Save("Inn", House(9f, 7f, 5.5f, 2.6f)), M("Plaster", "Tiles", "Door", "Timber")),
                Building("shop", "shop", new Vector2(6f, 6f), Save("Shop", Shop()), M("Plaster", "Tiles", "Door", "Banner")),
                Building("house", "house", new Vector2(6f, 5f), Save("House", House(6f, 5f, 3f, 2f)), M("Plaster", "Thatch", "Door", "Timber")),
                Building("cottage", "house", new Vector2(5f, 4.5f), Save("Cottage", House(5f, 4.5f, 2.6f, 1.8f)), M("Plaster", "Tiles", "Door", "Timber")),
                Building("long-house", "house", new Vector2(8f, 5f), Save("LongHouse", House(8f, 5f, 3f, 2.2f)), M("Timber", "Thatch", "Door", "Plaster")),
                Building("well", "well", new Vector2(2.4f, 2.4f), Save("Well", Well()), M("Stone", "Tiles", "Timber")),
                Building("tower", "tower", new Vector2(5.5f, 5.5f), Save("Tower", Tower()), M("Stone", "Slate")),
                Building("keep", "keep", new Vector2(14f, 14f), Save("Keep", Keep()), M("Stone", "Slate", "Door", "Banner")), // bigger: seen from far off (ticket 88)
                // More kinds, with a purpose (ticket 84).
                Building("two-storey-house", "house", new Vector2(6f, 6f), Save("TwoStoreyHouse", House(6f, 6f, 5.5f, 2.4f)), M("Plaster", "Tiles", "Door", "Timber")),
                Building("small-cottage", "house", new Vector2(4.5f, 4f), Save("SmallCottage", House(4.5f, 4f, 2.4f, 1.7f)), M("Plaster", "Thatch", "Door", "Timber")),
                Building("smithy", "smithy", new Vector2(7f, 6f), Save("Smithy", Smithy()), M("Stone", "Slate", "Door", "Iron")),
                Building("chapel", "chapel", new Vector2(6f, 11f), Save("Chapel", Chapel()), M("Stone", "Slate", "Door", "Banner")),
                Building("stables", "stables", new Vector2(11f, 5f), Save("Stables", House(11f, 5f, 2.6f, 1.6f)), M("Timber", "Thatch", "Door", "Timber")),
                Building("barn", "barn", new Vector2(9f, 7f), Save("Barn", House(9f, 7f, 3.6f, 3.2f)), M("Timber", "Thatch", "Door", "Timber")),
                Building("warehouse", "warehouse", new Vector2(10f, 8f), Save("Warehouse", House(10f, 8f, 4.2f, 2.2f)), M("Timber", "Tiles", "Door", "Timber")),
                Building("workshop", "workshop", new Vector2(7f, 5f), Save("Workshop", Workshop()), M("Plaster", "Tiles", "Door", "Timber")),
                Building("market-hall", "market", new Vector2(9f, 7f), Save("MarketHall", MarketHall()), M("Stone", "Tiles", "Timber", "Banner")),
                // Trades (ticket 85): in the place's streets, and round it.
                Building("sawmill", "sawmill", new Vector2(10f, 7f), Save("Sawmill", Sawmill()), M("Timber", "Thatch", "Log", "Iron")),
                Building("woodyard", "woodyard", new Vector2(9f, 7f), Save("Woodyard", Woodyard()), M("Timber", "Log", "Thatch")),
                Building("log-pile", "log-pile", new Vector2(4.5f, 2.6f), Save("LogPile", LogPile()), M("Log", "Timber")),
                Building("stump", "stump", new Vector2(0.9f, 0.9f), Save("Stump", Stump()), M("Log", "Timber"), walkable: true),
                Building("mine", "mine", new Vector2(7f, 5f), Save("MineEntrance", MineEntrance()), M("Rock", "Timber", "Shadow")),
                Building("spoil-heap", "spoil", new Vector2(5f, 5f), Save("SpoilHeap", SpoilHeap()), M("Rock", "Ore")),
                Building("cart-track", "track", new Vector2(1.6f, 4f), Save("CartTrack", CartTrack()), M("Timber", "Iron"), walkable: true),
                Building("ore-cart", "ore-cart", new Vector2(1.4f, 2f), Save("OreCart", OreCart()), M("Iron", "Ore", "Timber")),
                Building("smelter", "smelter", new Vector2(7f, 6f), Save("Smelter", Smelter()), M("Stone", "Slate", "Door", "Shadow")),
                Building("net-shed", "net-shed", new Vector2(6f, 4.5f), Save("NetShed", NetShed()), M("Timber", "Thatch", "Door", "Net")),
                Building("fish-racks", "fish-racks", new Vector2(5f, 2f), Save("FishRacks", FishRacks()), M("Timber", "Fish")),
                Building("boat", "boat", new Vector2(2.2f, 5f), Save("Boat", Boat()), M("Hull", "Timber", "Net")),
                Building("granary", "granary", new Vector2(6f, 6f), Save("Granary", Granary()), M("Timber", "Thatch", "Door", "Stone")),
                // The life round the buildings (ticket 87): small props, drawn instanced; only the fence blocks.
                Small("lamp-post", TownProps.Lamp, new Vector2(0.5f, 0.5f), Save("LampPost", LampPost()), M("Iron", "LampGlass")),
                Small("market-stall", TownProps.Stall, new Vector2(3.2f, 2.2f), Save("MarketStall", MarketStall()), M("Timber", "Banner", "Tiles")),
                Small("cart", TownProps.Cart, new Vector2(1.8f, 2.8f), Save("Cart", Cart()), M("Timber", "Iron")),
                Small("crate", TownProps.Crate, new Vector2(0.9f, 0.9f), Save("Crate", Crate()), M("Timber", "Door")),
                Small("barrel", TownProps.Barrel, new Vector2(0.85f, 0.85f), Save("Barrel", Barrel()), M("Timber", "Iron")),
                Small("sign", TownProps.Sign, new Vector2(1f, 0.4f), Save("Sign", Sign()), M("Timber", "Banner")),
                Small("bench", TownProps.Bench, new Vector2(1.7f, 0.6f), Save("Bench", Bench()), M("Timber", "Stone")),
                Small("washing-line", TownProps.WashingLine, new Vector2(3f, 0.4f), Save("WashingLine", WashingLine()), M("Timber", "Iron", "Whitewash")),
                // A castle's curtain wall (ticket 88): the pieces block; the lintel over a gate is walked under.
                Small("wall-segment", CastleWalls.Segment, new Vector2(6f, CastleWalls.Thickness), Save("WallSegment", WallSegment()), M("Stone", "Slate"), walkable: false),
                Small("wall-tower", CastleWalls.Tower, new Vector2(6f, 6f), Save("WallTower", WallTower()), M("Stone", "Slate"), walkable: false),
                Small("gate-tower", CastleWalls.GateTower, new Vector2(4f, 5.5f), Save("GateTower", GateTower()), M("Stone", "Slate"), walkable: false),
                Small("gate-arch", CastleWalls.Arch, new Vector2(7.2f, 3f), Save("GateArch", GateArch()), M("Stone", "Iron")),
                // Farmland round villages and castles (ticket 86): fields are walked through; the house, barn and mill block.
                Field("wheat-field", FarmFields.Wheat, new Vector2(18f, 12f), Save("WheatField", FieldRows(18f, 12f, 0.7f, 1)), M("Soil", "Wheat")),
                Field("vegetable-field", FarmFields.Vegetables, new Vector2(12f, 10f), Save("VegetableField", FieldRows(12f, 10f, 0.3f, 1)), M("Soil", "Crop")),
                Field("orchard", FarmFields.Orchard, new Vector2(16f, 16f), Save("Orchard", OrchardField()), M("Grass", "Bark", "Leaves")),
                Field("pasture", FarmFields.Pasture, new Vector2(22f, 16f), Save("Pasture", PastureField()), M("Grass", "Whitewash")),
                Building("farmhouse", FarmFields.Farmhouse, new Vector2(7f, 5.5f), Save("Farmhouse", House(7f, 5.5f, 3f, 2.4f)), M("Timber", "Thatch", "Door", "Plaster")),
                Building("windmill", FarmFields.Windmill, new Vector2(5.5f, 5.5f), Save("Windmill", Windmill()), M("Plaster", "Thatch", "Timber")),
                Small("fountain", TownProps.Fountain, new Vector2(4.6f, 4.6f), Save("Fountain", FountainMesh()), M("Stone", "Water"), walkable: false), // the guild town's square (ticket 89)
                Small("fence", TownProps.Fence, new Vector2(3f, 1.5f), Save("Fence", Fence()), M("Timber"), walkable: false), // blocks, as a footprint does
            };

            // A look per region (ticket 84): the same buildings in each region's own materials.
            EnvironmentAsset.MaterialSwap Swap(string from, string to) => new EnvironmentAsset.MaterialSwap { from = materials[from], to = materials[to] };
            var looks = new[]
            {
                new EnvironmentAsset.RegionLook { region = "greenmarch" }, // the kinds' own: plaster, thatch, red tiles, timber
                new EnvironmentAsset.RegionLook { region = "brokenstone", swaps = new[] { Swap("Plaster", "Stone"), Swap("Thatch", "Slate"), Swap("Tiles", "Slate"), Swap("Timber", "Stone") } },
                new EnvironmentAsset.RegionLook { region = "saltreach", swaps = new[] { Swap("Plaster", "Whitewash"), Swap("Tiles", "BlueTiles"), Swap("Thatch", "BlueTiles") } },
                new EnvironmentAsset.RegionLook { region = "fenward", swaps = new[] { Swap("Plaster", "DarkTimber"), Swap("Tiles", "Reed"), Swap("Thatch", "Reed"), Swap("Timber", "DarkTimber") } },
                new EnvironmentAsset.RegionLook { region = "ashen", swaps = new[] { Swap("Plaster", "Sandstone"), Swap("Thatch", "Tiles"), Swap("Stone", "Sandstone") } },
                new EnvironmentAsset.RegionLook { region = "riftlands", swaps = new[] { Swap("Plaster", "GreyStone"), Swap("Thatch", "SnowSlate"), Swap("Tiles", "SnowSlate"), Swap("Slate", "SnowSlate"), Swap("Stone", "GreyStone") } },
            };

            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentPath);
            if (environment == null)
            {
                environment = ScriptableObject.CreateInstance<EnvironmentAsset>();
                environment.props = props;
                environment.cover = cover;
                environment.buildings = buildings;
                environment.regionLooks = looks;
                AssetDatabase.CreateAsset(environment, EnvironmentPath);
            }
            else
            {
                // Keep the numbers and any real art; fill in what is missing, and add kinds that are new.
                environment.props = Merge(environment.props, props, k => k.id, (have, made) =>
                {
                    if (have.mesh == null) { have.mesh = made.mesh; have.materials = made.materials; }
                    have.tree |= made.tree; // forest, for a place's trade (ticket 85)
                    if (!made.castShadows && (have.id == "bush" || have.id == "rock")) have.castShadows = false; // small dressing casts none (ticket 170)
                    if (have.maxTilt == 0f && have.edgeSoftness == 0f && have.clearings == 0f) // variety (ticket 173), once
                    {
                        have.maxTilt = made.maxTilt; have.heightJitter = made.heightJitter; have.edgeSoftness = made.edgeSoftness;
                        have.clearings = made.clearings; have.clearingSize = made.clearingSize;
                    }
                });
                environment.cover = Merge(environment.cover, cover, k => k.id, (have, made) => { if (have.mesh == null) { have.mesh = made.mesh; have.materials = made.materials; } });
                environment.buildings = Merge(environment.buildings, buildings, k => k.id, (have, made) =>
                {
                    if (have.mesh == null) { have.mesh = made.mesh; have.materials = made.materials; }
                    have.walkable |= made.walkable;
                    have.instanced |= made.instanced; // small props (ticket 87)
                    if (!have.instanced && LongReach.Contains(have.role) && have.farDistance <= 900f) have.farDistance = 2500f; // towns read from afar (ticket 170)
                    if (have.id == "keep" && have.footprint == new Vector2(11f, 11f)) have.footprint = made.footprint; // the bigger keep (ticket 88)
                    if (have.id == "fence" && have.footprint.y < 1.5f) have.footprint = made.footprint; // thick enough to block the ground's cells (ticket 89)
                    if (have.id == "lamp-post" && have.materials != null && have.materials.Length > 1 && have.materials[1] == materials["FlowerYellow"]) have.materials = made.materials; // its own glass (ticket 173)
                });
                environment.regionLooks = Merge(environment.regionLooks, looks, l => l.region, (have, made) => { if (have.swaps == null || have.swaps.Length == 0) have.swaps = made.swaps; });
                EditorUtility.SetDirty(environment);
            }
            InteriorArtSetup.Dress(environment, MakeMaterial); // buildings you walk into, and their furniture (ticket 172)
            AssetDatabase.SaveAssets();
            return environment;
        }

        private static readonly System.Collections.Generic.HashSet<string> LongReach = new System.Collections.Generic.HashSet<string> { "keep", "castle", "wall", "tower", "hall", "gate" };

        private static T[] Merge<T>(T[] have, T[] made, Func<T, string> id, Action<T, T> fill) where T : class
        {
            var list = (have ?? new T[0]).Where(h => h != null).ToList();
            foreach (var m in made)
            {
                var existing = list.FirstOrDefault(h => id(h) == id(m));
                if (existing == null) list.Add(m);
                else fill(existing, m);
            }
            return list.ToArray();
        }

        private static EnvironmentAsset.PropKind Prop(string id, Mesh mesh, Material[] materials, float perHectare, float cover, float patch, int group,
            float minScale, float maxScale, float slope, float clearance, float sink, float draw, bool shadows) => new EnvironmentAsset.PropKind
        {
            id = id, mesh = mesh, materials = materials, perHectare = perHectare, cover = cover, patchSize = patch, patchGroup = group,
            minScale = minScale, maxScale = maxScale, maxSlope = slope, clearance = clearance, sink = sink, drawDistance = draw, castShadows = shadows,
        };

        /// <summary>
        /// Each kind's variety (ticket 173): trees lean a little and grow in clumps with soft edges and clearings; rocks lean more; small
        /// plants vary most in height.
        /// </summary>
        private static void Vary(EnvironmentAsset.PropKind kind)
        {
            var big = kind.tree || kind.id.Contains("boulder");
            kind.maxTilt = kind.tree ? 4f : kind.id.Contains("rock") || kind.id.Contains("boulder") ? 12f : 8f;
            kind.heightJitter = kind.tree ? 0.18f : 0.25f;
            kind.edgeSoftness = big ? 0.4f : 0.3f;
            kind.clearings = kind.tree ? 0.15f : 0.05f;
            kind.clearingSize = kind.tree ? 40f : 15f;
        }

        private static EnvironmentAsset.CoverKind Cover(string id, Mesh mesh, Material[] materials, float perSquareMetre, float cover, float patch, int group,
            float minScale, float maxScale, float slope, float draw) => new EnvironmentAsset.CoverKind
        {
            id = id, mesh = mesh, materials = materials, perSquareMetre = perSquareMetre, cover = cover, patchSize = patch, patchGroup = group,
            minScale = minScale, maxScale = maxScale, maxSlope = slope, drawDistance = draw, fullWithin = 0.45f, clearance = 0.5f, sink = 0.03f,
        };

        /// <summary>Three-leafed clover, low to the ground.</summary>
        private static Mesh Clover()
        {
            var kit = new MeshKit(1);
            for (var i = 0; i < 6; i++)
            {
                var a = i * 1.9f;
                var at = new Vector3(Mathf.Cos(a) * 0.08f, 0f, Mathf.Sin(a) * 0.08f);
                kit.Blade(0, at, 0.06f, 0.14f + 0.03f * (i % 2), new Vector3(Mathf.Cos(a) * 0.1f, 0f, Mathf.Sin(a) * 0.1f), a);
            }
            return kit.Build();
        }

        /// <summary>A low bush, smaller than the scattered ones.</summary>
        private static Mesh SmallBush()
        {
            var kit = new MeshKit(1);
            kit.Blob(0, new Vector3(0f, 0.35f, 0f), new Vector3(0.55f, 0.4f, 0.5f), 77);
            kit.Blob(0, new Vector3(0.3f, 0.25f, 0.2f), new Vector3(0.35f, 0.28f, 0.32f), 78);
            return kit.Build();
        }

        /// <summary>A few pebbles lying together.</summary>
        private static Mesh Pebbles()
        {
            var kit = new MeshKit(1);
            kit.Blob(0, new Vector3(0f, 0.04f, 0f), new Vector3(0.12f, 0.07f, 0.1f), 81, 0.25f);
            kit.Blob(0, new Vector3(0.2f, 0.03f, 0.1f), new Vector3(0.08f, 0.05f, 0.07f), 82, 0.25f);
            kit.Blob(0, new Vector3(-0.12f, 0.025f, 0.18f), new Vector3(0.06f, 0.04f, 0.06f), 83, 0.25f);
            return kit.Build();
        }

        private static EnvironmentAsset.PropKind NearSteep(EnvironmentAsset.PropKind kind, float within, float degrees)
        {
            kind.nearSteepWithin = within;
            kind.steepDegrees = degrees;
            return kind;
        }

        private static EnvironmentAsset.BuildingKind Building(string id, string role, Vector2 footprint, Mesh mesh, Material[] materials, bool walkable = false) =>
            new EnvironmentAsset.BuildingKind { id = id, role = role, footprint = footprint, mesh = mesh, materials = materials, walkable = walkable };

        /// <summary>A small prop (ticket 87): drawn instanced, and walked through unless <paramref name="walkable"/> is off.</summary>
        private static EnvironmentAsset.BuildingKind Small(string id, string role, Vector2 footprint, Mesh mesh, Material[] materials, bool walkable = true)
        {
            var kind = Building(id, role, footprint, mesh, materials, walkable);
            kind.instanced = true;
            return kind;
        }

        /// <summary>A field or pasture (ticket 86): flat, walked through and drawn instanced, far enough off to see farmland from a hill.</summary>
        private static EnvironmentAsset.BuildingKind Field(string id, string role, Vector2 footprint, Mesh mesh, Material[] materials)
        {
            var kind = Small(id, role, footprint, mesh, materials);
            kind.drawDistance = 420f;
            return kind;
        }

        private static EnvironmentAsset.PropKind Tree(EnvironmentAsset.PropKind kind)
        {
            kind.tree = true;
            return kind;
        }

        // --- Assets --------------------------------------------------------------------------------------

        private static Material MakeMaterial(string name)
        {
            var path = $"{MaterialFolder}/Env_{name}_AI.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var template = AssetDatabase.LoadAssetAtPath<Material>(ShaderSource);
                var shader = template != null ? template.shader : Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            var colour = Colours[name];
            // Plants sway and vary in colour (ticket 173): the foliage shader, keeping the colour.
            if (Swaying.TryGetValue(name, out var wind) && AssetDatabase.LoadAssetAtPath<Shader>(FoliageShaderPath) is { } foliage)
            {
                if (material.shader != foliage) material.shader = foliage;
                material.SetFloat("_WindStrength", wind.strength);
                material.SetFloat("_WindHeight", wind.height);
                material.SetFloat("_WindSpeed", name == "Pine" || name == "Leaves" ? 1.1f : 1.8f);
                material.SetFloat("_HueVariation", name.StartsWith("Flower") ? 0.15f : 0.3f);
            }
            material.color = colour;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
            material.enableInstancing = true; // nature is drawn instanced
            EditorUtility.SetDirty(material);
            AssetDatabase.SetLabels(material, new[] { AiLabel });
            return material;
        }

        /// <summary>Saves the mesh at its path, or copies it into the mesh already there so references to it hold.</summary>
        private static Mesh Save(string name, Mesh made)
        {
            var path = $"{MeshFolder}/Env_{name}_AI.asset";
            made.name = $"Env_{name}_AI";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            Mesh mesh;
            if (existing == null)
            {
                AssetDatabase.CreateAsset(made, path);
                mesh = made;
            }
            else
            {
                existing.Clear();
                existing.vertices = made.vertices;
                existing.normals = made.normals;
                existing.subMeshCount = made.subMeshCount;
                for (var i = 0; i < made.subMeshCount; i++) existing.SetTriangles(made.GetTriangles(i), i);
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(made);
                mesh = existing;
            }
            AssetDatabase.SetLabels(mesh, new[] { AiLabel });
            return mesh;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        // --- Shapes (door to +Z, standing on the origin) ---------------------------------------------------

        private static Mesh Pine()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 0.25f, 0.18f, 1.6f, 6);
            kit.Cone(1, new Vector3(0f, 1.2f, 0f), 1.7f, 2.4f, 7);
            kit.Cone(1, new Vector3(0f, 2.6f, 0f), 1.3f, 2.1f, 7, 0.4f);
            kit.Cone(1, new Vector3(0f, 3.9f, 0f), 0.9f, 2.0f, 7, 0.8f);
            return kit.Build();
        }

        /// <summary>An old pine: a tall bare trunk and a narrow crown high up, about 20 m in all.</summary>
        private static Mesh OldPine()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 0.55f, 0.3f, 10f, 7);
            kit.Cone(1, new Vector3(0f, 7.5f, 0f), 3.2f, 5.0f, 8);
            kit.Cone(1, new Vector3(0f, 10.5f, 0f), 2.6f, 4.4f, 8, 0.4f);
            kit.Cone(1, new Vector3(0f, 13.5f, 0f), 2.0f, 4.0f, 8, 0.8f);
            kit.Cone(1, new Vector3(0f, 16.5f, 0f), 1.3f, 3.6f, 8, 1.2f);
            return kit.Build();
        }

        /// <summary>A small cluster of flowers: stems (submesh 0) and round heads (submesh 1).</summary>
        private static Mesh Flowers(int seed)
        {
            var kit = new MeshKit(2);
            var random = new System.Random(seed);
            for (var i = 0; i < 6; i++)
            {
                var a = i * 1.05f + (float)random.NextDouble();
                var r = 0.08f + 0.2f * (float)random.NextDouble();
                var at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                var height = 0.28f + 0.2f * (float)random.NextDouble();
                kit.Prism(0, at, 0.015f, 0.012f, height, 4);
                kit.Blob(1, at + new Vector3(0f, height + 0.03f, 0f), new Vector3(0.09f, 0.06f, 0.09f), seed * 10 + i, 0.1f);
            }
            return kit.Build();
        }

        /// <summary>A few mushrooms of different sizes: pale stems (submesh 0) and domed caps (submesh 1).</summary>
        private static Mesh Mushrooms(int seed)
        {
            var kit = new MeshKit(2);
            var random = new System.Random(seed);
            for (var i = 0; i < 3; i++)
            {
                var a = i * 2.1f + (float)random.NextDouble();
                var r = i == 0 ? 0f : 0.15f + 0.1f * (float)random.NextDouble();
                var at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                var size = i == 0 ? 1f : 0.55f + 0.25f * (float)random.NextDouble();
                kit.Prism(0, at, 0.045f * size, 0.035f * size, 0.18f * size, 6);
                kit.Blob(1, at + new Vector3(0f, 0.2f * size, 0f), new Vector3(0.26f, 0.12f, 0.26f) * size, seed * 10 + i, 0.08f);
            }
            return kit.Build();
        }

        private static Mesh LeafyTree()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 0.32f, 0.22f, 2.4f, 6);
            kit.Blob(1, new Vector3(0f, 3.6f, 0f), new Vector3(2.1f, 1.7f, 2.1f), 21);
            kit.Blob(1, new Vector3(0.9f, 3.0f, 0.5f), new Vector3(1.2f, 1.0f, 1.2f), 22);
            kit.Blob(1, new Vector3(-0.8f, 3.2f, -0.6f), new Vector3(1.1f, 0.9f, 1.1f), 23);
            return kit.Build();
        }

        private static Mesh Bush()
        {
            var kit = new MeshKit(1);
            kit.Blob(0, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.6f, 0.9f), 31);
            kit.Blob(0, new Vector3(0.5f, 0.35f, 0.3f), new Vector3(0.55f, 0.45f, 0.55f), 32);
            return kit.Build();
        }

        private static Mesh Rock(int seed)
        {
            var kit = new MeshKit(1);
            kit.Blob(0, new Vector3(0f, 0.35f, 0f), new Vector3(1f, 0.65f, 0.85f), seed, 0.3f);
            return kit.Build();
        }

        private static Mesh GrassTuft()
        {
            var kit = new MeshKit(1);
            for (var i = 0; i < 5; i++)
            {
                var a = i * 2.4f;
                var at = new Vector3(Mathf.Cos(a) * 0.12f, 0f, Mathf.Sin(a) * 0.12f);
                var lean = new Vector3(Mathf.Cos(a) * 0.12f, 0f, Mathf.Sin(a) * 0.12f);
                kit.Blade(0, at, 0.05f, 0.45f + 0.08f * (i % 3), lean, a);
            }
            return kit.Build();
        }

        /// <summary>Walls, a gable roof with its ridge along X, a door on +Z and timber corner posts.</summary>
        private static Mesh House(float width, float depth, float wallHeight, float roofHeight)
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-width / 2f, 0f, -depth / 2f), new Vector3(width / 2f, wallHeight, depth / 2f));
            kit.Gable(1, width + 0.6f, depth + 0.8f, wallHeight, roofHeight);
            kit.Box(2, new Vector3(-0.6f, 0f, depth / 2f - 0.05f), new Vector3(0.6f, 2.1f, depth / 2f + 0.08f));
            foreach (var x in new[] { -width / 2f, width / 2f })
            foreach (var z in new[] { -depth / 2f, depth / 2f })
                kit.Box(3, new Vector3(x - 0.15f, 0f, z - 0.15f), new Vector3(x + 0.15f, wallHeight, z + 0.15f));
            return kit.Build();
        }

        /// <summary>A smithy: a stone house with a big chimney and an anvil out front.</summary>
        private static Mesh Smithy()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-3.5f, 0f, -3f), new Vector3(3.5f, 3f, 3f));
            kit.Gable(1, 7.6f, 6.8f, 3f, 1.8f);
            kit.Box(2, new Vector3(-0.7f, 0f, 2.95f), new Vector3(0.7f, 2.2f, 3.08f));
            kit.Box(0, new Vector3(2f, 0f, -2.5f), new Vector3(3.3f, 6.5f, -1.2f)); // the chimney
            kit.Box(3, new Vector3(-2.2f, 0f, 3.6f), new Vector3(-1.4f, 0.7f, 4.1f)); // the anvil
            kit.Box(3, new Vector3(-2.5f, 0.7f, 3.5f), new Vector3(-1.1f, 0.9f, 4.2f));
            return kit.Build();
        }

        /// <summary>A chapel: a long, tall nave with a bell tower over the door.</summary>
        private static Mesh Chapel()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-3f, 0f, -5.5f), new Vector3(3f, 5f, 5.5f));
            kit.Gable(1, 6.6f, 11.4f, 5f, 3.4f);
            kit.Box(0, new Vector3(-1.5f, 0f, 3.5f), new Vector3(1.5f, 10f, 5.5f)); // the tower at the front
            kit.Cone(1, new Vector3(0f, 10f, 4.5f), 2f, 4f, 4, Mathf.PI / 4f);
            kit.Box(2, new Vector3(-0.8f, 0f, 5.45f), new Vector3(0.8f, 2.8f, 5.6f));
            kit.Box(3, new Vector3(-0.5f, 6.5f, 5.5f), new Vector3(0.5f, 8f, 5.6f)); // the bell window
            return kit.Build();
        }

        /// <summary>A workshop: a house with a lean-to shelter on one side.</summary>
        private static Mesh Workshop()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-3.5f, 0f, -2.5f), new Vector3(1.5f, 3f, 2.5f));
            kit.Gable(1, 5.6f, 5.8f, 3f, 1.8f);
            kit.Box(2, new Vector3(-1.6f, 0f, 2.45f), new Vector3(-0.4f, 2.1f, 2.58f));
            kit.Slab(1, new Vector3(3.5f, 2f, -2.5f), new Vector3(1.5f, 2.8f, 2.5f), 0.1f); // the lean-to roof
            foreach (var z in new[] { -2.3f, 2.3f }) kit.Box(3, new Vector3(3.3f, 0f, z - 0.12f), new Vector3(3.55f, 2.1f, z + 0.12f));
            return kit.Build();
        }

        /// <summary>A market hall: a roof on posts, open underneath, over a stone floor.</summary>
        private static Mesh MarketHall()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-4.5f, 0f, -3.5f), new Vector3(4.5f, 0.3f, 3.5f));
            foreach (var x in new[] { -4.2f, 0f, 4.2f })
            foreach (var z in new[] { -3.2f, 3.2f })
                kit.Box(2, new Vector3(x - 0.2f, 0.3f, z - 0.2f), new Vector3(x + 0.2f, 3.6f, z + 0.2f));
            kit.Gable(1, 9.8f, 7.8f, 3.6f, 2.2f);
            kit.Box(3, new Vector3(-0.6f, 2.6f, 3.4f), new Vector3(0.6f, 3.6f, 3.5f)); // a banner over the front
            return kit.Build();
        }

        private static Mesh Shop()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-3f, 0f, -3f), new Vector3(3f, 3.2f, 3f));
            kit.Gable(1, 6.6f, 6.8f, 3.2f, 2f);
            kit.Box(2, new Vector3(-0.6f, 0f, 2.95f), new Vector3(0.6f, 2.1f, 3.08f));
            kit.Slab(3, new Vector3(-2.8f, 2.4f, 3f), new Vector3(2.8f, 2.0f, 4.4f), 0.08f); // the awning over the counter
            return kit.Build();
        }

        private static Mesh Hall()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-6f, 0f, -4.5f), new Vector3(6f, 5f, 4.5f));
            kit.Gable(1, 12.8f, 10f, 5f, 3.2f);
            kit.Box(0, new Vector3(-1.6f, 0f, 4.4f), new Vector3(1.6f, 0.5f, 5.6f)); // the steps
            kit.Box(2, new Vector3(-1.1f, 0.5f, 4.45f), new Vector3(1.1f, 3.4f, 4.6f));
            kit.Box(3, new Vector3(-4.5f, 2f, 4.5f), new Vector3(-3.1f, 4.4f, 4.6f)); // banners either side of the door
            kit.Box(3, new Vector3(3.1f, 2f, 4.5f), new Vector3(4.5f, 4.4f, 4.6f));
            kit.Prism(0, new Vector3(4.5f, 0f, -2.5f), 1.4f, 1.4f, 8.5f, 6); // a bell tower at the back
            kit.Cone(1, new Vector3(4.5f, 8.5f, -2.5f), 1.8f, 2.6f, 6);
            return kit.Build();
        }

        private static Mesh Well()
        {
            var kit = new MeshKit(3);
            kit.Prism(0, Vector3.zero, 1.05f, 1.05f, 0.9f, 8);
            kit.Box(2, new Vector3(-0.95f, 0.9f, -0.1f), new Vector3(-0.8f, 2.3f, 0.1f));
            kit.Box(2, new Vector3(0.8f, 0.9f, -0.1f), new Vector3(0.95f, 2.3f, 0.1f));
            kit.Gable(1, 2.4f, 1.6f, 2.3f, 0.7f);
            return kit.Build();
        }

        private static Mesh Tower()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 2.75f, 2.5f, 10f, 8);
            kit.Cone(1, new Vector3(0f, 10f, 0f), 3.2f, 4f, 8);
            return kit.Build();
        }

        /// <summary>A run of curtain wall along X, six metres: a stone wall with a walkway behind a row of merlons on its outer (+Z) face.</summary>
        private static Mesh WallSegment()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-3f, 0f, -1.5f), new Vector3(3f, 5f, 1.5f));
            kit.Box(1, new Vector3(-3f, 5f, -1.5f), new Vector3(3f, 5.12f, 1.5f)); // the walkway's slate
            for (var i = 0; i < 4; i++)
                kit.Box(0, new Vector3(-3f + 0.2f + i * 1.5f, 5.12f, 0.7f), new Vector3(-3f + 1.0f + i * 1.5f, 6.1f, 1.5f));
            return kit.Build();
        }

        /// <summary>A corner or mid-run wall tower: a round stone drum above the wall with a battlemented top and a slate cap.</summary>
        private static Mesh WallTower()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 3.1f, 2.8f, 8f, 8);
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI / 4f;
                var c = new Vector3(Mathf.Cos(a) * 2.7f, 8f, Mathf.Sin(a) * 2.7f);
                kit.Box(0, c - new Vector3(0.45f, 0f, 0.45f), c + new Vector3(0.45f, 1f, 0.45f));
            }
            kit.Cone(1, new Vector3(0f, 8f, 0f), 2.2f, 2.6f, 8);
            return kit.Build();
        }

        /// <summary>One of a gatehouse's two towers: a tall square tower with a slate roof (the road runs between a pair).</summary>
        private static Mesh GateTower()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-2f, 0f, -2.75f), new Vector3(2f, 8.5f, 2.75f));
            for (var i = 0; i < 3; i++)
            {
                kit.Box(0, new Vector3(-2f + 0.1f + i * 1.3f, 8.5f, 2.0f), new Vector3(-2f + 0.9f + i * 1.3f, 9.4f, 2.75f));
                kit.Box(0, new Vector3(-2f + 0.1f + i * 1.3f, 8.5f, -2.75f), new Vector3(-2f + 0.9f + i * 1.3f, 9.4f, -2.0f));
            }
            kit.Gable(1, 4.2f, 5.7f, 8.5f, 2.2f);
            return kit.Build();
        }

        /// <summary>The lintel over a gate: a stone beam and an iron portcullis raised above head height; the way under it is walked.</summary>
        private static Mesh GateArch()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-3.6f, 4.4f, -1.5f), new Vector3(3.6f, 7f, 1.5f));
            for (var x = -3f; x <= 3.01f; x += 1f) kit.Box(1, new Vector3(x - 0.06f, 3.6f, -0.06f), new Vector3(x + 0.06f, 4.4f, 0.06f));
            return kit.Build();
        }

        private static Mesh Keep()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-6.5f, 0f, -6.5f), new Vector3(6.5f, 14f, 6.5f));
            for (var i = 0; i < 7; i++) // battlements round the top
            {
                var t = -6.5f + 0.4f + i * 1.8f;
                kit.Box(0, new Vector3(t, 14f, 6f), new Vector3(t + 1f, 15.3f, 6.5f));
                kit.Box(0, new Vector3(t, 14f, -6.5f), new Vector3(t + 1f, 15.3f, -6f));
                kit.Box(0, new Vector3(6f, 14f, t), new Vector3(6.5f, 15.3f, t + 1f));
                kit.Box(0, new Vector3(-6.5f, 14f, t), new Vector3(-6f, 15.3f, t + 1f));
            }
            foreach (var x in new[] { -6.5f, 6.5f }) // a round turret at each corner, taller than the keep
            foreach (var z in new[] { -6.5f, 6.5f })
            {
                kit.Prism(0, new Vector3(x, 0f, z), 1.9f, 1.6f, 18f, 8);
                kit.Cone(1, new Vector3(x, 18f, z), 2.3f, 3.2f, 8);
            }
            kit.Prism(0, new Vector3(0f, 14f, 0f), 3.2f, 2.8f, 5f, 8);
            kit.Cone(1, new Vector3(0f, 19f, 0f), 3.7f, 4.2f, 8);
            kit.Box(2, new Vector3(-1.6f, 0f, 6.45f), new Vector3(1.6f, 4f, 6.6f));
            kit.Box(3, new Vector3(-0.7f, 7f, 6.5f), new Vector3(0.7f, 11f, 6.6f));
            return kit.Build();
        }

        // --- Trades (ticket 85) -----------------------------------------------------------------------------

        /// <summary>A log lying along X: a six-sided bar, bark (submesh <paramref name="sub"/>).</summary>
        private static void Log(MeshKit kit, int sub, Vector3 centre, float length, float radius)
        {
            for (var i = 0; i < 6; i++)
            {
                var a0 = i * Mathf.PI / 3f;
                var a1 = (i + 1) * Mathf.PI / 3f;
                Vector3 P(float x, float a) => centre + new Vector3(x, Mathf.Sin(a) * radius, Mathf.Cos(a) * radius);
                kit.Quad(sub, P(-length / 2f, a0), P(length / 2f, a0), P(length / 2f, a1), P(-length / 2f, a1), centre);
                kit.Tri(sub, P(-length / 2f, a0), P(-length / 2f, a1), centre - Vector3.right * length / 2f, centre);
                kit.Tri(sub, P(length / 2f, a0), P(length / 2f, a1), centre + Vector3.right * length / 2f, centre);
            }
        }

        /// <summary>A sawmill: a long shed open at the front, a log on the saw bench and a big round blade.</summary>
        private static Mesh Sawmill()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-5f, 0f, -3.5f), new Vector3(5f, 3.4f, -2.9f)); // the back wall
            foreach (var x in new[] { -4.8f, -1.6f, 1.6f, 4.8f })
            foreach (var z in new[] { -3.2f, 3.2f })
                kit.Box(0, new Vector3(x - 0.2f, 0f, z - 0.2f), new Vector3(x + 0.2f, 3.4f, z + 0.2f));
            kit.Gable(1, 10.6f, 7.8f, 3.4f, 2.2f);
            kit.Box(0, new Vector3(-4f, 0f, -0.5f), new Vector3(4f, 0.9f, 0.5f)); // the saw bench
            Log(kit, 2, new Vector3(-0.5f, 1.3f, 0f), 7f, 0.4f);
            kit.Prism(3, new Vector3(2.5f, 0.9f, 0f), 0.9f, 0.9f, 0.08f, 12); // the blade, lying flat to read from above
            Log(kit, 2, new Vector3(0f, 0.35f, 4.6f), 6f, 0.35f); // logs waiting out front
            Log(kit, 2, new Vector3(0.3f, 0.35f, 5.4f), 5.5f, 0.35f);
            return kit.Build();
        }

        /// <summary>A woodcutter's yard: a fence round stacked logs, a chopping block and a small lean-to for the tools.</summary>
        private static Mesh Woodyard()
        {
            var kit = new MeshKit(3);
            for (var x = -4.4f; x <= 4.41f; x += 2.2f)
            foreach (var z in new[] { -3.4f, 3.4f })
                kit.Box(0, new Vector3(x - 0.1f, 0f, z - 0.1f), new Vector3(x + 0.1f, 1.1f, z + 0.1f));
            foreach (var z in new[] { -3.4f, 3.4f })
            {
                kit.Box(0, new Vector3(-4.4f, 0.8f, z - 0.05f), new Vector3(-1f, 0.95f, z + 0.05f)); // a gap in the front fence for the gate
                kit.Box(0, new Vector3(1f, 0.8f, z - 0.05f), new Vector3(4.4f, 0.95f, z + 0.05f));
            }
            foreach (var x in new[] { -4.4f, 4.4f }) kit.Box(0, new Vector3(x - 0.05f, 0.8f, -3.4f), new Vector3(x + 0.05f, 0.95f, 3.4f));
            for (var row = 0; row < 3; row++)
            for (var i = 0; i < 4 - row; i++)
                Log(kit, 1, new Vector3(-1.5f, 0.3f + row * 0.52f, -2.2f + (i + row * 0.5f) * 0.6f), 4f, 0.3f);
            kit.Prism(1, new Vector3(2.4f, 0f, 1f), 0.45f, 0.45f, 0.6f, 7); // the chopping block
            kit.Slab(2, new Vector3(2f, 2.4f, -3.2f), new Vector3(4.2f, 1.8f, -1.6f), 0.1f); // the lean-to
            foreach (var x in new[] { 2.1f, 4.1f }) kit.Box(0, new Vector3(x - 0.1f, 0f, -1.75f), new Vector3(x + 0.1f, 1.8f, -1.55f));
            return kit.Build();
        }

        /// <summary>A pile of felled logs, held by two stakes.</summary>
        private static Mesh LogPile()
        {
            var kit = new MeshKit(2);
            for (var row = 0; row < 3; row++)
            for (var i = 0; i < 4 - row; i++)
                Log(kit, 0, new Vector3(0f, 0.3f + row * 0.5f, -0.9f + (i + row * 0.5f) * 0.6f), 4.2f, 0.3f);
            foreach (var z in new[] { -1.25f, 1.25f }) kit.Box(1, new Vector3(-0.1f, 0f, z - 0.08f), new Vector3(0.1f, 1.5f, z + 0.08f));
            return kit.Build();
        }

        /// <summary>A felled tree's stump, cut flat.</summary>
        private static Mesh Stump()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 0.42f, 0.34f, 0.5f, 7);
            kit.Prism(1, new Vector3(0f, 0.5f, 0f), 0.3f, 0.3f, 0.02f, 7); // the cut face
            return kit.Build();
        }

        /// <summary>A mine's mouth: a rocky mound with a dark opening framed by timber, its door to +Z.</summary>
        private static Mesh MineEntrance()
        {
            var kit = new MeshKit(3);
            kit.Blob(0, new Vector3(0f, 1.6f, -1.2f), new Vector3(3.6f, 2.6f, 2.2f), 61, 0.15f);
            kit.Box(2, new Vector3(-1.2f, 0f, 0.9f), new Vector3(1.2f, 2.6f, 1.3f)); // the dark opening
            foreach (var x in new[] { -1.45f, 1.45f }) kit.Box(1, new Vector3(x - 0.2f, 0f, 1.2f), new Vector3(x + 0.2f, 2.9f, 1.6f));
            kit.Box(1, new Vector3(-1.8f, 2.8f, 1.15f), new Vector3(1.8f, 3.2f, 1.65f)); // the lintel
            return kit.Build();
        }

        /// <summary>A heap of spoil from the mine: rubble with rusty ore through it.</summary>
        private static Mesh SpoilHeap()
        {
            var kit = new MeshKit(2);
            kit.Blob(0, new Vector3(0f, 0.6f, 0f), new Vector3(2.3f, 1.2f, 2.3f), 71, 0.25f);
            kit.Blob(1, new Vector3(0.9f, 0.4f, 0.8f), new Vector3(0.8f, 0.5f, 0.7f), 72, 0.3f);
            kit.Blob(0, new Vector3(-1.2f, 0.3f, 1.1f), new Vector3(0.9f, 0.5f, 0.8f), 73, 0.3f);
            return kit.Build();
        }

        /// <summary>A length of cart track along Z: sleepers (submesh 0) under two rails (submesh 1).</summary>
        private static Mesh CartTrack()
        {
            var kit = new MeshKit(2);
            for (var z = -1.6f; z <= 1.61f; z += 0.8f) kit.Box(0, new Vector3(-0.75f, 0f, z - 0.15f), new Vector3(0.75f, 0.1f, z + 0.15f));
            foreach (var x in new[] { -0.45f, 0.45f }) kit.Box(1, new Vector3(x - 0.05f, 0.1f, -2f), new Vector3(x + 0.05f, 0.2f, 2f));
            return kit.Build();
        }

        /// <summary>An ore cart on four wheels, heaped with ore.</summary>
        private static Mesh OreCart()
        {
            var kit = new MeshKit(3);
            kit.Box(0, new Vector3(-0.6f, 0.45f, -0.9f), new Vector3(0.6f, 1.15f, 0.9f));
            kit.Blob(1, new Vector3(0f, 1.15f, 0f), new Vector3(0.5f, 0.3f, 0.75f), 81, 0.3f);
            foreach (var x in new[] { -0.5f, 0.5f })
            foreach (var z in new[] { -0.6f, 0.6f })
                kit.Box(2, new Vector3(x - 0.08f, 0.1f, z - 0.25f), new Vector3(x + 0.08f, 0.6f, z + 0.25f));
            return kit.Build();
        }

        /// <summary>A smelter: a stone house with a broad furnace stack, glowing dark at its mouth.</summary>
        private static Mesh Smelter()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-3.5f, 0f, -3f), new Vector3(1f, 3.2f, 3f));
            kit.Gable(1, 5f, 6.8f, 3.2f, 1.8f);
            kit.Box(2, new Vector3(-1.8f, 0f, 2.95f), new Vector3(-0.6f, 2.2f, 3.08f));
            kit.Prism(0, new Vector3(2.3f, 0f, 0f), 1.5f, 0.9f, 8f, 8); // the furnace stack
            kit.Box(3, new Vector3(1.8f, 0.2f, 1.2f), new Vector3(2.8f, 1.2f, 1.5f)); // its mouth
            return kit.Build();
        }

        /// <summary>A net shed: a small timber shed, with nets hung to dry on a frame along its front.</summary>
        private static Mesh NetShed()
        {
            var kit = new MeshKit(4);
            kit.Box(0, new Vector3(-3f, 0f, -2.25f), new Vector3(1f, 2.6f, 1.25f));
            kit.Gable(1, 4.6f, 4.2f, 2.6f, 1.5f);
            kit.Box(2, new Vector3(-1.6f, 0f, 1.2f), new Vector3(-0.6f, 2f, 1.32f));
            foreach (var x in new[] { 1.4f, 2.9f }) kit.Box(0, new Vector3(x - 0.08f, 0f, -0.1f), new Vector3(x + 0.08f, 2.2f, 0.1f));
            kit.Box(0, new Vector3(1.3f, 2.1f, -0.06f), new Vector3(3f, 2.2f, 0.06f));
            kit.Box(3, new Vector3(1.45f, 0.5f, -0.03f), new Vector3(2.85f, 2.1f, 0.03f)); // the net
            return kit.Build();
        }

        /// <summary>Fish-drying racks: posts and rails along X, with fish hung from them.</summary>
        private static Mesh FishRacks()
        {
            var kit = new MeshKit(2);
            foreach (var x in new[] { -2.3f, 0f, 2.3f })
            foreach (var z in new[] { -0.8f, 0.8f })
                kit.Box(0, new Vector3(x - 0.07f, 0f, z - 0.07f), new Vector3(x + 0.07f, 1.8f, z + 0.07f));
            foreach (var z in new[] { -0.8f, 0.8f }) kit.Box(0, new Vector3(-2.4f, 1.7f, z - 0.05f), new Vector3(2.4f, 1.8f, z + 0.05f));
            for (var i = 0; i < 9; i++)
            foreach (var z in new[] { -0.8f, 0.8f })
            {
                var x = -2f + i * 0.5f;
                kit.Box(1, new Vector3(x - 0.07f, 1.1f, z - 0.03f), new Vector3(x + 0.07f, 1.65f, z + 0.03f));
            }
            return kit.Build();
        }

        /// <summary>A rowing boat along Z: a hull pointed at the bow, benches across it and a folded net.</summary>
        private static Mesh Boat()
        {
            var kit = new MeshKit(3);
            var inside = new Vector3(0f, 0.3f, 0f);
            Vector3 Top(float x, float z) => new Vector3(x, 0.6f, z);
            Vector3 Keel(float z) => new Vector3(0f, -0.1f, z);
            // Sides: from the stern (z -2.3) to the bow (z 2.5), widest amidships.
            var stations = new[] { (-2.3f, 0.75f), (-1f, 1f), (0.6f, 1f), (1.7f, 0.65f), (2.5f, 0f) };
            for (var i = 0; i + 1 < stations.Length; i++)
            {
                var (z0, w0) = stations[i];
                var (z1, w1) = stations[i + 1];
                foreach (var side in new[] { -1f, 1f })
                    kit.Quad(0, Top(side * w0, z0), Top(side * w1, z1), Keel(z1), Keel(z0), inside);
            }
            kit.Tri(0, Top(-0.75f, -2.3f), Top(0.75f, -2.3f), Keel(-2.3f), inside + Vector3.forward); // the transom
            foreach (var z in new[] { -1.2f, 0.5f }) kit.Box(1, new Vector3(-0.95f, 0.4f, z - 0.15f), new Vector3(0.95f, 0.5f, z + 0.15f));
            kit.Blob(2, new Vector3(0f, 0.35f, -0.4f), new Vector3(0.5f, 0.15f, 0.4f), 91, 0.2f);
            return kit.Build();
        }

        /// <summary>A granary: a thatched store on stone staddles, raised off the ground to keep the grain dry.</summary>
        private static Mesh Granary()
        {
            var kit = new MeshKit(4);
            foreach (var x in new[] { -2.4f, 0f, 2.4f })
            foreach (var z in new[] { -2.4f, 2.4f })
            {
                kit.Prism(3, new Vector3(x, 0f, z), 0.25f, 0.18f, 0.8f, 6);
                kit.Prism(3, new Vector3(x, 0.8f, z), 0.4f, 0.4f, 0.1f, 6);
            }
            kit.Box(0, new Vector3(-3f, 0.9f, -3f), new Vector3(3f, 3.6f, 3f));
            kit.Gable(1, 6.8f, 6.8f, 3.6f, 2.6f);
            kit.Box(2, new Vector3(-0.6f, 0.9f, 2.95f), new Vector3(0.6f, 2.8f, 3.08f));
            return kit.Build();
        }

        // --- The life round the buildings (ticket 87) ------------------------------------------------------

        /// <summary>A lamp post: an iron pole with an arm and a lit lantern (submesh 1).</summary>
        private static Mesh LampPost()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 0.12f, 0.07f, 3.1f, 6);
            kit.Box(0, new Vector3(-0.04f, 2.9f, -0.04f), new Vector3(0.4f, 3.0f, 0.04f));
            kit.Box(1, new Vector3(0.25f, 2.45f, -0.14f), new Vector3(0.55f, 2.9f, 0.14f)); // the lantern
            kit.Cone(0, new Vector3(0.4f, 2.9f, 0f), 0.28f, 0.22f, 4);
            return kit.Build();
        }

        /// <summary>A market stall: four posts, a counter with goods, a striped awning (submesh 1).</summary>
        private static Mesh MarketStall()
        {
            var kit = new MeshKit(3);
            foreach (var x in new[] { -1.4f, 1.4f })
            foreach (var z in new[] { -0.8f, 0.8f })
                kit.Box(0, new Vector3(x - 0.06f, 0f, z - 0.06f), new Vector3(x + 0.06f, 2.3f, z + 0.06f));
            kit.Box(0, new Vector3(-1.4f, 0.6f, 0.45f), new Vector3(1.4f, 0.95f, 0.85f)); // the counter
            kit.Box(1, new Vector3(-1.6f, 2.3f, -1f), new Vector3(1.6f, 2.45f, 1.1f)); // the awning
            kit.Box(1, new Vector3(-1.6f, 2.0f, 1.0f), new Vector3(1.6f, 2.3f, 1.1f)); // its valance
            kit.Blob(2, new Vector3(-0.7f, 1.1f, 0.65f), new Vector3(0.35f, 0.15f, 0.2f), 101, 0.2f);
            kit.Blob(2, new Vector3(0.3f, 1.1f, 0.65f), new Vector3(0.35f, 0.15f, 0.2f), 102, 0.2f);
            kit.Blob(2, new Vector3(0.9f, 1.05f, 0.6f), new Vector3(0.25f, 0.12f, 0.2f), 103, 0.2f);
            return kit.Build();
        }

        /// <summary>A hand cart along Z: a bed, two wheels and shafts (submesh 1 for the iron).</summary>
        private static Mesh Cart()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-0.7f, 0.5f, -1f), new Vector3(0.7f, 0.65f, 0.8f));
            foreach (var x in new[] { -0.7f, 0.7f }) kit.Box(0, new Vector3(x - 0.04f, 0.65f, -1f), new Vector3(x + 0.04f, 1.05f, 0.8f));
            kit.Box(0, new Vector3(-0.7f, 0.65f, -1.04f), new Vector3(0.7f, 1.05f, -0.96f));
            foreach (var x in new[] { -0.82f, 0.74f }) kit.Box(1, new Vector3(x, 0.05f, -0.4f), new Vector3(x + 0.08f, 0.95f, 0.3f)); // the wheels
            foreach (var x in new[] { -0.45f, 0.45f }) kit.Box(0, new Vector3(x - 0.04f, 0.55f, 0.8f), new Vector3(x + 0.04f, 0.65f, 1.3f)); // the shafts
            return kit.Build();
        }

        private static Mesh Crate()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.4f, 0.8f, 0.4f));
            kit.Box(1, new Vector3(-0.42f, 0.35f, -0.42f), new Vector3(0.42f, 0.45f, 0.42f)); // a band round it
            return kit.Build();
        }

        private static Mesh Barrel()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 0.38f, 0.38f, 0.95f, 8);
            kit.Prism(1, new Vector3(0f, 0.15f, 0f), 0.4f, 0.4f, 0.07f, 8);
            kit.Prism(1, new Vector3(0f, 0.7f, 0f), 0.4f, 0.4f, 0.07f, 8);
            return kit.Build();
        }

        /// <summary>A sign on a post with a board hanging from its arm, for an inn or a shop.</summary>
        private static Mesh Sign()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-0.45f, 0f, -0.05f), new Vector3(-0.35f, 2.4f, 0.05f));
            kit.Box(0, new Vector3(-0.4f, 2.2f, -0.04f), new Vector3(0.45f, 2.3f, 0.04f));
            kit.Box(1, new Vector3(-0.05f, 1.55f, -0.04f), new Vector3(0.45f, 2.2f, 0.04f));
            return kit.Build();
        }

        private static Mesh Bench()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-0.8f, 0.42f, -0.22f), new Vector3(0.8f, 0.5f, 0.22f));
            kit.Box(0, new Vector3(-0.8f, 0.5f, -0.24f), new Vector3(0.8f, 0.95f, -0.17f));
            foreach (var x in new[] { -0.65f, 0.65f }) kit.Box(1, new Vector3(x - 0.07f, 0f, -0.2f), new Vector3(x + 0.07f, 0.42f, 0.2f));
            return kit.Build();
        }

        /// <summary>A washing line between two poles, with sheets hanging from it (submesh 2).</summary>
        private static Mesh WashingLine()
        {
            var kit = new MeshKit(3);
            foreach (var x in new[] { -1.4f, 1.4f }) kit.Box(0, new Vector3(x - 0.05f, 0f, -0.05f), new Vector3(x + 0.05f, 2f, 0.05f));
            kit.Box(1, new Vector3(-1.4f, 1.85f, -0.015f), new Vector3(1.4f, 1.88f, 0.015f));
            foreach (var x in new[] { -0.9f, -0.1f, 0.7f }) kit.Box(2, new Vector3(x - 0.3f, 1.15f, -0.02f), new Vector3(x + 0.3f, 1.85f, 0.02f));
            return kit.Build();
        }

        /// <summary>A fountain: a round stone basin of water (submesh 1) with a pillar and a bowl in the middle.</summary>
        private static Mesh FountainMesh()
        {
            var kit = new MeshKit(2);
            kit.Prism(0, Vector3.zero, 2.3f, 2.3f, 0.7f, 10);
            kit.Prism(1, new Vector3(0f, 0.7f, 0f), 2.0f, 2.0f, 0.04f, 10);
            kit.Prism(0, new Vector3(0f, 0.7f, 0f), 0.35f, 0.25f, 1.6f, 8);
            kit.Prism(0, new Vector3(0f, 2.2f, 0f), 1.0f, 0.8f, 0.25f, 8);
            kit.Prism(1, new Vector3(0f, 2.45f, 0f), 0.85f, 0.85f, 0.03f, 8);
            return kit.Build();
        }

        /// <summary>A run of fence, three metres along X: posts and two rails.</summary>
        private static Mesh Fence()
        {
            var kit = new MeshKit(1);
            foreach (var x in new[] { -1.45f, -0.5f, 0.5f, 1.45f }) kit.Box(0, new Vector3(x - 0.06f, 0f, -0.06f), new Vector3(x + 0.06f, 1.1f, 0.06f));
            foreach (var y in new[] { 0.35f, 0.8f }) kit.Box(0, new Vector3(-1.5f, y, -0.03f), new Vector3(1.5f, y + 0.1f, 0.03f));
            return kit.Build();
        }

        // --- Farmland (ticket 86) -------------------------------------------------------------------------------

        /// <summary>Ploughed soil with rows of crop along X (submesh 1), on a skirt that reaches below the ground so a slope shows no gap.</summary>
        private static Mesh FieldRows(float width, float depth, float height, int cropSub)
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-width / 2f, -0.8f, -depth / 2f), new Vector3(width / 2f, 0.12f, depth / 2f));
            for (var z = -depth / 2f + 0.8f; z < depth / 2f - 0.5f; z += 1f)
                kit.Box(cropSub, new Vector3(-width / 2f + 0.5f, 0.12f, z - 0.3f), new Vector3(width / 2f - 0.5f, 0.12f + height, z + 0.3f));
            return kit.Build();
        }

        /// <summary>Grass with a grid of fruit trees: trunks (submesh 1) and round crowns (submesh 2).</summary>
        private static Mesh OrchardField()
        {
            var kit = new MeshKit(3);
            kit.Box(0, new Vector3(-8f, -0.8f, -8f), new Vector3(8f, 0.1f, 8f));
            for (var x = -6f; x <= 6.1f; x += 4f)
            for (var z = -6f; z <= 6.1f; z += 4f)
            {
                kit.Prism(1, new Vector3(x, 0.1f, z), 0.22f, 0.16f, 1.6f, 6);
                kit.Blob(2, new Vector3(x, 2.5f, z), new Vector3(1.3f, 1.1f, 1.3f), 120 + (int)(x * 3f + z), 0.15f);
            }
            return kit.Build();
        }

        /// <summary>Grass with a few sheep (submesh 1).</summary>
        private static Mesh PastureField()
        {
            var kit = new MeshKit(2);
            kit.Box(0, new Vector3(-11f, -0.8f, -8f), new Vector3(11f, 0.1f, 8f));
            var sheep = new[] { new Vector2(-6f, -2f), new Vector2(-2f, 3f), new Vector2(3f, -3f), new Vector2(6f, 2f), new Vector2(0f, -5.5f) };
            for (var i = 0; i < sheep.Length; i++)
                kit.Blob(1, new Vector3(sheep[i].x, 0.55f, sheep[i].y), new Vector3(0.6f, 0.4f, 0.4f), 140 + i, 0.15f);
            return kit.Build();
        }

        /// <summary>A windmill: a tapering round tower, a thatched cap and four sails on its front, door to +Z.</summary>
        private static Mesh Windmill()
        {
            var kit = new MeshKit(3);
            kit.Prism(0, Vector3.zero, 2.6f, 1.6f, 6.5f, 8);
            kit.Cone(1, new Vector3(0f, 6.5f, 0f), 2.1f, 2.2f, 8);
            kit.Box(2, new Vector3(-0.12f, 2.7f, 1.55f), new Vector3(0.12f, 8.7f, 1.7f));
            kit.Box(2, new Vector3(-3f, 5.6f, 1.55f), new Vector3(3f, 5.84f, 1.7f));
            foreach (var (x, y) in new[] { (-2.9f, 6.0f), (2.1f, 5.1f) }) kit.Box(2, new Vector3(x, y - 0.1f, 1.7f), new Vector3(x + 0.8f, y + 0.7f, 1.75f));
            foreach (var (x, y) in new[] { (-0.4f, 7.6f), (-0.4f, 3.0f) }) kit.Box(2, new Vector3(x, y, 1.7f), new Vector3(x + 0.8f, y + 0.9f, 1.75f));
            kit.Box(2, new Vector3(-0.5f, 0f, 2.1f), new Vector3(0.5f, 1.9f, 2.4f)); // the door
            return kit.Build();
        }

        /// <summary>
        /// Builds flat-shaded meshes: every triangle has its own vertices, so each face is lit as one flat
        /// colour (ADR 0002). Triangles are turned to face away from their part's middle, so winding never matters.
        /// </summary>
        internal sealed class MeshKit
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<int>[] _triangles;

            public MeshKit(int submeshes) => _triangles = Enumerable.Range(0, submeshes).Select(_ => new List<int>()).ToArray();

            public void Tri(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
            {
                var normal = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f) (b, c) = (c, b);
                var i = _vertices.Count;
                _vertices.Add(a);
                _vertices.Add(b);
                _vertices.Add(c);
                _triangles[sub].Add(i);
                _triangles[sub].Add(i + 1);
                _triangles[sub].Add(i + 2);
            }

            public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
            {
                Tri(sub, a, b, c, inside);
                Tri(sub, a, c, d, inside);
            }

            public void Box(int sub, Vector3 min, Vector3 max)
            {
                var c = (min + max) / 2f;
                Vector3 P(int x, int y, int z) => new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z);
                Quad(sub, P(0, 0, 0), P(1, 0, 0), P(1, 1, 0), P(0, 1, 0), c);
                Quad(sub, P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), c);
                Quad(sub, P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), c);
                Quad(sub, P(1, 0, 0), P(1, 0, 1), P(1, 1, 1), P(1, 1, 0), c);
                Quad(sub, P(0, 1, 0), P(1, 1, 0), P(1, 1, 1), P(0, 1, 1), c);
                Quad(sub, P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1), c);
            }

            /// <summary>A sloped board: from its high front edge to its low back edge, <paramref name="thickness"/> thick.</summary>
            public void Slab(int sub, Vector3 back, Vector3 front, float thickness)
            {
                var minX = Mathf.Min(back.x, front.x);
                var maxX = Mathf.Max(back.x, front.x);
                Vector3 B(float x, float dy) => new Vector3(x, back.y + dy, back.z);
                Vector3 F(float x, float dy) => new Vector3(x, front.y + dy, front.z);
                var c = (back + front) / 2f + Vector3.up * thickness / 2f;
                Quad(sub, B(minX, thickness), B(maxX, thickness), F(maxX, thickness), F(minX, thickness), c);
                Quad(sub, B(minX, 0f), B(maxX, 0f), F(maxX, 0f), F(minX, 0f), c);
                Quad(sub, F(minX, 0f), F(maxX, 0f), F(maxX, thickness), F(minX, thickness), c);
                Quad(sub, B(minX, 0f), F(minX, 0f), F(minX, thickness), B(minX, thickness), c);
                Quad(sub, B(maxX, 0f), F(maxX, 0f), F(maxX, thickness), B(maxX, thickness), c);
            }

            /// <summary>A gable roof on walls <paramref name="baseY"/> high: the ridge runs along X.</summary>
            public void Gable(int sub, float width, float depth, float baseY, float height)
            {
                var hx = width / 2f;
                var hz = depth / 2f;
                var inside = new Vector3(0f, baseY + height / 3f, 0f);
                var ridgeA = new Vector3(-hx, baseY + height, 0f);
                var ridgeB = new Vector3(hx, baseY + height, 0f);
                Quad(sub, new Vector3(-hx, baseY, hz), new Vector3(hx, baseY, hz), ridgeB, ridgeA, inside);
                Quad(sub, new Vector3(-hx, baseY, -hz), new Vector3(hx, baseY, -hz), ridgeB, ridgeA, inside);
                Tri(sub, new Vector3(-hx, baseY, -hz), new Vector3(-hx, baseY, hz), ridgeA, inside);
                Tri(sub, new Vector3(hx, baseY, -hz), new Vector3(hx, baseY, hz), ridgeB, inside);
                Quad(sub, new Vector3(-hx, baseY, -hz), new Vector3(hx, baseY, -hz), new Vector3(hx, baseY, hz), new Vector3(-hx, baseY, hz), inside + Vector3.up * height);
            }

            /// <summary>An upright prism (a trunk, a tower) of <paramref name="sides"/> sides, narrowing to the top.</summary>
            public void Prism(int sub, Vector3 bottom, float radiusBottom, float radiusTop, float height, int sides)
            {
                var inside = bottom + Vector3.up * height / 2f;
                for (var i = 0; i < sides; i++)
                {
                    var a0 = i * 2f * Mathf.PI / sides;
                    var a1 = (i + 1) * 2f * Mathf.PI / sides;
                    var b0 = bottom + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radiusBottom;
                    var b1 = bottom + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radiusBottom;
                    var t0 = bottom + new Vector3(Mathf.Cos(a0) * radiusTop, height, Mathf.Sin(a0) * radiusTop);
                    var t1 = bottom + new Vector3(Mathf.Cos(a1) * radiusTop, height, Mathf.Sin(a1) * radiusTop);
                    Quad(sub, b0, b1, t1, t0, inside);
                    Tri(sub, t0, t1, bottom + Vector3.up * height, inside);
                    Tri(sub, b0, b1, bottom, inside);
                }
            }

            /// <summary>A cone (a pine's tier, a roof) of <paramref name="sides"/> sides, turned by <paramref name="turn"/> radians.</summary>
            public void Cone(int sub, Vector3 bottom, float radius, float height, int sides, float turn = 0f)
            {
                var tip = bottom + Vector3.up * height;
                var inside = bottom + Vector3.up * height / 4f;
                for (var i = 0; i < sides; i++)
                {
                    var a0 = turn + i * 2f * Mathf.PI / sides;
                    var a1 = turn + (i + 1) * 2f * Mathf.PI / sides;
                    var b0 = bottom + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                    var b1 = bottom + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                    Tri(sub, b0, b1, tip, inside);
                    Tri(sub, b0, b1, bottom, inside + Vector3.up);
                }
            }

            /// <summary>A lumpy ball (a tree's crown, a rock): an icosahedron, stretched and jittered.</summary>
            public void Blob(int sub, Vector3 centre, Vector3 size, int seed, float jitter = 0.18f)
            {
                var t = (1f + Mathf.Sqrt(5f)) / 2f;
                var corners = new[]
                {
                    new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                    new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                    new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
                };
                var random = new System.Random(seed);
                var points = corners.Select(c =>
                {
                    var n = c.normalized * (1f + ((float)random.NextDouble() * 2f - 1f) * jitter);
                    return centre + Vector3.Scale(n, size);
                }).ToArray();
                int[] faces =
                {
                    0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                    3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
                };
                for (var i = 0; i < faces.Length; i += 3) Tri(sub, points[faces[i]], points[faces[i + 1]], points[faces[i + 2]], centre);
            }

            /// <summary>A grass blade: a thin three-sided spike, leaning, so it shows from every side.</summary>
            public void Blade(int sub, Vector3 root, float width, float height, Vector3 lean, float turn)
            {
                var tip = root + Vector3.up * height + lean;
                var b = new Vector3[3];
                for (var i = 0; i < 3; i++)
                {
                    var a = turn + i * 2f * Mathf.PI / 3f;
                    b[i] = root + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * width;
                }
                var inside = root + Vector3.up * height * 0.3f + lean * 0.3f;
                Tri(sub, b[0], b[1], tip, inside);
                Tri(sub, b[1], b[2], tip, inside);
                Tri(sub, b[2], b[0], tip, inside);
            }

            public Mesh Build()
            {
                var mesh = new Mesh();
                if (_vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(_vertices);
                mesh.subMeshCount = _triangles.Length;
                for (var i = 0; i < _triangles.Length; i++) mesh.SetTriangles(_triangles[i], i);
                mesh.RecalculateNormals(); // no shared vertices: every face flat
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
