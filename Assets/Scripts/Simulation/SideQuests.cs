using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A side quest (ticket 161, ADR 0035): optional work that helps someone in the world. It is asked by a person in a town (who stands somewhere
    /// in the overworld), by the gate board, or both. It asks for a gate run, a hub errand (bring something back), or both. Skipping one blocks nothing.
    /// It is data: adding one needs no code.
    /// </summary>
    public sealed class SideQuestDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }

        /// <summary>The guild rank it is posted at (informational: the board shows it).</summary>
        public string Rank { get; set; }

        /// <summary>The person who asks, for the screen.</summary>
        public string Giver { get; set; }

        /// <summary>Where the giver stands, or null when nobody in a town asks (the board only). The player walks up and presses E.</summary>
        public Vec3? GiverPosition { get; set; }

        /// <summary>Instead of a fixed place: the giver stands in the village nearest this gate's site (the village the leak threatens). Used when <see cref="GiverPosition"/> is null.</summary>
        public string GiverNearGateId { get; set; }

        /// <summary>How close counts as being at the giver.</summary>
        public float GiverRadius { get; set; } = 3f;

        /// <summary>Offered on the gate board too.</summary>
        public bool OnBoard { get; set; }

        /// <summary>It is offered once this gate has been cleared in the world (null: always). Skipping the gate blocks only this.</summary>
        public string AfterGateId { get; set; }

        /// <summary>The gate to run and clear, or null for an errand only.</summary>
        public string GateId { get; set; }

        /// <summary>A hub errand: this many of a material, handed to the giver (or at the board). Null for none.</summary>
        public string ErrandMaterialId { get; set; }
        public int ErrandCount { get; set; }

        /// <summary>Solo: the gate run takes only the host; guests stay behind and bots do not come, until it is done.</summary>
        public bool Solo { get; set; }

        /// <summary>The reward: gold to each hunter in the party that did it, and development points (ticket 91) for the village it helped: the place named, else the village nearest the gate the giver is near (ticket 162).</summary>
        public int RewardGold { get; set; }
        public string RewardPlaceId { get; set; }
        public int RewardTownPoints { get; set; }

        public bool HasGateRun => !string.IsNullOrEmpty(GateId);
        public bool HasErrand => !string.IsNullOrEmpty(ErrandMaterialId) && ErrandCount > 0;
    }

    public sealed partial class SimulationWorld
    {
        /// <summary>The state of a side quest in this world.</summary>
        public const int SideQuestTaken = 1, SideQuestGateRunDone = 2, SideQuestDone = 3;

        private readonly Dictionary<string, int> _sideQuests = new Dictionary<string, int>();

        /// <summary>
        /// Every side quest started in this world and how far it got (1 taken, 2 gate run done with the errand left, 3 done): what the host's world
        /// saves, and what snapshots carry. A quest not listed is not started. The record of what was done (for tickets 162 and 163) is the ones at 3.
        /// </summary>
        public IReadOnlyDictionary<string, int> SideQuests => _sideQuests;

        /// <summary>Host only: the host's world's side quests (from its save), replacing any here. An older world has none done.</summary>
        public void SetSideQuests(IEnumerable<KeyValuePair<string, int>> states)
        {
            _sideQuests.Clear();
            foreach (var pair in states ?? Enumerable.Empty<KeyValuePair<string, int>>())
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0) _sideQuests[pair.Key] = Math.Min(pair.Value, SideQuestDone);
        }

        /// <summary>0 not started, 1 taken, 2 gate run done, 3 done.</summary>
        public int SideQuestStateOf(string id) => id != null && _sideQuests.TryGetValue(id, out var state) ? state : 0;

        /// <summary>The side quests this world has done, in id order.</summary>
        public IReadOnlyList<string> SideQuestsDone => _sideQuests.Where(p => p.Value == SideQuestDone).Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

        /// <summary>Every side quest the game has.</summary>
        public IReadOnlyList<SideQuestDefinition> SideQuestList => _config.SideQuests;

        public SideQuestDefinition SideQuestById(string id) => _config.SideQuests.FirstOrDefault(q => q.Id == id);

        /// <summary>Whether the quest can be taken now: not started, and its gate (if it names one to wait for) has been cleared.</summary>
        public bool IsSideQuestOffered(string id)
        {
            var quest = SideQuestById(id);
            if (quest == null || SideQuestStateOf(id) != 0) return false;
            return string.IsNullOrEmpty(quest.AfterGateId) || _clearedGates.Contains(quest.AfterGateId);
        }

        /// <summary>Whether <paramref name="id"/> stands where this quest can be taken or handed in: by its giver, or at the board for a board quest.</summary>
        public bool IsAtSideQuestGiver(PlayerId id, SideQuestDefinition quest)
        {
            if (_gate != null) return false;
            var at = FindPlayer(id).Position;
            var giver = SideQuestGiverPosition(quest);
            if (giver.HasValue && Flat(at - giver.Value).Length <= quest.GiverRadius) return true;
            return quest.OnBoard && IsNearBoard(id);
        }

        /// <summary>Where the quest's giver stands: the fixed place, or beside the village nearest the gate named (or beside the gate on a map with no villages); null for a board-only quest.</summary>
        public Vec3? SideQuestGiverPosition(SideQuestDefinition quest)
        {
            if (quest.GiverPosition.HasValue) return quest.GiverPosition;
            var site = string.IsNullOrEmpty(quest.GiverNearGateId) ? null : _config.Overworld?.SiteOf(quest.GiverNearGateId);
            if (site == null) return null;
            var village = SideQuestVillage(quest);
            if (village == null) return site.Entrance + new Vec3(6f, 0f, 0f); // a map with no villages: beside the gate itself
            // Helped, the person stands somewhere new: in the village's heart rather than at its edge (ticket 162).
            return SideQuestStateOf(quest.Id) == SideQuestDone ? village.Position + new Vec3(-3f, 0f, -3f) : village.Position + new Vec3(3f, 0f, 3f);
        }

        /// <summary>The village a quest helps: the place it names, else the village nearest the gate it is near; null with none.</summary>
        public PlaceSite SideQuestVillage(SideQuestDefinition quest)
        {
            var named = string.IsNullOrEmpty(quest.RewardPlaceId) ? null : PlaceById(quest.RewardPlaceId);
            if (named != null) return named;
            var site = string.IsNullOrEmpty(quest.GiverNearGateId) ? null : _config.Overworld?.SiteOf(quest.GiverNearGateId);
            if (site == null) return null;
            PlaceSite best = null;
            var bestDistance = float.MaxValue;
            foreach (var place in _config.Overworld.Places)
            {
                if (place == null || place.Kind != PlaceKind.Village) continue;
                var d = Flat(place.Position - site.Entrance).Length;
                if (d < bestDistance) { bestDistance = d; best = place; }
            }
            return best;
        }

        /// <summary>The player takes the quest, or hands in its errand. Refused (nothing happens) away from the giver or in a gate.</summary>
        private void TrySideQuest(Player player, string id, int tick)
        {
            var quest = SideQuestById(id);
            if (quest == null || !player.IsAlive || !IsAtSideQuestGiver(player.Id, quest)) return;
            var state = SideQuestStateOf(id);
            if (state == 0)
            {
                if (!IsSideQuestOffered(id)) return;
                _sideQuests[id] = SideQuestTaken;
                if (quest.HasGateRun && !IsGateFound(quest.GateId) && !_foundGates.Contains(quest.GateId)) { _foundGates.Add(quest.GateId); _events.Add(new GateFound(tick, quest.GateId, player.Id)); } // told where it is
                _events.Add(new SideQuestChanged(tick, id, SideQuestTaken));
                if (!quest.HasGateRun && !quest.HasErrand) FinishSideQuest(quest, new[] { player }, tick); // nothing asked: thanks is the whole of it
                return;
            }
            var errandOpen = quest.HasErrand && (state == SideQuestGateRunDone || (state == SideQuestTaken && !quest.HasGateRun));
            if (!errandOpen) return;
            if (!player.Materials.TryGetValue(quest.ErrandMaterialId, out var have) || have < quest.ErrandCount) return;
            if (have == quest.ErrandCount) player.Materials.Remove(quest.ErrandMaterialId); else player.Materials[quest.ErrandMaterialId] = have - quest.ErrandCount;
            FinishSideQuest(quest, new[] { player }, tick);
        }

        /// <summary>A gate was cleared: each side quest taken for it moves on, or is done. Whoever was in the party counts; it is the world's quest.</summary>
        private void NoteSideQuestsForClearedGate(string gateId, int tick)
        {
            foreach (var quest in _config.SideQuests)
            {
                if (quest.GateId != gateId || SideQuestStateOf(quest.Id) != SideQuestTaken) continue;
                if (quest.HasErrand)
                {
                    _sideQuests[quest.Id] = SideQuestGateRunDone;
                    _events.Add(new SideQuestChanged(tick, quest.Id, SideQuestGateRunDone));
                }
                else FinishSideQuest(quest, _players.Where(p => !p.Away).ToList(), tick);
            }
        }

        private void FinishSideQuest(SideQuestDefinition quest, IEnumerable<Player> party, int tick)
        {
            if (SideQuestStateOf(quest.Id) == SideQuestDone) return; // the reward once
            _sideQuests[quest.Id] = SideQuestDone;
            foreach (var player in party)
                if (quest.RewardGold > 0) player.Gold = (int)Math.Min(int.MaxValue, (long)player.Gold + quest.RewardGold);
            var village = quest.RewardTownPoints > 0 ? SideQuestVillage(quest) : null; // the village it helped grows (ticket 162)
            if (village != null) AddTownDevelopment(village.Id, quest.RewardTownPoints);
            _events.Add(new SideQuestChanged(tick, quest.Id, SideQuestDone));
        }

        /// <summary>A gate with a solo quest taken for it takes only the host: everyone else stays behind (away) until the party is home.</summary>
        private bool IsSoloRun(string gateId) =>
            _config.SideQuests.Any(q => q.Solo && q.GateId == gateId && SideQuestStateOf(q.Id) == SideQuestTaken);

        private void ValidateSideQuests()
        {
            var seen = new HashSet<string>();
            foreach (var quest in _config.SideQuests)
            {
                if (quest == null || string.IsNullOrEmpty(quest.Id)) throw new ArgumentException("A side quest has no id.", nameof(_config));
                if (!seen.Add(quest.Id)) throw new ArgumentException($"Two side quests are called '{quest.Id}'.", nameof(_config));
                if (!quest.HasGateRun && !quest.HasErrand) throw new ArgumentException($"Side quest '{quest.Id}' asks for nothing.", nameof(_config));
                if (quest.HasGateRun && !(_config.Gates ?? Array.Empty<GateDefinition>()).Any(g => g.Id == quest.GateId))
                    throw new ArgumentException($"Side quest '{quest.Id}' names gate '{quest.GateId}', which is not in the game.", nameof(_config));
                if (!string.IsNullOrEmpty(quest.AfterGateId) && !(_config.Gates ?? Array.Empty<GateDefinition>()).Any(g => g.Id == quest.AfterGateId))
                    throw new ArgumentException($"Side quest '{quest.Id}' waits for gate '{quest.AfterGateId}', which is not in the game.", nameof(_config));
                if (!quest.GiverPosition.HasValue && string.IsNullOrEmpty(quest.GiverNearGateId) && !quest.OnBoard) throw new ArgumentException($"Side quest '{quest.Id}' is asked by nobody: no giver and not on the board.", nameof(_config));
                if (quest.Solo && !quest.HasGateRun) throw new ArgumentException($"Side quest '{quest.Id}' is solo but has no gate run.", nameof(_config));
            }
        }
    }
}
