using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The first meal recipes and the guild town's kitchen (ticket 134). Six simple recipes (one per stat, common ingredients, +2) are known from
    /// the start; six stronger ones (rarer ingredients, +3 to two stats) are learned: the guild kitchen's keeper sells two, and the rest wait to be
    /// sold by other inns or found around the map (ticket 145). Made once; after that the Inspector's values stand. Numbers are first guesses.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private sealed class RecipeData
        {
            public string Id, Name;
            public (string ingredient, int count)[] Parts;
            public int Servings;
            public (Stat stat, int amount)[] Buff;
            public bool Known;
            public int Price;
            public bool SoldAtGuild;
        }

        private static readonly RecipeData[] RecipeTable =
        {
            new RecipeData { Id = "grilled-game", Name = "Grilled Game", Parts = new[] { ("game-meat", 1), ("salt", 1) }, Servings = 2, Buff = new[] { (Stat.Strength, 2) }, Known = true },
            new RecipeData { Id = "fennel-salad", Name = "Citrus Fennel Salad", Parts = new[] { ("lemon", 1), ("wild-fennel", 1), ("olive-oil", 1) }, Servings = 2, Buff = new[] { (Stat.Agility, 2) }, Known = true },
            new RecipeData { Id = "fish-and-rice", Name = "Fish and Rice", Parts = new[] { ("rice", 1), ("fish-fillet", 1) }, Servings = 2, Buff = new[] { (Stat.Vitality, 2) }, Known = true },
            new RecipeData { Id = "caper-flatbread", Name = "Caper Flatbread", Parts = new[] { ("flour", 1), ("caper", 1), ("olive-oil", 1) }, Servings = 2, Buff = new[] { (Stat.Intelligence, 2) }, Known = true },
            new RecipeData { Id = "olive-bread", Name = "Olive Fennel Bread", Parts = new[] { ("flour", 1), ("olive", 1), ("wild-fennel", 1) }, Servings = 2, Buff = new[] { (Stat.Sense, 2) }, Known = true },
            new RecipeData { Id = "lemon-rice", Name = "Lemon Rice", Parts = new[] { ("lemon", 1), ("rice", 1) }, Servings = 2, Buff = new[] { (Stat.Luck, 2) }, Known = true },
            new RecipeData { Id = "dragon-roast", Name = "Dragon-Pepper Roast", Parts = new[] { ("dragon-pepper", 1), ("game-meat", 2), ("salt", 1) }, Servings = 3, Buff = new[] { (Stat.Strength, 3), (Stat.Vitality, 3) }, Price = 300, SoldAtGuild = true },
            new RecipeData { Id = "orange-fish", Name = "Blood Orange Fish", Parts = new[] { ("orange", 1), ("fish-fillet", 1), ("olive-oil", 1) }, Servings = 3, Buff = new[] { (Stat.Agility, 3), (Stat.Luck, 3) }, Price = 300, SoldAtGuild = true },
            new RecipeData { Id = "almond-pudding", Name = "Almond Rice Pudding", Parts = new[] { ("almond", 2), ("rice", 1), ("orange", 1) }, Servings = 3, Buff = new[] { (Stat.Intelligence, 3), (Stat.Sense, 3) }, Price = 300 },
            new RecipeData { Id = "game-pie", Name = "Fennel Game Pie", Parts = new[] { ("flour", 2), ("game-meat", 2), ("wild-fennel", 1) }, Servings = 3, Buff = new[] { (Stat.Strength, 3), (Stat.Agility, 3) }, Price = 300 },
            new RecipeData { Id = "almond-cake", Name = "Citrus Almond Cake", Parts = new[] { ("flour", 2), ("almond", 1), ("lemon", 1) }, Servings = 3, Buff = new[] { (Stat.Vitality, 3), (Stat.Intelligence, 3) }, Price = 300 },
            new RecipeData { Id = "pepper-stew", Name = "Peppered Fish Stew", Parts = new[] { ("dragon-pepper", 1), ("fish-fillet", 2), ("rice", 1) }, Servings = 3, Buff = new[] { (Stat.Sense, 3), (Stat.Luck, 3) }, Price = 300 },
        };

        private static void MakeCooking(GameContentAsset content, HubAsset hub)
        {
            var recipes = RecipeTable.Select(r => GetOrCreate<MealRecipeAsset>("Recipes", r.Name, a => a.Set(r.Id, r.Name,
                r.Parts.Select(p => new MealRecipeAsset.Part { ingredient = content.Materials.First(m => m != null && m.Id == p.ingredient), count = p.count }).ToArray(),
                r.Servings, r.Buff.Select(b => new MealRecipeAsset.Buff { stat = b.stat, amount = b.amount }).ToArray(), r.Known, r.Price))).ToArray();
            var sale = RecipeTable.Select((r, i) => (r, i)).Where(x => x.r.SoldAtGuild).Select(x => recipes[x.i]).ToArray();
            var kitchen = GetOrCreate<KitchenAsset>("Kitchens", "Guild Kitchen", a =>
            {
                var centre = hub.ToDefinition().Centre;
                a.Set("guild-kitchen", "Guild Kitchen", new Vector3(centre.X - 7f, 0f, centre.Z - 5f), 2.5f, sale);
            });
            content.SetCooking(WithEveryProjectAsset(content.MealRecipes, recipes), WithEveryProjectAsset(content.Kitchens, new[] { kitchen }));
        }
    }
}
