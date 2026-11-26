using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A scroll (ticket 113): loot that teaches one skill when read. It is locked to classes and specialties:
    /// a hunter can read it if their class is in <see cref="ClassIds"/> or one of their specialties is in
    /// <see cref="SpecialtyIds"/>. Both lists empty means any class.
    /// </summary>
    public sealed class ScrollDefinition : LootDefinition
    {
        public string SkillId { get; set; } = "";
        public string[] ClassIds { get; set; } = Array.Empty<string>();
        public string[] SpecialtyIds { get; set; } = Array.Empty<string>();

        /// <summary>How rare the scroll is in a drop list (ticket 114): it weighs the draw like gear's tier. A scroll any class can read is Rare, so it comes up less.</summary>
        public Rarity Rarity { get; set; }
    }

    public sealed partial class SimulationWorld
    {
        private Dictionary<string, ScrollDefinition> _scrollById;

        private void IndexAndValidateScrolls()
        {
            _scrollById = new Dictionary<string, ScrollDefinition>(StringComparer.Ordinal);
            foreach (var scroll in _config.Scrolls ?? Array.Empty<ScrollDefinition>())
            {
                if (scroll == null) throw new ArgumentException("A scroll is missing (null).", nameof(_config));
                void Require(bool ok, string problem)
                {
                    if (!ok) throw new ArgumentException($"Scroll '{scroll.Id}': {problem}", nameof(_config));
                }
                Require(!string.IsNullOrWhiteSpace(scroll.Id), "has no Id.");
                Require(!string.IsNullOrWhiteSpace(scroll.Name), "has no Name.");
                Require(!_scrollById.ContainsKey(scroll.Id), "is defined twice.");
                Require(scroll.SellValue >= 1, "SellValue must be at least 1.");
                Require(_config.Skills.Any(s => s.Id == scroll.SkillId), $"skill '{scroll.SkillId}' is not one of the game's skills.");
                foreach (var classId in scroll.ClassIds ?? Array.Empty<string>())
                    Require(_config.ClassById(classId) != null, $"class '{classId}' is not one of the game's classes.");
                foreach (var specialtyId in scroll.SpecialtyIds ?? Array.Empty<string>())
                    Require(_config.SpecialtyById(specialtyId) != null, $"specialty '{specialtyId}' is not one of the game's specialties.");
                _scrollById[scroll.Id] = scroll;
            }
            foreach (var gate in _config.Gates ?? Array.Empty<GateDefinition>())
            foreach (var pair in gate.ClassScrollIds)
            {
                if (_config.ClassById(pair.Key) == null) throw new ArgumentException($"Gate '{gate.Id}': its quest reward names class '{pair.Key}', which is not one of the game's classes.", nameof(_config));
                if (!string.IsNullOrEmpty(pair.Value) && !_scrollById.ContainsKey(pair.Value))
                    throw new ArgumentException($"Gate '{gate.Id}': its quest reward for '{pair.Key}' names scroll '{pair.Value}', which is not in the game's scroll list.", nameof(_config));
            }
            foreach (var gate in _config.Gates ?? Array.Empty<GateDefinition>())
            foreach (var scroll in gate.RewardPool.OfType<ScrollDefinition>())
                if (!_scrollById.TryGetValue(scroll.Id ?? "", out var known) || known != scroll)
                    throw new ArgumentException($"Gate '{gate.Id}' drops scroll '{scroll.Id}', which is not in the game's scroll list.", nameof(_config));
        }

        /// <summary>A scroll by id, or null.</summary>
        public ScrollDefinition ScrollById(string id) => id != null && _scrollById.TryGetValue(id, out var s) ? s : null;

        /// <summary>Whether <paramref name="scroll"/> can be read by this hunter: their class or a specialty matches the lock, and they do not know its skill.</summary>
        public bool CanRead(PlayerId id, ScrollDefinition scroll) => CanRead(FindPlayer(id), scroll);

        private static bool CanRead(Player player, ScrollDefinition scroll)
        {
            if (scroll == null || player.KnownSkills.Any(s => s.Id == scroll.SkillId)) return false;
            var classes = scroll.ClassIds ?? Array.Empty<string>();
            var specialties = scroll.SpecialtyIds ?? Array.Empty<string>();
            if (classes.Length == 0 && specialties.Length == 0) return true;
            return (player.Class != null && Array.IndexOf(classes, player.Class.Id) >= 0) ||
                   player.Specialties.Any(sp => Array.IndexOf(specialties, sp.Id) >= 0);
        }

        /// <summary>Puts a scroll in the player's hands (a test, the arena). Takes effect at the start of the next tick.</summary>
        public void GiveScroll(PlayerId id, string scrollId)
        {
            var player = FindPlayer(id);
            var scroll = ScrollById(scrollId) ?? throw new ArgumentException($"No scroll has the id '{scrollId}'.", nameof(scrollId));
            Enqueue(_ => player.Scrolls.Add(scroll));
        }

        private void TryReadScroll(Player player, string scrollId, int tick)
        {
            if (player.IsAlive && scrollId != null) ReadScroll(player, scrollId, tick);
        }

        private void TryGiveScroll(Player player, PlayerId to, string scrollId)
        {
            if (!player.IsAlive || to == player.Id || !_playersById.TryGetValue(to, out var target)) return;
            var scroll = player.Scrolls.FirstOrDefault(s => s.Id == scrollId);
            if (scroll == null || !CanRead(target, scroll)) return;
            player.Scrolls.Remove(scroll);
            target.Scrolls.Add(scroll);
        }

        /// <summary>Reads a held scroll: learns its skill for good and uses the scroll up. A scroll the hunter cannot read stays in the bag.</summary>
        private void ReadScroll(Player player, string scrollId, int tick)
        {
            var scroll = player.Scrolls.FirstOrDefault(s => s.Id == scrollId);
            if (scroll == null || !CanRead(player, scroll)) return;
            var skill = _config.Skills.First(s => s.Id == scroll.SkillId);
            player.Scrolls.Remove(scroll);
            var slot = Learn(player, skill);
            _events.Add(new SkillUnlocked(tick, player.Id, skill, slot));
        }
    }
}
