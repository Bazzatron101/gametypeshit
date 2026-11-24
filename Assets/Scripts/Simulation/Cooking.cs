using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>One kind of ingredient a recipe uses, and how many.</summary>
    public sealed class RecipeIngredient
    {
        public string MaterialId { get; set; } = "";
        public int Count { get; set; } = 1;
    }

    /// <summary>
    /// A meal recipe (ticket 134): ingredients, how many servings one cook makes, and the buff each meal gives. A meal is food: one serving is
    /// one ration at camp, and it keeps forever. Simple recipes are known from the start; stronger ones are bought from an inn keeper or found.
    /// </summary>
    public sealed class MealRecipeDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public List<RecipeIngredient> Ingredients { get; } = new List<RecipeIngredient>();
        public int Servings { get; set; } = 2;

        /// <summary>The stats the meal raises, one or two, each by a set amount (before the cook's experience).</summary>
        public List<StatBonus> Buff { get; } = new List<StatBonus>();

        /// <summary>Known by every hunter from the start.</summary>
        public bool KnownFromStart { get; set; }

        /// <summary>Gold an inn keeper charges to teach it, for a recipe that is sold.</summary>
        public int Price { get; set; }
    }

    /// <summary>An inn's kitchen (ticket 134): where hunters cook, and the recipes its keeper teaches.</summary>
    public sealed class KitchenDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public Vec3 Position { get; set; }
        public float Radius { get; set; } = 2.5f;

        /// <summary>The recipe ids the keeper sells.</summary>
        public List<string> RecipesForSale { get; } = new List<string>();
    }

    public sealed partial class SimulationWorld
    {
        /// <summary>The meals cooked at which the buff grows: +10% at 25, +20% at 50, +30% at 100 (ticket 134).</summary>
        public static int CookingBonusPercent(int mealsCooked) => mealsCooked >= 100 ? 30 : mealsCooked >= 50 ? 20 : mealsCooked >= 25 ? 10 : 0;

        public IReadOnlyList<MealRecipeDefinition> MealRecipes => _config.MealRecipes ?? Array.Empty<MealRecipeDefinition>();
        public IReadOnlyList<KitchenDefinition> Kitchens => _config.Kitchens ?? Array.Empty<KitchenDefinition>();

        public MealRecipeDefinition RecipeById(string id) => MealRecipes.FirstOrDefault(r => r != null && r.Id == id);

        /// <summary>The id a meal is kept under: its recipe and the experience bonus it was cooked with, so meals of different strength do not stack as one.</summary>
        public static string MealId(string recipeId, int bonusPercent) => recipeId + "@" + bonusPercent;

        /// <summary>The meal behind a food id like <c>recipe@10</c> as a food: one ration a serving, its buff raised by the bonus. Null if it is not a meal.</summary>
        private FoodDefinition MealAsFood(string id)
        {
            var at = id?.LastIndexOf('@') ?? -1;
            if (at <= 0 || !int.TryParse(id.Substring(at + 1), out var bonus) || bonus < 0) return null;
            var recipe = RecipeById(id.Substring(0, at));
            if (recipe == null) return null;
            var food = new FoodDefinition { Id = id, Name = bonus > 0 ? $"{recipe.Name} (+{bonus}%)" : recipe.Name, Rations = 1, Price = 0, IsMeal = true };
            foreach (var b in recipe.Buff) food.Buff.Add(new StatBonus(b.Stat, (b.Amount * (100 + bonus) + 50) / 100));
            return food;
        }

        /// <summary>Whether this hunter knows the recipe.</summary>
        public bool KnowsRecipe(PlayerId id, string recipeId) => KnowsRecipe(FindPlayer(id), RecipeById(recipeId));

        private static bool KnowsRecipe(Player player, MealRecipeDefinition recipe) =>
            recipe != null && (recipe.KnownFromStart || player.KnownRecipes.Contains(recipe.Id));

        /// <summary>The kitchen this player stands at, or null. Never inside a gate.</summary>
        public KitchenDefinition KitchenInReach(PlayerId id)
        {
            if (_gate != null) return null;
            var at = FindPlayer(id).Position;
            foreach (var kitchen in Kitchens)
                if (Flat(at - kitchen.Position).Length <= kitchen.Radius) return kitchen;
            return null;
        }

        private void ValidateCooking()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var recipe in MealRecipes)
            {
                if (recipe == null || string.IsNullOrWhiteSpace(recipe.Id)) throw new ArgumentException("A meal recipe has no Id.", nameof(_config));
                void Require(bool ok, string problem)
                {
                    if (!ok) throw new ArgumentException($"Meal recipe '{recipe.Id}': {problem}", nameof(_config));
                }
                Require(ids.Add(recipe.Id), "is defined twice.");
                Require(!recipe.Id.Contains('@') && !recipe.Id.Contains(':'), "its id may not contain @ or :.");
                Require(!string.IsNullOrWhiteSpace(recipe.Name), "has no Name.");
                Require(recipe.Servings >= 1, "makes no servings.");
                Require(recipe.Ingredients.Count > 0, "has no ingredients.");
                foreach (var ingredient in recipe.Ingredients)
                {
                    Require(MaterialById(ingredient.MaterialId)?.IsIngredient == true, $"'{ingredient.MaterialId}' is not an ingredient.");
                    Require(ingredient.Count >= 1, $"uses none of '{ingredient.MaterialId}'.");
                }
                Require(recipe.Buff.Count >= 1 && recipe.Buff.Count <= 2, "must raise one or two stats.");
                Require(recipe.Buff.Select(b => b.Stat).Distinct().Count() == recipe.Buff.Count && recipe.Buff.All(b => b.Amount > 0), "its buff has a repeated stat or a bonus that is not positive.");
            }
            var kitchenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kitchen in Kitchens)
            {
                if (kitchen == null || string.IsNullOrWhiteSpace(kitchen.Id)) throw new ArgumentException("A kitchen has no Id.", nameof(_config));
                if (!kitchenIds.Add(kitchen.Id)) throw new ArgumentException($"Kitchen '{kitchen.Id}' is defined twice.", nameof(_config));
                if (!(kitchen.Radius > 0f)) throw new ArgumentException($"Kitchen '{kitchen.Id}': Radius must be positive.", nameof(_config));
                foreach (var recipeId in kitchen.RecipesForSale)
                    if (RecipeById(recipeId) == null) throw new ArgumentException($"Kitchen '{kitchen.Id}' sells recipe '{recipeId}', which is not in the game.", nameof(_config));
            }
        }

        /// <summary>The cook command <c>cook:recipe</c> and the learn command <c>learn:recipe</c>; false when the text is neither.</summary>
        private bool TryCookCommand(Player player, string text)
        {
            var cook = text.StartsWith("cook:", StringComparison.Ordinal);
            if (!cook && !text.StartsWith("learn:", StringComparison.Ordinal)) return false;
            var recipe = RecipeById(text.Substring(cook ? 5 : 6));
            var kitchen = KitchenInReach(player.Id);
            if (recipe == null || kitchen == null || !player.IsAlive) return true;

            if (!cook) // the keeper teaches a recipe for gold
            {
                if (!kitchen.RecipesForSale.Contains(recipe.Id) || KnowsRecipe(player, recipe) || recipe.Price <= 0 || player.Gold < recipe.Price) return true;
                player.Gold -= recipe.Price;
                player.KnownRecipes.Add(recipe.Id);
                return true;
            }

            if (!KnowsRecipe(player, recipe) || !CanCook(player, recipe)) return true;
            foreach (var ingredient in recipe.Ingredients)
            {
                var left = player.Materials[ingredient.MaterialId] - ingredient.Count;
                if (left <= 0) player.Materials.Remove(ingredient.MaterialId); else player.Materials[ingredient.MaterialId] = left;
            }
            AddFood(player, MealId(recipe.Id, CookingBonusPercent(player.MealsCooked)), recipe.Servings); // the bonus is fixed into the meal as it is cooked
            player.MealsCooked = (int)Math.Min(int.MaxValue, (long)player.MealsCooked + recipe.Servings);
            return true;
        }

        private static bool CanCook(Player player, MealRecipeDefinition recipe) =>
            recipe.Ingredients.All(i => player.Materials.TryGetValue(i.MaterialId, out var have) && have >= i.Count);

        /// <summary>Whether the hunter has the ingredients for one cook of the recipe (for the screen).</summary>
        public bool CanCook(PlayerId id, string recipeId) => RecipeById(recipeId) is { } recipe && CanCook(FindPlayer(id), recipe);
    }
}
