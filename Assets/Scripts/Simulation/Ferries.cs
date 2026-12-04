using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A ferry between the main island and an island group (ticket 125, ADR 0036): two ends, a port and a harbour, a few metres of dock each. The party
    /// crosses together: each hunter at an end presses the action to board, and when every hunter in the party who is out in the overworld is waiting at
    /// that end, all are carried across and put down round the other end. It sails both ways. It does not sail until its region is open.
    /// </summary>
    public sealed class FerryDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }

        /// <summary>The main island's end (the port), and the island's end (the harbour): where the dock is.</summary>
        public Vec3 Port { get; set; }
        public Vec3 Harbour { get; set; }

        /// <summary>The names of the two ends, for the screen.</summary>
        public string PortName { get; set; }
        public string HarbourName { get; set; }

        /// <summary>How close counts as being at an end.</summary>
        public float Radius { get; set; } = 6f;

        /// <summary>The region that must be open (rank and story, ticket 38) before it sails; null: always.</summary>
        public string OpenRegionId { get; set; }
    }

    public sealed partial class SimulationWorld
    {
        private const float FerryLandingRadius = 3f;

        // Who is waiting to sail, and at which route: a ready check (host's world; snapshots carry it so every screen shows who is waiting).
        private readonly SortedDictionary<int, string> _ferryWaiting = new SortedDictionary<int, string>();

        /// <summary>Every ferry the game has.</summary>
        public IReadOnlyList<FerryDefinition> Ferries => _config.Ferries;

        public FerryDefinition FerryById(string id) => _config.Ferries.FirstOrDefault(f => f.Id == id);

        /// <summary>Whether the ferry is sailing in this world: its region is open.</summary>
        public bool IsFerryOpen(FerryDefinition ferry) => IsRegionOpen(ferry.OpenRegionId);

        /// <summary>Which end of the ferry the hunter stands at: 1 the port, 2 the harbour, 0 neither (or not in the overworld).</summary>
        public int FerryEndAt(PlayerId id, FerryDefinition ferry)
        {
            if (!InOverworld) return 0;
            var at = FindPlayer(id).Position;
            if (Flat(at - ferry.Port).Length <= ferry.Radius) return 1;
            if (Flat(at - ferry.Harbour).Length <= ferry.Radius) return 2;
            return 0;
        }

        /// <summary>The ferry this hunter has marked ready to sail on, or null.</summary>
        public string FerryWaitingFor(PlayerId id) => _ferryWaiting.TryGetValue(id.Value, out var route) ? route : null;

        /// <summary>Who is waiting at the ends of a ferry, and how many hunters out in the overworld are in the party (for the screen).</summary>
        public (int waiting, int party) FerryCounts(string ferryId) =>
            (_ferryWaiting.Count(p => p.Value == ferryId), _players.Count(p => !p.Away && p.IsAlive));

        /// <summary>A hunter marks themself ready to sail, or takes it back. Refused away from an end, before the ferry opens, or inside a gate.</summary>
        private void TryBoardFerry(Player player, string ferryId)
        {
            var ferry = FerryById(ferryId);
            if (ferry == null || !player.IsAlive || FerryEndAt(player.Id, ferry) == 0 || !IsFerryOpen(ferry)) return;
            if (_ferryWaiting.TryGetValue(player.Id.Value, out var already) && already == ferryId) _ferryWaiting.Remove(player.Id.Value); // press again: stay ashore
            else _ferryWaiting[player.Id.Value] = ferryId;
        }

        /// <summary>
        /// Each tick: a hunter who walked off the dock is no longer waiting, and a ferry whose every present hunter is waiting at the same end sails,
        /// putting the party down round the far end together. Horses cross with their riders (a rider stays mounted).
        /// </summary>
        private void UpdateFerries(int tick)
        {
            if (_config.Ferries.Count == 0) return;
            foreach (var player in _players)
            {
                if (!_ferryWaiting.TryGetValue(player.Id.Value, out var route)) continue;
                var ferry = FerryById(route);
                if (ferry == null || player.Away || !player.IsAlive || FerryEndAt(player.Id, ferry) == 0 || !InOverworld) _ferryWaiting.Remove(player.Id.Value);
            }
            foreach (var ferry in _config.Ferries)
            {
                var present = _players.Where(p => !p.Away && p.IsAlive).ToList();
                if (present.Count == 0 || !IsFerryOpen(ferry)) continue;
                if (!present.All(p => FerryWaitingFor(p.Id) == ferry.Id)) continue;
                var end = FerryEndAt(present[0].Id, ferry);
                if (end == 0 || present.Any(p => FerryEndAt(p.Id, ferry) != end)) continue; // all at the same end
                var to = end == 1 ? ferry.Harbour : ferry.Port;
                foreach (var p in present)
                {
                    var angle = p.Id.Value * GoldenAngleRadians;
                    var place = to + new Vec3(MathF.Cos(angle) * FerryLandingRadius, 0f, MathF.Sin(angle) * FerryLandingRadius);
                    p.Position = OnGround(Ground.IsWalkable(place) ? place : to);
                    _ferryWaiting.Remove(p.Id.Value);
                }
                _events.Add(new FerryCrossed(tick, ferry.Id, end == 1));
            }
        }

        private void ValidateFerries()
        {
            var seen = new HashSet<string>();
            foreach (var ferry in _config.Ferries)
            {
                if (ferry == null || string.IsNullOrEmpty(ferry.Id)) throw new ArgumentException("A ferry has no id.", nameof(_config));
                if (!seen.Add(ferry.Id)) throw new ArgumentException($"Two ferries are called '{ferry.Id}'.", nameof(_config));
                if (!(ferry.Radius > 0f)) throw new ArgumentException($"Ferry '{ferry.Id}' has no dock size.", nameof(_config));
                if (Flat(ferry.Port - ferry.Harbour).Length <= ferry.Radius * 2f) throw new ArgumentException($"Ferry '{ferry.Id}' has its two ends on top of each other.", nameof(_config));
            }
        }
    }
}
