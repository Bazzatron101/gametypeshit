using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>A cooked meal the party carries (ticket 135): what it is, how many servings the present hunters hold between them, and its buff.</summary>
    public readonly struct MealSupply
    {
        public readonly string Id;
        public readonly string Name;
        public readonly int Servings;
        public readonly IReadOnlyList<StatBonus> Buff;

        public MealSupply(string id, string name, int servings, IReadOnlyList<StatBonus> buff)
        {
            Id = id;
            Name = name;
            Servings = servings;
            Buff = buff;
        }
    }

    /// <summary>
    /// Meal buffs at camp (ticket 135, ADR 0030). At the stairs the party votes on one meal beside camp or push on; everyone present eats a
    /// serving as their ration and gets its buff until the next camp. Short of servings, the buff and the camp's healing scale by servings
    /// over hunters present, and plain food makes up the rations. Before the first floor the party can vote to eat a meal for its buff only.
    /// The meal commands ride the sell command's text: <c>meal:ID</c> (a meal's id) or <c>meal:skip</c>.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>The meals the present hunters carry, with their servings and buffs, most servings first.</summary>
        public IReadOnlyList<MealSupply> PartyMealSupply()
        {
            var totals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var player in _players)
            {
                if (player.Away) continue;
                foreach (var pair in player.FoodStacks)
                    if (FoodById(pair.Key) is { IsMeal: true }) totals[pair.Key] = totals.TryGetValue(pair.Key, out var n) ? n + pair.Value : pair.Value;
            }
            return totals.Select(t => { var food = FoodById(t.Key); return new MealSupply(t.Key, food.Name, t.Value, food.Buff); })
                .OrderByDescending(m => m.Servings).ThenBy(m => m.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>The meal each hunter has voted for at the open camp vote: a meal id, or "skip" for plain food. Not in the list: not yet.</summary>
        public IReadOnlyDictionary<PlayerId, string> CampMealVotes =>
            (_gate?.Camp?.Meals ?? new Dictionary<int, string>()).ToDictionary(p => new PlayerId(p.Key), p => p.Value);

        /// <summary>Whether the party's vote on a meal before the first floor is open.</summary>
        public bool IsEntranceMealOpen => _gate?.EntranceMeal != null;

        /// <summary>How each hunter has voted on the entrance meal.</summary>
        public IReadOnlyDictionary<PlayerId, string> EntranceMealVotes =>
            (_gate?.EntranceMeal?.Meals ?? new Dictionary<int, string>()).ToDictionary(p => new PlayerId(p.Key), p => p.Value);

        /// <summary>Opens the entrance meal vote when the party carries any meal (called as a gate starts).</summary>
        private void OpenEntranceMeal()
        {
            if (_gate == null || _gate.FloorIndex != 0 || PartyMealSupply().Count == 0) return;
            _gate.EntranceMeal = new CampVote();
        }

        private bool TryMealVote(Player player, string text, int tick)
        {
            if (!text.StartsWith("meal:", StringComparison.Ordinal)) return false;
            var choice = text.Substring(5);
            if (_gate == null || player.Away || !player.IsAlive) return true;
            if (choice != "skip" && PartyMealSupply().All(m => m.Id != choice)) return true;
            if (_gate.Camp != null) { _gate.Camp.Meals[player.Id.Value] = choice; return true; } // counted when the camp is made
            if (_gate.EntranceMeal == null) return true;
            _gate.EntranceMeal.Meals[player.Id.Value] = choice;
            var voters = _players.Where(p => !p.Away && p.IsAlive).ToList();
            if (voters.All(p => _gate.EntranceMeal.Meals.ContainsKey(p.Id.Value)))
            {
                var chosen = ChooseMeal(_gate.EntranceMeal.Meals, voters);
                _gate.EntranceMeal = null;
                if (chosen != null) EatMeal(voters, chosen);
            }
            return true;
        }

        /// <summary>The meal with the most votes among the present hunters, a tie to the host's own vote; null for plain food (every "skip", or no votes).</summary>
        private string ChooseMeal(Dictionary<int, string> votes, List<Player> voters)
        {
            var tally = voters.Where(p => votes.ContainsKey(p.Id.Value)).GroupBy(p => votes[p.Id.Value]).Select(g => (meal: g.Key, count: g.Count())).ToList();
            if (tally.Count == 0) return null;
            var top = tally.Max(t => t.count);
            var leaders = tally.Where(t => t.count == top).Select(t => t.meal).ToList();
            string pick;
            if (leaders.Count == 1) pick = leaders[0];
            else
            {
                var host = _worldOwner.HasValue && voters.Any(p => p.Id == _worldOwner.Value) ? _worldOwner.Value : voters.OrderBy(p => p.Id.Value).First().Id;
                pick = votes.TryGetValue(host.Value, out var hostChoice) && leaders.Contains(hostChoice) ? hostChoice : leaders.OrderBy(m => m, StringComparer.Ordinal).First();
            }
            return pick == "skip" ? null : pick;
        }

        /// <summary>
        /// Everyone present eats a serving of <paramref name="mealId"/> (as many as the party has, up to one each) and gets its buff, scaled by
        /// servings over hunters. Replaces any earlier buff. Returns the servings eaten and the scale as a percentage.
        /// </summary>
        private (int eaten, int scalePercent) EatMeal(List<Player> voters, string mealId)
        {
            var food = FoodById(mealId);
            var need = voters.Count;
            var eaten = 0;
            foreach (var holder in _players.Where(p => !p.Away).OrderBy(p => p.Id.Value))
            {
                while (eaten < need && holder.FoodStacks.TryGetValue(mealId, out var have) && have > 0)
                {
                    if (have == 1) holder.FoodStacks.Remove(mealId); else holder.FoodStacks[mealId] = have - 1;
                    eaten++;
                }
            }
            var scale = need == 0 ? 0 : eaten * 100 / need;
            foreach (var player in voters)
            {
                Array.Clear(player.MealStats, 0, player.MealStats.Length);
                foreach (var bonus in food.Buff) player.MealStats[(int)bonus.Stat] += (bonus.Amount * scale + 50) / 100;
                player.MealName = food.Name;
                player.MealPercent = scale;
                RefreshMaxHealthAfterGearChange(player);
            }
            return (eaten, scale);
        }

        private void ClearMealBuff(Player player)
        {
            if (player.MealName == null && player.MealStats.All(s => s == 0)) return;
            Array.Clear(player.MealStats, 0, player.MealStats.Length);
            player.MealName = null;
            player.MealPercent = 0;
            RefreshMaxHealthAfterGearChange(player);
        }

        private static int MealStatBonus(Player player, Stat stat) => player.MealStats[(int)stat];
    }
}
