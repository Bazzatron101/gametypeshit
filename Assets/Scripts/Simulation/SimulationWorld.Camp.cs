using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>What a camp would be like if the party made it now (ticket 120): shown on the camp screen as the warning before a poor camp.</summary>
    public readonly struct CampForecast
    {
        /// <summary>Hunters present, so rations needed (one each).</summary>
        public readonly int Hunters;
        public readonly int Rations;

        /// <summary>The best kit's condition, or -1 when nobody carries one.</summary>
        public readonly int KitCondition;

        /// <summary>The share of the heal and mana refill they would get, 0 to 100, after the food shortage and any halving for no kit.</summary>
        public readonly int RestorePercent;

        /// <summary>The damage the penalty leaves them with, as a percentage (100 for none), lasting through the next floor.</summary>
        public readonly int DamagePercent;

        public bool ShortOfFood => Rations < Hunters;
        public bool NoGear => KitCondition < 0;
        public bool WornGear => KitCondition >= 0 && DamagePercent < 100;
        public bool IsGood => !ShortOfFood && !NoGear && !WornGear;

        public CampForecast(int hunters, int rations, int kitCondition, int restorePercent, int damagePercent)
        {
            Hunters = hunters;
            Rations = rations;
            KitCondition = kitCondition;
            RestorePercent = restorePercent;
            DamagePercent = damagePercent;
        }
    }

    /// <summary>The camp vote at a staircase (ticket 120): Camp or Push on, a tie to the host, then the stairs.</summary>
    public sealed partial class SimulationWorld
    {
        private sealed class CampVote
        {
            public int Delta;
            public readonly Dictionary<int, bool> Votes = new Dictionary<int, bool>(); // player id -> true for camp
            public readonly Dictionary<int, string> Meals = new Dictionary<int, string>(); // player id -> a meal id or "skip" (ticket 135)
        }

        /// <summary>The awake limit in seconds (ticket 121).</summary>
        public float AwakeLimitSeconds => _config.AwakeLimitMinutes * 60f;

        /// <summary>Fatigue (ticket 121): the party has been awake in the gate for the whole limit. Cleared by a camp, poor ones too.</summary>
        private bool IsFatigued() => _gate != null && _config.AwakeLimitMinutes > 0f && _gate.AwakeTicks >= SecondsToTicks(AwakeLimitSeconds);

        /// <summary>Whether a camp vote is open at the stairs the party stands on (ticket 120).</summary>
        public bool IsCampVoteOpen => _gate?.Camp != null;

        /// <summary>How each hunter has voted: true camp, false push on. Not in the list: not yet.</summary>
        public IReadOnlyDictionary<PlayerId, bool> CampVotes =>
            (_gate?.Camp?.Votes ?? new Dictionary<int, bool>()).ToDictionary(p => new PlayerId(p.Key), p => p.Value);

        /// <summary>What a camp would do for the party now.</summary>
        public CampForecast ForecastCamp()
        {
            var present = _players.Where(p => !p.Away && p.IsAlive).ToList();
            var rations = PartyRations();
            var best = BestCampKit();
            var kit = best.HasValue ? best.Value.kit.Condition : -1;
            var food = present.Count == 0 ? 100 : Math.Min(100, rations * 100 / present.Count);
            var restore = kit < 0 ? food * Math.Clamp(_config.NoGearHealingPercent, 0, 100) / 100 : food;
            var damage = kit < 0 ? _config.NoGearDamagePercent
                : kit < _config.GoodGearPercent ? _config.WornGearDamagePercent : 100;
            return new CampForecast(present.Count, rations, kit, restore, damage);
        }

        /// <summary>The vote command (the sell command's text <c>camp:yes</c> or <c>camp:no</c>).</summary>
        private bool TryCampVote(Player player, string text, int tick)
        {
            if (!text.StartsWith("camp:", StringComparison.Ordinal)) return false;
            if (_gate?.Camp == null || player.Away || !player.IsAlive) return true;
            _gate.Camp.Votes[player.Id.Value] = text == "camp:yes";
            ResolveCamp(tick);
            return true;
        }

        /// <summary>Closes the vote once everyone present has voted: the majority, a tie to the host.</summary>
        private void ResolveCamp(int tick)
        {
            var camp = _gate.Camp;
            var voters = _players.Where(p => !p.Away && p.IsAlive).ToList();
            if (camp == null || voters.Count == 0 || voters.Any(p => !camp.Votes.ContainsKey(p.Id.Value))) return;
            var yes = voters.Count(p => camp.Votes[p.Id.Value]);
            var no = voters.Count - yes;
            bool doCamp;
            if (yes != no) doCamp = yes > no;
            else
            {
                var host = _worldOwner.HasValue && voters.Any(p => p.Id == _worldOwner.Value) ? _worldOwner.Value : voters.OrderBy(p => p.Id.Value).First().Id;
                doCamp = camp.Votes[host.Value];
            }
            var delta = camp.Delta;
            _gate.Camp = null;
            if (doCamp) MakeCamp(voters, tick, camp.Meals);
            MoveFloor(delta, tick);
        }

        /// <summary>
        /// The camp (ticket 120): one ration each from the party's food and the best kit wears. With enough food and a kit at the good
        /// threshold or better, everyone heals fully and refills mana; short of food they get that share; a worn kit or none takes damage
        /// off them through the next floor, and no kit halves what they get back.
        /// </summary>
        private void MakeCamp(List<Player> voters, int tick, Dictionary<int, string> mealVotes)
        {
            var forecast = ForecastCamp();
            _gate.AwakeTicks = 0; // a camp clears fatigue even when it is a poor one (ticket 121)
            var need = voters.Count;

            // The meal the party voted for (ticket 135): a serving each as their ration, its buff and the healing scaled by servings over hunters;
            // plain food makes up the rest of the rations. No meal chosen: any earlier buff ends.
            var mealEaten = 0;
            var mealScale = 100;
            var chosen = ChooseMeal(mealVotes, voters);
            if (chosen != null) (mealEaten, mealScale) = EatMeal(voters, chosen);
            else foreach (var player in voters) ClearMealBuff(player);
            var taken = Math.Min(Math.Max(0, forecast.Rations - mealEaten), need - mealEaten);
            TakeRations(taken);
            forecast = new CampForecast(forecast.Hunters, forecast.Rations, forecast.KitCondition, forecast.RestorePercent * mealScale / 100, forecast.DamagePercent);
            if (forecast.KitCondition >= 0) WearBestCampKit();
            foreach (var player in voters)
            {
                var restore = forecast.RestorePercent;
                player.Health = Math.Min(player.MaxHealth, player.Health + (int)((long)(player.MaxHealth - player.Health) * restore / 100));
                var maxMana = ComputeMaxMana(player);
                player.Mana = Math.Min(maxMana, ManaOf(player) + (int)((long)(maxMana - ManaOf(player)) * restore / 100));
                player.CampDamagePercent = forecast.DamagePercent;
            }
            _events.Add(new CampMade(tick, Math.Min(forecast.Rations, need), need, forecast.KitCondition, forecast.RestorePercent, forecast.DamagePercent));
        }
    }
}
