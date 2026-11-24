using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A crafting material (ticket 127): overworld wood, stone, herb, hide and fibre; ore and special materials from dungeons.
    /// It stacks in the bag with a count, belongs to a rank tier, and spares sell at stores. Never in a gate's reward pool: other
    /// tickets decide where each one is found.
    /// </summary>
    public sealed class MaterialDefinition : LootDefinition
    {
        /// <summary>The rank this material belongs to ("E", "C", "A"): the lowest rank of the band it is found in.</summary>
        public string Tier { get; set; }

        /// <summary>An ingredient for cooking (ticket 133), not a crafting material. The bag shows it with food.</summary>
        public bool IsIngredient { get; set; }

        /// <summary>Gathered at spots in the overworld (ticket 133): the planner places spots for it.</summary>
        public bool Gathered { get; set; }

        /// <summary>Gold a market charges for one, or 0 when it is not sold (ticket 133).</summary>
        public int Price { get; set; }
    }

    public sealed partial class SimulationWorld
    {
        private Dictionary<string, MaterialDefinition> _materialsById;

        private void IndexMaterials()
        {
            _materialsById = new Dictionary<string, MaterialDefinition>(StringComparer.Ordinal);
            foreach (var material in _config.Materials ?? Array.Empty<MaterialDefinition>())
            {
                if (material == null || string.IsNullOrWhiteSpace(material.Id)) throw new ArgumentException("A material has no Id.", nameof(_config));
                if (material.SellValue < 1) throw new ArgumentException($"Material '{material.Id}': SellValue must be at least 1.", nameof(_config));
                if (_materialsById.ContainsKey(material.Id) || _lootById.ContainsKey(material.Id))
                    throw new ArgumentException($"Material '{material.Id}' shares its id with another item.", nameof(_config));
                _materialsById[material.Id] = material;
                _lootById[material.Id] = material; // so a store can price it like any item
            }
        }

        /// <summary>Every material in the game.</summary>
        public IReadOnlyList<MaterialDefinition> Materials => _config.Materials ?? Array.Empty<MaterialDefinition>();

        /// <summary>A material by id, or null.</summary>
        public MaterialDefinition MaterialById(string id) => id != null && _materialsById.TryGetValue(id, out var m) ? m : null;

        /// <summary>How many of a material the player carries.</summary>
        public int MaterialCount(PlayerId player, string materialId) =>
            FindPlayer(player).Materials.TryGetValue(materialId ?? "", out var n) ? n : 0;

        /// <summary>
        /// Gives the player <paramref name="count"/> of a material at the start of the next tick (found, crafted, taken from storage).
        /// Host only. Throws now if the game has no such material.
        /// </summary>
        public void GrantMaterial(PlayerId id, string materialId, int count)
        {
            if (MaterialById(materialId) == null) throw new ArgumentException($"There is no material '{materialId}'.", nameof(materialId));
            var player = FindPlayer(id);
            Enqueue(tick => AddMaterial(player, materialId, count));
        }

        private static void AddMaterial(Player player, string materialId, int count)
        {
            if (count <= 0) return;
            player.Materials.TryGetValue(materialId, out var have);
            player.Materials[materialId] = (int)Math.Min(int.MaxValue, (long)have + count);
        }

        /// <summary>Sells one of a material, or all of it when the id starts with <c>all:</c>. False when there is nothing to sell.</summary>
        private bool TrySellMaterial(Player player, string itemId, ShopDefinition shop, int tick)
        {
            var all = itemId.StartsWith("all:", StringComparison.Ordinal);
            var id = all ? itemId.Substring(4) : itemId;
            if (!_materialsById.ContainsKey(id)) return false;
            if (!player.Materials.TryGetValue(id, out var have) || have <= 0) return true; // a material, but none to sell
            var sold = all ? have : 1;
            var gold = SellPrice(shop, id) * sold;
            if (have - sold <= 0) player.Materials.Remove(id);
            else player.Materials[id] = have - sold;
            player.Gold = (int)Math.Min(int.MaxValue, (long)player.Gold + gold);
            _events.Add(new ItemSold(tick, player.Id, id, shop.Id, gold));
            return true;
        }
    }
}
