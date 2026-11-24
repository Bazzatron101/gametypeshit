using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A scroll fusion (ticket 132): two particular scrolls and a dungeon material, fused at a scribe into a scroll for a new,
    /// stronger skill. The pair is hidden from the player until they find it by trying. The result scroll has its own lock.
    /// </summary>
    public sealed class FusionDefinition
    {
        public string Id { get; set; } = "";
        public string ScrollAId { get; set; } = "";
        public string ScrollBId { get; set; } = "";

        /// <summary>The material used up in the fusion, a dungeon material.</summary>
        public string CatalystId { get; set; } = "";

        public string ResultScrollId { get; set; } = "";

        /// <summary>Whether this is the fusion of exactly these two scrolls (either order) with this catalyst.</summary>
        public bool Matches(string scrollA, string scrollB, string catalyst) =>
            catalyst == CatalystId && ((scrollA == ScrollAId && scrollB == ScrollBId) || (scrollA == ScrollBId && scrollB == ScrollAId));
    }

    /// <summary>A scribe in a town, who fuses scrolls (ticket 132).</summary>
    public sealed class ScribeDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public Vec3 Position { get; set; }

        /// <summary>How close a player stands to use it.</summary>
        public float Radius { get; set; } = 2.5f;
    }

    /// <summary>A player tried a fusion at a scribe (ticket 132). <see cref="ResultScrollId"/> is the new scroll on success, else null (the catalyst was lost).</summary>
    public sealed class FusionAttempted : SimulationEvent
    {
        public PlayerId Player { get; }
        public string ResultScrollId { get; }
        public bool Success => ResultScrollId != null;

        public FusionAttempted(int tick, PlayerId player, string resultScrollId) : base(tick)
        {
            Player = player;
            ResultScrollId = resultScrollId;
        }
    }

    public sealed partial class SimulationWorld
    {
        /// <summary>The command text for a fusion: <c>fuse:scrollA:scrollB:catalyst</c>.</summary>
        public static string FuseCommand(string scrollA, string scrollB, string catalyst) => "fuse:" + scrollA + ":" + scrollB + ":" + catalyst;

        /// <summary>Every fusion in the game.</summary>
        public IReadOnlyList<FusionDefinition> Fusions => _config.Fusions ?? Array.Empty<FusionDefinition>();

        /// <summary>Every scribe in the world.</summary>
        public IReadOnlyList<ScribeDefinition> Scribes => _config.Scribes ?? Array.Empty<ScribeDefinition>();

        /// <summary>A fusion by id, or null.</summary>
        public FusionDefinition FusionById(string id) => Fusions.FirstOrDefault(f => f.Id == id);

        /// <summary>The scribe this player stands at, or null. Never inside a gate.</summary>
        public ScribeDefinition ScribeInReach(PlayerId id)
        {
            if (_gate != null) return null;
            var at = FindPlayer(id).Position;
            foreach (var scribe in Scribes)
                if (Flat(at - scribe.Position).Length <= scribe.Radius) return scribe;
            return null;
        }

        private void ValidateFusions()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new HashSet<string>(StringComparer.Ordinal);
            var pairs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var fusion in Fusions)
            {
                if (fusion == null || string.IsNullOrWhiteSpace(fusion.Id)) throw new ArgumentException("A fusion has no Id.", nameof(_config));
                void Require(bool ok, string problem)
                {
                    if (!ok) throw new ArgumentException($"Fusion '{fusion.Id}': {problem}", nameof(_config));
                }
                Require(ids.Add(fusion.Id), "is defined twice.");
                Require(ScrollById(fusion.ScrollAId) != null, $"scroll '{fusion.ScrollAId}' is not in the game's scrolls.");
                Require(ScrollById(fusion.ScrollBId) != null, $"scroll '{fusion.ScrollBId}' is not in the game's scrolls.");
                Require(ScrollById(fusion.ResultScrollId) != null, $"result scroll '{fusion.ResultScrollId}' is not in the game's scrolls.");
                Require(MaterialById(fusion.CatalystId) != null, $"catalyst '{fusion.CatalystId}' is not a material.");
                Require(results.Add(fusion.ResultScrollId), "makes a scroll another fusion makes.");
                var pair = string.CompareOrdinal(fusion.ScrollAId, fusion.ScrollBId) <= 0 ? fusion.ScrollAId + "|" + fusion.ScrollBId : fusion.ScrollBId + "|" + fusion.ScrollAId;
                Require(pairs.Add(pair + "|" + fusion.CatalystId), "has the same two scrolls and catalyst as another fusion.");
            }
            var scribeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var scribe in Scribes)
            {
                if (scribe == null || string.IsNullOrWhiteSpace(scribe.Id)) throw new ArgumentException("A scribe has no Id.", nameof(_config));
                if (!scribeIds.Add(scribe.Id)) throw new ArgumentException($"Scribe '{scribe.Id}' is defined twice.", nameof(_config));
                if (!(scribe.Radius > 0f)) throw new ArgumentException($"Scribe '{scribe.Id}': Radius must be positive.", nameof(_config));
            }
        }

        /// <summary>
        /// A fuse command. At a scribe, out of a gate, with both scrolls in hand (two copies if they are the same) and a catalyst. A listed pair with its
        /// catalyst uses all three, gives the result scroll and is recorded as found. Anything else loses the catalyst and keeps the scrolls.
        /// </summary>
        private bool TryFuseCommand(Player player, string text, int tick)
        {
            if (!text.StartsWith("fuse:", StringComparison.Ordinal)) return false;
            var parts = text.Substring(5).Split(':');
            if (parts.Length != 3 || !player.IsAlive || ScribeInReach(player.Id) == null) return true;
            var (a, b, catalyst) = (parts[0], parts[1], parts[2]);
            if (MaterialById(catalyst) == null || !player.Materials.TryGetValue(catalyst, out var have) || have <= 0) return true;
            var scrollA = player.Scrolls.FirstOrDefault(s => s.Id == a);
            if (scrollA == null) return true;
            var copy = player.Scrolls.ToList();
            copy.Remove(scrollA);
            var scrollB = copy.FirstOrDefault(s => s.Id == b);
            if (scrollB == null) return true;

            player.Materials[catalyst] = have - 1; // spent either way
            if (have - 1 <= 0) player.Materials.Remove(catalyst);
            var fusion = Fusions.FirstOrDefault(f => f.Matches(a, b, catalyst));
            if (fusion == null)
            {
                _events.Add(new FusionAttempted(tick, player.Id, null));
                return true;
            }
            player.Scrolls.Remove(scrollA);
            player.Scrolls.Remove(scrollB);
            player.Scrolls.Add(ScrollById(fusion.ResultScrollId));
            if (!player.FoundFusions.Contains(fusion.Id)) player.FoundFusions.Add(fusion.Id);
            _events.Add(new FusionAttempted(tick, player.Id, fusion.ResultScrollId));
            return true;
        }
    }
}
