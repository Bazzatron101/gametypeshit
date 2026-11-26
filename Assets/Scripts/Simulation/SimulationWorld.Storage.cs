using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>A chest in a town where a hunter keeps items out of their bag (ticket 144).</summary>
    public sealed class StorageDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public Vec3 Position { get; set; }

        /// <summary>How close a player stands to use it.</summary>
        public float Radius { get; set; } = 2.5f;
    }

    /// <summary>
    /// Storage (ticket 144): per character, at a chest in town, never in a gate. Gear and stacks of materials move between the bag
    /// and the chest. The commands ride the sell command's text so no new wire field is needed: <c>store:ID</c> and <c>take:ID</c> move one
    /// (gear is always one), <c>store-all:ID</c> and <c>take-all:ID</c> move a whole stack. No size limit.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>Every chest in the world.</summary>
        public IReadOnlyList<StorageDefinition> Storages => _config.Storages ?? Array.Empty<StorageDefinition>();

        /// <summary>The chest this player stands at, or null. Never inside a gate.</summary>
        public StorageDefinition StorageInReach(PlayerId id)
        {
            if (_gate != null) return null;
            var at = FindPlayer(id).Position;
            foreach (var chest in Storages)
                if (Flat(at - chest.Position).Length <= chest.Radius) return chest;
            return null;
        }

        /// <summary>Handles a storage command; false when the text is not one (so the sale rules read it).</summary>
        /// <param name="storing">True to put in, false to take out.</param>
        /// <param name="all">The whole stack of a material, not one.</param>
        private void TryStorageCommand(Player player, string id, bool storing, bool all)
        {
            if (id == null || StorageInReach(player.Id) == null) return; // not at a chest: nothing moves

            if (MaterialById(id) != null)
            {
                var from = storing ? player.Materials : player.StoredMaterials;
                var to = storing ? player.StoredMaterials : player.Materials;
                if (!from.TryGetValue(id, out var have) || have <= 0) return;
                var moved = all ? have : 1;
                if (have - moved <= 0) from.Remove(id); else from[id] = have - moved;
                to.TryGetValue(id, out var there);
                to[id] = (int)Math.Min(int.MaxValue, (long)there + moved);
                return;
            }

            var gear = GearById(id);
            if (gear == null) return;
            if (storing)
            {
                var piece = player.Bag.FirstOrDefault(g => g.Id == id);
                if (piece == null || player.Worn.Any(w => w == piece)) return; // worn pieces come off first
                player.Bag.Remove(piece);
                player.StoredGear.Add(piece);
            }
            else
            {
                var piece = player.StoredGear.FirstOrDefault(g => g.Id == id);
                if (piece == null) return;
                player.StoredGear.Remove(piece);
                player.Bag.Add(piece);
            }
        }
    }
}
