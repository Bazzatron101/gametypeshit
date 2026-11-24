using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Elites (ticket 68): now and then a room's ordinary enemy turns up as a named, tougher version of itself. The gate
    /// says which elites can appear, how likely each spawn is to be one, and how many can appear in an attempt. An
    /// elite fights as its base enemy does; it only has more health, harder hits, a bigger body, more XP and loot.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>An elite from the game's list by id, or null.</summary>
        public EliteDefinition EliteById(string id)
        {
            if (id == null) return null;
            foreach (var elite in _config.Elites ?? Array.Empty<EliteDefinition>())
                if (elite != null && elite.Id == id) return elite;
            return null;
        }

        private void ValidateElites(SimulationConfig config)
        {
            var elites = config.Elites ?? Array.Empty<EliteDefinition>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var elite in elites)
            {
                if (elite == null) throw new ArgumentException("An entry in the elite list is empty.", nameof(config));
                void Require(bool ok, string problem)
                {
                    if (!ok) throw new ArgumentException($"Elite '{elite.Id}': {problem}", nameof(config));
                }
                Require(!string.IsNullOrWhiteSpace(elite.Id), "it needs an id.");
                Require(ids.Add(elite.Id), "its id is used twice.");
                Require(!string.IsNullOrWhiteSpace(elite.Name), "it needs a name for its nameplate.");
                Require(elite.BasedOn != null, "it must be based on an enemy.");
                Require(elite.BasedOn.Boss == null, "a boss has no elite version.");
                Require(elite.BasedOn.Elite == null, "it cannot be based on another elite.");
                Require(elite.HealthPercent >= 100 && elite.DamagePercent >= 100 && elite.SizePercent >= 100,
                    "an elite is tougher than its base: health, damage and size at 100% or more.");
                Require(elite.BonusXp >= 0, "its bonus XP cannot be negative.");
                Require(elite.Loot.All(item => item != null && !string.IsNullOrEmpty(item.Id)), "every item it drops needs an id.");
            }
            foreach (var gate in config.Gates ?? Array.Empty<GateDefinition>())
            {
                void Require(bool ok, string problem)
                {
                    if (!ok) throw new ArgumentException($"Gate '{gate.Id}': {problem}", nameof(config));
                }
                Require(gate.EliteChancePercent >= 0 && gate.EliteChancePercent <= 100, "its elite chance must be 0 to 100.");
                Require(gate.MaxElites >= 0, "it cannot allow fewer than no elites.");
                foreach (var elite in gate.Elites)
                    Require(elite != null && elites.Contains(elite), $"elite '{elite?.Id}' is not in the game's elite list.");
            }
        }

        /// <summary>How many elites have appeared in the running attempt (rooms that start over give theirs back).</summary>
        private int ElitesInRun() => _gate.RoomElites.Sum();

        /// <summary>
        /// Whether a room's spawn of <paramref name="enemy"/> turns out to be an elite: the elite it is, or null. A fixed
        /// function of the tick, the room, the spawn's place in it and the attempt, so the host decides it alike every time
        /// it steps the same tick; guests learn it from snapshots.
        /// </summary>
        private EliteDefinition RollElite(EnemyDefinition enemy, int room, int index, int tick)
        {
            var gate = _gate.Definition;
            if (enemy.Boss != null || gate.EliteChancePercent <= 0 || ElitesInRun() >= gate.MaxElites) return null;
            var candidates = gate.Elites.Where(e => e.BasedOn == enemy).ToList();
            if (candidates.Count == 0) return null;
            var roll = Mix((uint)tick, (uint)(room * 4096 + index), (uint)_gate.Attempt);
            if (roll % 100 >= (uint)gate.EliteChancePercent) return null;
            return candidates[(int)(roll / 100 % (uint)candidates.Count)];
        }

        /// <summary>An elite's loot: every player present draws one item from its list, as from a gate's clear pool.</summary>
        /// <summary>The kill's race material (ticket 129), for each hunter present, from a hash of the tick, hunter and enemy.</summary>
        private void DropRaceMaterial(Enemy enemy, int tick)
        {
            DropRaceIngredients(enemy, tick);
            var materialId = enemy.Definition.Race?.SpecialMaterialId;
            if (materialId == null || MaterialById(materialId) == null) return;
            foreach (var player in _players)
            {
                if (player.Away) continue;
                var roll = Mix((uint)tick, (uint)player.Id.Value, (uint)enemy.Id.Value + 7919u);
                int count;
                if (enemy.Definition.Boss != null) count = 3 + (int)(roll % 3);
                else if (enemy.Definition.Elite != null) count = 1;
                else count = roll % 4 == 0 ? 1 : 0;
                AddMaterial(player, materialId, count);
            }
        }

        /// <summary>The kill's ingredients (ticket 133), for each hunter present, as for the race material but with their own rolls.</summary>
        private void DropRaceIngredients(Enemy enemy, int tick)
        {
            var race = enemy.Definition.Race;
            if (race == null) return;
            var boss = enemy.Definition.Boss != null;
            var elite = enemy.Definition.Elite != null;
            foreach (var player in _players)
            {
                if (player.Away) continue;
                if (race.IngredientId != null && MaterialById(race.IngredientId) != null)
                {
                    var roll = Mix((uint)tick, (uint)player.Id.Value, (uint)enemy.Id.Value + 104729u);
                    AddMaterial(player, race.IngredientId, boss ? 2 + (int)(roll % 2) : elite ? 1 : roll % 3 == 0 ? 1 : 0);
                }
                if (race.RareIngredientId != null && MaterialById(race.RareIngredientId) != null && (boss || elite))
                    AddMaterial(player, race.RareIngredientId, 1);
            }
        }

        private void DropEliteLoot(Enemy enemy, int tick)
        {
            var elite = enemy.Definition.Elite;
            if (elite == null || elite.Loot.Count == 0) return;
            var rankSteps = _gate != null ? Math.Max(0, _config.Progression.RankIndexOf(_gate.Definition.Rank)) : 0;
            foreach (var player in _players)
            {
                if (player.Away) continue;
                GrantDraw(player, elite.Loot, rankSteps, Mix((uint)tick, (uint)player.Id.Value, (uint)enemy.Id.Value), tick, enemy.Id);
            }
        }
    }
}
