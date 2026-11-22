using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Rank promotions (ticket 25). Ranks are guild licences tied to level bands (spec story 5, 9). The world
    /// has a rank of its own, the host's world's: when the world's owner (the host's character) reaches the next
    /// band, the world is promoted. That opens the rank's regions and lets its promotion scene play once the
    /// party is home. Guests' levels never promote the host's world (spec story 71), but every character's own
    /// rank is its level's band, and the rank that brings the first mount brings it to anyone who reaches it.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private int _worldRank;
        private PlayerId? _worldOwner;

        /// <summary>The host's world's rank, as an index into the progression's ranks: 0 for a new world.</summary>
        public int WorldRankIndex => _worldRank;

        /// <summary>The host's world's rank's id ("E", "D", ...), or null with no ranks configured.</summary>
        public string WorldRank => RankIdAt(_worldRank);

        /// <summary>The player whose level promotes this world: the host's own. None in a world without a host (the arena).</summary>
        public PlayerId? WorldOwner => _worldOwner;

        /// <summary>Host only: whose level promotes this world (the host's own player).</summary>
        public void SetWorldOwner(PlayerId? owner) => _worldOwner = owner;

        /// <summary>
        /// Host only: the rank the host's world has reached (from its save). Unknown or missing ranks leave it at the first.
        /// Regions it opened are restored with the world's open regions, not here.
        /// </summary>
        public void SetWorldRank(string rankId) => _worldRank = System.Math.Max(0, _config.Progression.RankIndexOf(rankId));

        /// <summary>
        /// The rank <paramref name="id"/>'s character holds (ticket 109): a character has no rank of its own, it uses the
        /// rank of the world it is in, the host's. In a world with no host (the arena, tests) there is no world rank to
        /// borrow, so it is the character's level's band, as before.
        /// </summary>
        public string RankOf(PlayerId id) => RankIdAt(CharacterRankIndex(FindPlayer(id)));

        private int CharacterRankIndex(Player player) =>
            _worldOwner.HasValue ? _worldRank : _config.Progression.RankIndexAt(player.Level);

        private string RankIdAt(int index)
        {
            var ranks = _config.Progression.Ranks;
            return ranks != null && index >= 0 && index < ranks.Length ? ranks[index]?.Id : null;
        }

        /// <summary>Whether the host's world has reached <paramref name="rankId"/>. A rank that is not configured counts as reached.</summary>
        public bool HasReachedRank(string rankId)
        {
            var index = _config.Progression.RankIndexOf(rankId);
            return index < 0 || _worldRank >= index;
        }

        /// <summary>The rank a gate's rank-up quest promotes to, or -1 when it has no quest or no rank above.</summary>
        private int QuestTargetRank(GateDefinition gate)
        {
            if (gate?.RankUpQuest == null || gate.Rank == null) return -1;
            var from = _config.Progression.RankIndexOf(gate.Rank);
            var ranks = _config.Progression.Ranks;
            return from >= 0 && ranks != null && from + 1 < ranks.Length ? from + 1 : -1;
        }

        /// <summary>
        /// Whether the gate's rank-up quest (ticket 109) is on offer: the gate carries one, and the host's world is still at the
        /// rank it promotes from. Early clears never lose it: it stays on offer until the world is promoted.
        /// </summary>
        public bool IsRankUpQuestOffered(string gateId)
        {
            var gate = _config.Gates.FirstOrDefault(g => g.Id == gateId);
            var target = QuestTargetRank(gate);
            return target >= 0 && _worldOwner.HasValue && _worldRank == target - 1;
        }

        /// <summary>
        /// A gate was just cleared: if the party took its rank-up quest, the host is here and the world is at the rank the quest
        /// promotes from, the world is promoted straight away. A guest's clear alone never promotes the host's world.
        /// </summary>
        private void PromoteByQuest(int tick)
        {
            if (!_gate.TakingQuest || !_worldOwner.HasValue) return;
            if (!_playersById.TryGetValue(_worldOwner.Value, out var owner) || owner.Away) return;
            var target = QuestTargetRank(_gate.Definition);
            if (target < 0 || _worldRank != target - 1) return;
            _worldRank = target;
            var rank = _config.Progression.Ranks[target];
            foreach (var region in rank?.OpensRegions ?? System.Array.Empty<string>())
                if (region != null && !_openRegions.Contains(region)) _openRegions.Add(region);
            _events.Add(new RankPromoted(tick, rank?.Id, owner.Id));
        }

        /// <summary>Each tick: everyone in a world that has reached the rank that grants a mount has one (a mount comes with the world's rank).</summary>
        private void UpdateRanks(int tick)
        {
            var progression = _config.Progression;
            var ranks = progression.Ranks;
            if (ranks == null || ranks.Length == 0 || !_worldOwner.HasValue) return;

            var mountRank = FirstMountRank(ranks);
            if (mountRank < 0 || _worldRank < mountRank) return;
            foreach (var player in _players)
            {
                if (player.HasMount) continue;
                player.HasMount = true;
                _events.Add(new MountGranted(tick, player.Id));
            }
        }

        private static int FirstMountRank(RankDefinition[] ranks)
        {
            for (var i = 0; i < ranks.Length; i++)
                if (ranks[i] != null && ranks[i].GrantsMount) return i;
            return -1;
        }
    }
}
