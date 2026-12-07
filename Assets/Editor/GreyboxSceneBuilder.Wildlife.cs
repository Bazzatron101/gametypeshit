using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// A living overworld (ticket 171): Sicily's wild animals and the ingredients a hunted one drops, the townsfolk's lines, and more hidden
    /// gates on the empty gate spots so the land has more leaks. Each asset is made once; after that the Inspector's values stand.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        // id, name, tier, sell value, text
        private static readonly (string id, string name, string tier, int value, string text)[] WildIngredientData =
        {
            ("mutton", "Mutton", "E", 6, "Meat from a hill sheep."),
            ("goat-meat", "Goat Meat", "E", 6, "Lean meat from a mountain goat."),
            ("boar-meat", "Boar Meat", "E", 9, "Dark, rich meat from a wild boar."),
            ("venison", "Venison", "E", 10, "Meat from a deer of the woods."),
            ("hare-meat", "Hare Meat", "E", 5, "A little meat from a field hare."),
            ("gull-egg", "Gull Egg", "E", 4, "A speckled egg from the cliffs by the sea."),
        };

        // id, name, habitats, herd, health, walk, run, flee, calm, xp, height, flies, colour, drops (ingredient, chance, min, max)
        private static readonly (string id, string name, string[] lives, int herdMin, int herdMax, int health, float walk, float run, float flee, float calm, int xp, float height, bool flies, Color colour, (string id, int chance, int min, int max)[] drops)[] AnimalData =
        {
            ("sheep", "Sheep", new[] { Habitats.Pasture, Habitats.Hills }, 3, 6, 18, 0.9f, 5.5f, 10f, 20f, 2, 1f, false, new Color(0.92f, 0.9f, 0.84f), new[] { ("mutton", 100, 1, 2) }),
            ("goat", "Goat", new[] { Habitats.Hills, Habitats.Pasture }, 2, 5, 18, 1f, 6.5f, 12f, 22f, 2, 0.9f, false, new Color(0.55f, 0.45f, 0.35f), new[] { ("goat-meat", 100, 1, 2) }),
            ("boar", "Wild Boar", new[] { Habitats.Woods }, 2, 4, 40, 1.1f, 6f, 14f, 24f, 4, 0.9f, false, new Color(0.3f, 0.25f, 0.22f), new[] { ("boar-meat", 100, 1, 3), ("game-meat", 35, 1, 1) }),
            ("deer", "Deer", new[] { Habitats.Woods, Habitats.Hills }, 2, 4, 30, 1.2f, 8f, 18f, 30f, 4, 1.4f, false, new Color(0.6f, 0.4f, 0.25f), new[] { ("venison", 100, 1, 2) }),
            ("hare", "Hare", new[] { Habitats.Fields, Habitats.Pasture }, 1, 3, 8, 1.4f, 9f, 9f, 18f, 1, 0.4f, false, new Color(0.65f, 0.55f, 0.4f), new[] { ("hare-meat", 80, 1, 1) }),
            ("gull", "Gull", new[] { Habitats.Coast }, 3, 6, 6, 1.5f, 7f, 8f, 16f, 1, 0.4f, true, new Color(0.95f, 0.95f, 0.95f), new[] { ("gull-egg", 40, 1, 1) }),
            ("hawk", "Hawk", new[] { Habitats.Hills, Habitats.Fields }, 1, 2, 10, 2f, 10f, 14f, 26f, 2, 0.5f, true, new Color(0.45f, 0.35f, 0.25f), new (string, int, int, int)[0]),
        };

        /// <summary>The cooking ingredients wild animals drop (ticket 171).</summary>
        private static MaterialDefinitionAsset[] MakeWildIngredients() => WildIngredientData.Select(i =>
        {
            var asset = GetOrCreate<MaterialDefinitionAsset>("Materials", i.name, a => { a.Set(i.id, i.name, i.tier, i.value, i.text); a.SetIngredient(false, 0); });
            if (!asset.IsIngredient) { asset.SetIngredient(false, 0); EditorUtility.SetDirty(asset); }
            return asset;
        }).ToArray();

        /// <summary>Sicily's wild animals (ticket 171), each dropping from its own list. Needs the ingredients in the content's materials.</summary>
        private static AnimalDefinitionAsset[] MakeAnimals(GameContentAsset content)
        {
            MaterialDefinitionAsset Material(string id) => content.Materials.FirstOrDefault(m => m != null && m.Id == id);
            return AnimalData.Select(d => LabelledAI(GetOrCreate<AnimalDefinitionAsset>("Animals", d.name, a => a.Set(d.id, d.name, d.lives, d.herdMin, d.herdMax, d.health,
                d.walk, d.run, d.flee, d.calm, d.xp, d.height, d.flies, d.colour,
                d.drops.Select(x => new AnimalDefinitionAsset.Drop { material = Material(x.id), chancePercent = x.chance, min = x.min, max = x.max }).ToArray())))).ToArray();
        }

        /// <summary>The townsfolk's lines by role (ticket 171), set once: the developer rewrites them in the Inspector.</summary>
        private static TownsfolkAsset MakeTownsfolk()
        {
            var asset = GetOrCreateSingle<TownsfolkAsset>($"{DataFolder}/Townsfolk.asset");
            if (asset.Lines.Count > 0) return asset;
            TownsfolkAsset.RoleLines Role(string role, params string[] lines) => new TownsfolkAsset.RoleLines { role = role, lines = lines };
            asset.SetLines(new[]
            {
                Role(TownsfolkRoles.Townsperson, "Fine weather for it, whatever it is you do.", "The guild's hunters keep the roads open. Mostly.",
                    "They say a gate opened up past the hills last week.", "Mind the cart, it has a wheel that wanders.", "The bread's good today. Don't tell the baker I said so."),
                Role(TownsfolkRoles.Farmer, "The wheat's coming on nicely, if the boar leave it be.", "Sheep got out again. Seen any?", "Rain soon. My knees know it."),
                Role(TownsfolkRoles.Fisher, "The tuna run early this year.", "Nets don't mend themselves.", "Something big moved under the boats last night. Not a fish."),
                Role(TownsfolkRoles.Woodcutter, "Good oak in these hills. Fewer wolves would be nice.", "Mind the stumps, they're sharper than they look.", "The sawmill pays by the log. I cut a lot of logs."),
                Role(TownsfolkRoles.Miner, "There's ore deeper down. And things that don't like being dug up.", "Dust in everything. Even the soup.", "Heard the deep shaft groan again."),
                Role(TownsfolkRoles.Shopkeeper, "Have a look. Everything's priced fair.", "Come back in daylight if you want the shutters open.", "Hunters always want the same three things."),
            });
            EditorUtility.SetDirty(asset);
            AssetDatabase.SetLabels(asset, new[] { "AI" }); // placeholder writing
            return asset;
        }

        // asset name, id, board name, rank, the den's monsters, the hold's monsters
        private static (string name, string id, string rank, (System.Func<EnemyDefinitionAsset> enemy, int count)[] den, (System.Func<EnemyDefinitionAsset> enemy, int count)[] hold)[] HiddenGateData => new[]
        {
            ("Segesta Old Well", "segesta-old-well", "E", new[] { (G(GetOrCreateDireWolf), 2), (G(GetOrCreateGoblinDefinition), 1) }, new[] { (G(GetOrCreateDireWolf), 2), (G(GetOrCreateGoblinDefinition), 2) }),
            ("Dattilo Bridge Gate", "dattilo-bridge-gate", "E", new[] { (G(GetOrCreateGoblinDefinition), 3) }, new[] { (G(GetOrCreateGoblinDefinition), 3), (G(GetOrCreateGoblinArcher), 1) }),
            ("Marsala Saltpan Camp", "marsala-saltpan-camp", "D", new[] { (G(GetOrCreateFishLunger), 2) }, new[] { (G(GetOrCreateFishLunger), 2), (G(GetOrCreateFishSpitter), 2) }),
            ("Monte Cammarata Cairns", "cammarata-cairns", "C", new[] { (G(GetOrCreateSkeletonSwordsman), 2) }, new[] { (G(GetOrCreateSkeletonSwordsman), 3), (G(GetOrCreateSkeletonArcher), 2) }),
            ("Taormina Wreck Cove", "taormina-wreck-cove", "C", new[] { (G(GetOrCreateMermaidSinger), 2) }, new[] { (G(GetOrCreateMermaidSinger), 2), (G(GetOrCreateMermaidSpearThrower), 2) }),
            ("Plain of Catania Herd Grounds", "catania-herd-grounds", "B", new[] { (G(GetOrCreateDireWolf), 3) }, new[] { (G(GetOrCreateDireWolf), 3), (G(GetOrCreateArmouredBoar), 1) }),
            ("Noto South Gate", "noto-south-gate", "A", new[] { (G(GetOrCreateDrake), 2) }, new[] { (G(GetOrCreateDrake), 2), (G(GetOrCreateWyvern), 1) }),
        };

        private static System.Func<EnemyDefinitionAsset> G(System.Func<EnemyDefinitionAsset> make) => make;

        /// <summary>
        /// More hidden gates (ticket 171) on the gate spots that had none, spread over the regions: each two fights of its region's monsters,
        /// licensed at the region's rank. Their leaks are more danger out in the land. <c>SicilySites.json</c> names them on their spots.
        /// </summary>
        private static GateDefinitionAsset[] GetOrCreateHiddenGates() => HiddenGateData.Select(d =>
        {
            var entrance = GetOrCreateRoom("Entrance Hall", 10f, 10f, checkpoint: false);
            var corridor = GetOrCreateRoom("Corridor", 4f, 8f, checkpoint: false);
            var den = GetOrCreateRoom("Goblin Den", 14f, 18f, checkpoint: true);
            var hold = GetOrCreateRoom("Guard Room", 16f, 20f, checkpoint: true);
            EncounterAsset.Spawn[] Spawns((System.Func<EnemyDefinitionAsset> enemy, int count)[] who)
            {
                var list = new System.Collections.Generic.List<EncounterAsset.Spawn>();
                var n = 0;
                foreach (var (enemy, count) in who)
                    for (var i = 0; i < count; i++, n++) list.Add(At(enemy(), (n % 2 == 0 ? -1f : 1f) * (2f + n), 3f + 1.5f * (n / 2)));
                return list.ToArray();
            }
            var gate = GetOrCreate<GateDefinitionAsset>("Gates", d.name, a =>
            {
                a.Set(d.id, d.name, new[]
                {
                    Room(entrance), Room(corridor), Room(den, GetOrCreateEncounter(d.name + " Den", Spawns(d.den))),
                    Room(corridor), Room(hold, GetOrCreateEncounter(d.name + " Hold", Spawns(d.hold))),
                });
                a.SetRankAndIntel(d.rank, "[board notice: write me]");
            });
            return gate;
        }).ToArray();
    }
}
