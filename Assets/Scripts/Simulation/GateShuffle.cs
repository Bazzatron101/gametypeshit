using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// How a shuffled gate builds its layout (ticket 78): the rooms it may draw from and the rules it follows. A gate with none is fixed, as a story
    /// gate is. Each run rolls a seed; the same seed gives the same layout on every machine.
    /// </summary>
    public sealed class ShuffleDefinition
    {
        /// <summary>The first room, where the party arrives. It keeps its own checkpoint if it has one.</summary>
        public RoomDefinition Entrance { get; set; }

        /// <summary>The last room of the way through, with the boss: always at the end of a branch of its own, never between rooms.</summary>
        public RoomDefinition Boss { get; set; }

        /// <summary>The rooms the middle of the way and the side rooms are drawn from, each as many times as the roll likes.</summary>
        public List<RoomDefinition> Pool { get; } = new List<RoomDefinition>();

        /// <summary>How many rooms in all, the entrance, the boss and the side rooms included.</summary>
        public int MinRooms { get; set; } = 4;
        public int MaxRooms { get; set; } = 6;

        /// <summary>How many side rooms (dead ends off the way through) at most.</summary>
        public int MaxBranches { get; set; } = 1;

        /// <summary>Every this many rooms along the way through, between the entrance and the boss, there is a checkpoint.</summary>
        public int CheckpointEvery { get; set; } = 3;
    }

    /// <summary>Rolls a shuffled gate's layout from a seed (ticket 78): whole numbers and a fixed hash, so every machine builds the same gate.</summary>
    public static class GateShuffler
    {
        private const int Attempts = 60;

        private sealed class Rng
        {
            private uint _state;
            public Rng(uint seed) => _state = seed;

            public int Next(int count)
            {
                _state = Hash(_state, 0x9E3779B9u);
                return count <= 1 ? 0 : (int)(_state % (uint)count);
            }
        }

        internal static uint Hash(uint a, uint b)
        {
            var h = 2166136261u;
            h ^= a; h *= 16777619u;
            h ^= b; h *= 16777619u;
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return h;
        }

        /// <summary>
        /// The gate laid out for <paramref name="seed"/>: the template's rewards, rank and the rest with a rolled set of rooms and doorways. A layout
        /// that fails the content check (rooms that overlap, a doorway onto bare wall, a boss not at an end) is thrown away and the roll goes on to the
        /// next try, so every layout returned passes it. The template itself when it has no shuffle.
        /// </summary>
        public static GateDefinition Roll(GateDefinition template, uint seed)
        {
            var rules = template.Shuffle;
            if (rules == null) return template;
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                var rolled = TryRoll(template, rules, new Rng(Hash(seed, (uint)attempt + 1u)));
                if (rolled != null && GateCheck.Problems(rolled).Count == 0) return rolled;
            }
            throw new InvalidOperationException($"Gate '{template.Id}': no layout that passes the content check came from seed {seed} in {Attempts} tries; give its pieces room to join.");
        }

        private static GateDefinition TryRoll(GateDefinition template, ShuffleDefinition rules, Rng rng)
        {
            if (rules.Entrance == null || rules.Boss == null || rules.Pool.Count == 0) return null;
            var total = rules.MinRooms + rng.Next(Math.Max(1, rules.MaxRooms - rules.MinRooms + 1));
            var branches = Math.Min(Math.Max(0, rules.MaxBranches), rng.Next(Math.Max(1, rules.MaxBranches) + 1));
            var mainLength = Math.Max(3, total - branches);

            var rooms = new List<RoomDefinition> { Copy(rules.Entrance) };
            var last = -1;
            for (var i = 1; i < mainLength - 1; i++)
            {
                var pick = rng.Next(rules.Pool.Count);
                if (pick == last && rules.Pool.Count > 1) pick = (pick + 1) % rules.Pool.Count; // no room twice in a row
                last = pick;
                rooms.Add(Copy(rules.Pool[pick]));
            }
            rooms.Add(Copy(rules.Boss));

            var doorways = new List<DoorwayDefinition>();
            var previous = RoomSide.North;
            for (var i = 0; i < mainLength - 1; i++)
            {
                var side = RoomSide.North;
                var turn = rng.Next(5); // mostly on, sometimes round a corner
                if (i > 0 && turn == 3 && previous != RoomSide.West) side = RoomSide.East;
                else if (i > 0 && turn == 4 && previous != RoomSide.East) side = RoomSide.West;
                doorways.Add(new DoorwayDefinition { From = i, Side = side, To = i + 1, Shift = 0f });
                previous = side;
            }

            for (var b = 0; b < branches && mainLength > 2; b++)
            {
                var from = 1 + rng.Next(mainLength - 2);
                var room = Copy(rules.Pool[rng.Next(rules.Pool.Count)]);
                room.IsSideRoom = true;
                rooms.Add(room);
                var side = (RoomSide)(rng.Next(2) == 0 ? (int)RoomSide.East : (int)RoomSide.West);
                doorways.Add(new DoorwayDefinition { From = from, Side = side, To = rooms.Count - 1, Shift = 0f });
            }

            for (var i = 0; i < rooms.Count; i++) rooms[i].Label = $"room {i + 1}";
            if (rules.CheckpointEvery > 0)
                for (var i = rules.CheckpointEvery; i < mainLength - 1; i += rules.CheckpointEvery) rooms[i].HasCheckpoint = true;
            if (!rooms.Any(r => r.HasCheckpoint)) rooms[0].HasCheckpoint = true; // somewhere to come back to
            return template.WithLayout(rooms, doorways);
        }

        /// <summary>A copy of a room the roll can set a label, side flag and checkpoint on without touching the pool's own.</summary>
        internal static RoomDefinition Copy(RoomDefinition src)
        {
            var room = new RoomDefinition
            {
                Width = src.Width, Length = src.Length, Turned = src.Turned, IsSideRoom = src.IsSideRoom, Label = src.Label, HasCheckpoint = src.HasCheckpoint,
                CheckpointOffset = src.CheckpointOffset, Shape = src.Shape,
            };
            room.Veins.AddRange(src.Veins);
            room.Spawns.AddRange(src.Spawns);
            room.Parts.AddRange(src.Parts);
            room.Features.AddRange(src.Features);
            return room;
        }
    }

    public sealed partial class GateDefinition
    {
        /// <summary>How this gate is shuffled (ticket 78); null for a fixed gate (a story gate). A shuffled gate's own rooms are a sample layout for the board and the checks.</summary>
        public ShuffleDefinition Shuffle { get; set; }

        /// <summary>This gate with a layout rolled from <paramref name="seed"/>; this gate itself when it is fixed.</summary>
        public GateDefinition Rolled(uint seed) => GateShuffler.Roll(this, seed);

        /// <summary>This gate's rank, rewards, elites and the rest with another set of rooms and doorways, and no shuffle of its own (a rolled run does not roll again).</summary>
        internal GateDefinition WithLayout(List<RoomDefinition> rooms, List<DoorwayDefinition> doorways)
        {
            var clone = new GateDefinition
            {
                Id = Id, Name = Name, Rank = Rank, RankUpQuest = RankUpQuest, ThemeId = ThemeId, MoodId = MoodId, Level = Level, SoloRevives = SoloRevives, CheckpointRadius = CheckpointRadius,
                WipeDelaySeconds = WipeDelaySeconds, Raid = Raid, EliteChancePercent = EliteChancePercent, MaxElites = MaxElites,
                StairsRoom = StairsRoom, StairsOffset = StairsOffset, StairsRadius = StairsRadius, RewardPetId = RewardPetId,
            };
            clone.Rooms.AddRange(rooms);
            clone.Doorways.AddRange(doorways);
            foreach (var pair in ClassScrollIds) clone.ClassScrollIds[pair.Key] = pair.Value;
            clone.RewardPool.AddRange(RewardPool);
            clone.Elites.AddRange(Elites);
            return clone;
        }
    }
}
