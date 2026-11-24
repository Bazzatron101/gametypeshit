using System.Linq;
using HunterSystem.Game;
using UnityEditor;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The first cooking ingredients (ticket 133): materials with an ingredient flag. Sicilian ones are gathered at spots, a few staples are
    /// bought at the guild's market, and game meat, fish and a rare dragon pepper are dropped by beasts, fish creatures and dragon kin.
    /// Each is made once; after that the Inspector's values stand. Placeholder text only: no icons yet.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        // id, name, tier, sell value, text, gathered at spots, market price (0 = not sold)
        private static readonly (string id, string name, string tier, int value, string text, bool gathered, int price)[] IngredientData =
        {
            ("lemon", "Lemon", "E", 4, "A bright, sour fruit from the coast.", true, 0),
            ("olive", "Olive", "E", 4, "Bitter until cured; good pressed.", true, 0),
            ("wild-fennel", "Wild Fennel", "E", 4, "A feathery herb that smells of aniseed.", true, 0),
            ("caper", "Caper", "E", 4, "A salty flower bud from the rocks.", true, 0),
            ("orange", "Blood Orange", "C", 15, "A dark red orange from the foot of the fire mountain.", true, 0),
            ("almond", "Almond", "C", 15, "A sweet nut from old groves.", true, 0),
            ("flour", "Flour", "E", 3, "Ground wheat.", false, 8),
            ("salt", "Sea Salt", "E", 2, "Salt from the pans.", false, 4),
            ("olive-oil", "Olive Oil", "E", 5, "Green and peppery.", false, 12),
            ("rice", "Rice", "E", 3, "Short, round grains.", false, 6),
            ("game-meat", "Game Meat", "E", 8, "Lean meat from a beast.", false, 0),
            ("fish-fillet", "Fish Fillet", "E", 8, "A fillet from a creature of the deep.", false, 0),
            ("dragon-pepper", "Dragon Pepper", "A", 120, "A pepper that burns like breath. Only dragon kin carry it.", false, 0),
        };

        private static void MakeIngredients(RaceAsset[] races)
        {
            foreach (var i in IngredientData)
            {
                var asset = GetOrCreate<MaterialDefinitionAsset>("Materials", i.name, a => { a.Set(i.id, i.name, i.tier, i.value, i.text); a.SetIngredient(i.gathered, i.price); });
                if (!asset.IsIngredient) { asset.SetIngredient(i.gathered, i.price); EditorUtility.SetDirty(asset); }
            }
            foreach (var race in races)
            {
                if (!string.IsNullOrEmpty(race.IngredientId) || !string.IsNullOrEmpty(race.RareIngredientId)) continue;
                var common = race.Id == "beasts" ? "game-meat" : race.Id == "fish-creatures" ? "fish-fillet" : "";
                var rare = race.Id == "dragon-kin" ? "dragon-pepper" : "";
                if (common == "" && rare == "") continue;
                race.SetIngredients(common, rare);
                EditorUtility.SetDirty(race);
            }
        }

        /// <summary>The guild's market sells the staples (ticket 133). Set once, while it sells none.</summary>
        private static void StockTheMarket(GameContentAsset content)
        {
            var staples = IngredientData.Where(i => i.price > 0).Select(i => content.Materials.FirstOrDefault(m => m != null && m.Id == i.id)).Where(m => m != null).ToArray();
            foreach (var shop in content.Shops)
                if (shop != null && shop.Id == "guild-exchange" && shop.IngredientStock.Count == 0) { shop.SetIngredientStock(staples); EditorUtility.SetDirty(shop); }
        }
    }
}
