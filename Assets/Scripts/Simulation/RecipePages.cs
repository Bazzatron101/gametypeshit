using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A recipe page lying in the overworld (ticket 145). Reading it (E) teaches its gear or meal recipe for good, once per character; it stays
    /// where it is, greyed, for a hunter who has it. A found gear recipe works at any smith, a found meal recipe at any kitchen.
    /// </summary>
    public sealed class RecipePage
    {
        public string Id { get; set; }
        public Vec3 Position { get; set; }

        /// <summary>The gear recipe it teaches, or null.</summary>
        public string GearRecipeId { get; set; }

        /// <summary>The meal recipe it teaches, or null.</summary>
        public string MealRecipeId { get; set; }
    }

    /// <summary>
    /// Where the recipe pages lie (ticket 145), worked out the same way on every machine from the gate sites, so a new layout or a re-bake
    /// need not carry them. Every recipe that no smith teaches and no kitchen sells gets one page. The gate sites are ranked highest first
    /// and the pages go round them in that order (the strongest recipes first), so higher-rank regions hold more of them. Each page lies
    /// off to the side of its gate's entrance, outside its leak zone, at a landmark's distance.
    /// </summary>
    public static class RecipePagePlanner
    {
        public static List<RecipePage> Plan(SimulationConfig config)
        {
            var pages = new List<RecipePage>();
            var overworld = config.Overworld;
            if (overworld == null || overworld.Gates.Count == 0) return pages;

            var taught = new HashSet<string>((config.Smiths ?? Array.Empty<SmithDefinition>()).SelectMany(s => s.RecipeIds));
            var sold = new HashSet<string>((config.Kitchens ?? Array.Empty<KitchenDefinition>()).SelectMany(k => k.RecipesForSale));
            var found = (config.GearRecipes ?? Array.Empty<GearRecipeDefinition>()).Where(r => !taught.Contains(r.Id)).OrderBy(r => r.Id, StringComparer.Ordinal)
                .Select(r => (gear: r.Id, meal: (string)null))
                .Concat((config.MealRecipes ?? Array.Empty<MealRecipeDefinition>()).Where(r => !r.KnownFromStart && !sold.Contains(r.Id)).OrderBy(r => r.Id, StringComparer.Ordinal)
                    .Select(r => (gear: (string)null, meal: r.Id))).ToList();

            var sites = overworld.Gates.Where(g => g != null)
                .OrderByDescending(g => config.Progression.RankIndexOf(config.Gates?.FirstOrDefault(x => x.Id == g.GateId)?.Rank))
                .ThenBy(g => g.GateId, StringComparer.Ordinal).ToList();
            var perSite = new Dictionary<string, int>();
            var distance = Math.Max(2f, overworld.LeakRadius) + 25f;
            for (var i = 0; i < found.Count; i++)
            {
                var site = sites[i % sites.Count];
                perSite.TryGetValue(site.GateId, out var n);
                perSite[site.GateId] = n + 1;
                var angle = (0.15f + n * 0.37f) * 2f * (float)Math.PI;
                pages.Add(new RecipePage
                {
                    Id = $"page-{found[i].gear ?? found[i].meal}",
                    Position = new Vec3(site.Entrance.X + (float)Math.Cos(angle) * distance, 0f, site.Entrance.Z + (float)Math.Sin(angle) * distance),
                    GearRecipeId = found[i].gear, MealRecipeId = found[i].meal,
                });
            }
            return pages;
        }
    }

    public sealed partial class SimulationWorld
    {
        private IReadOnlyList<RecipePage> _recipePages;

        /// <summary>How close a hunter stands to read a page.</summary>
        public const float PageReach = 2.5f;

        /// <summary>Every recipe page in the overworld: the configured ones, or the planner's when the overworld asks for them.</summary>
        public IReadOnlyList<RecipePage> RecipePages
        {
            get
            {
                if (_recipePages != null) return _recipePages;
                var overworld = _config.Overworld;
                return _recipePages = overworld == null ? Array.Empty<RecipePage>()
                    : overworld.RecipePages.Count > 0 ? overworld.RecipePages
                    : overworld.PlanRecipePages ? RecipePagePlanner.Plan(_config) : (IReadOnlyList<RecipePage>)Array.Empty<RecipePage>();
            }
        }

        /// <summary>Whether the hunter already has the recipe this page teaches (the page shows greyed).</summary>
        public bool HasReadPage(PlayerId id, RecipePage page) => HasReadPage(FindPlayer(id), page);

        private static bool HasReadPage(Player player, RecipePage page) =>
            page.GearRecipeId != null ? player.KnownGearRecipes.Contains(page.GearRecipeId) : page.MealRecipeId != null && player.KnownRecipes.Contains(page.MealRecipeId);

        /// <summary>The nearest page within reach, or null. Never in a gate.</summary>
        public RecipePage RecipePageInReach(PlayerId id)
        {
            if (!InOverworld) return null;
            var at = FindPlayer(id).Position;
            RecipePage best = null;
            var bestDistance = PageReach;
            foreach (var page in RecipePages)
            {
                var d = Flat(at - page.Position).Length;
                if (d <= bestDistance) { best = page; bestDistance = d; }
            }
            return best;
        }

        /// <summary>The read command (the sell command's text <c>readpage:ID</c>): learns the page's recipe, once.</summary>
        private bool TryReadPage(Player player, string text)
        {
            if (!text.StartsWith("readpage:", StringComparison.Ordinal)) return false;
            var near = RecipePageInReach(player.Id);
            if (near == null || near.Id != text.Substring(9) || !player.IsAlive || HasReadPage(player, near)) return true;
            if (near.GearRecipeId != null) player.KnownGearRecipes.Add(near.GearRecipeId);
            else if (near.MealRecipeId != null) player.KnownRecipes.Add(near.MealRecipeId);
            return true;
        }

        private void ValidateRecipePages()
        {
            foreach (var page in _config.Overworld?.RecipePages ?? new List<RecipePage>())
            {
                if (page == null || string.IsNullOrWhiteSpace(page.Id)) throw new ArgumentException("A recipe page has no Id.", nameof(_config));
                if ((page.GearRecipeId == null) == (page.MealRecipeId == null)) throw new ArgumentException($"Recipe page '{page.Id}' must teach one gear recipe or one meal recipe.", nameof(_config));
                if (page.GearRecipeId != null && GearRecipeById(page.GearRecipeId) == null) throw new ArgumentException($"Recipe page '{page.Id}' teaches gear recipe '{page.GearRecipeId}', which is not in the game.", nameof(_config));
                if (page.MealRecipeId != null && RecipeById(page.MealRecipeId) == null) throw new ArgumentException($"Recipe page '{page.Id}' teaches meal recipe '{page.MealRecipeId}', which is not in the game.", nameof(_config));
            }
        }
    }
}
