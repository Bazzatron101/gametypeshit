using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A potion (ticket 142): bought at a market, stacks in the bag, kept for good, drunk with a key to give back a share of the
    /// hunter's mana, anywhere, in combat too. Drinking is instant; a cooldown stands between potions.
    /// </summary>
    public sealed class PotionDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";

        /// <summary>The share of maximum mana one potion restores (25 is a quarter).</summary>
        public int ManaPercent { get; set; } = 25;

        /// <summary>What a market asks for one, in gold.</summary>
        public int Price { get; set; } = 50;
    }

    public sealed partial class SimulationWorld
    {
        /// <summary>Every potion in the game.</summary>
        public IReadOnlyList<PotionDefinition> Potions => _config.Potions ?? Array.Empty<PotionDefinition>();

        public PotionDefinition PotionById(string id) => Potions.FirstOrDefault(p => p != null && p.Id == id);

        /// <summary>How many of a potion the player carries.</summary>
        public int PotionCount(PlayerId player, string potionId) =>
            FindPlayer(player).PotionStacks.TryGetValue(potionId ?? "", out var n) ? n : 0;

        /// <summary>Gives the player potions at the start of the next tick (a test, a reward). Host only.</summary>
        public void GrantPotion(PlayerId id, string potionId, int count)
        {
            if (PotionById(potionId) == null) throw new ArgumentException($"There is no potion '{potionId}'.", nameof(potionId));
            var player = FindPlayer(id);
            Enqueue(tick => AddPotions(player, potionId, count));
        }

        private static void AddPotions(Player player, string potionId, int count)
        {
            if (count <= 0) return;
            player.PotionStacks.TryGetValue(potionId, out var have);
            player.PotionStacks[potionId] = (int)Math.Min(int.MaxValue, (long)have + count);
        }

        /// <summary>Whole ticks until the player may drink again (0 when they may).</summary>
        public int PotionCooldownTicksLeft(PlayerId id) => Math.Max(0, FindPlayer(id).PotionReadyAtTick - (Tick + 1));

        /// <summary>The drink command (the sell command's text "drink"): the first potion held, if the cooldown is over.</summary>
        private bool TryDrink(Player player, string text, int tick)
        {
            if (text != "drink") return false;
            if (tick < player.PotionReadyAtTick) return true;
            var held = Potions.FirstOrDefault(p => p != null && player.PotionStacks.TryGetValue(p.Id, out var n) && n > 0);
            if (held == null) return true;
            var have = player.PotionStacks[held.Id];
            if (have <= 1) player.PotionStacks.Remove(held.Id); else player.PotionStacks[held.Id] = have - 1;
            var max = ComputeMaxMana(player);
            player.Mana = Math.Min(max, ManaOf(player) + (int)((long)max * held.ManaPercent / 100));
            player.PotionReadyAtTick = tick + Math.Max(0, SecondsToTicks(_config.PotionCooldownSeconds));
            return true;
        }
    }
}
