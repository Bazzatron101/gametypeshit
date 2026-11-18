using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>An enemy's place in a room: which enemy, and where from the room's centre.</summary>
    public readonly struct RoomSpawn
    {
        public readonly EnemyDefinition Enemy;
        public readonly Vec3 OffsetFromCentre;

        public RoomSpawn(EnemyDefinition enemy, Vec3 offsetFromCentre)
        {
            Enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            OffsetFromCentre = offsetFromCentre;
        }
    }

    /// <summary>
    /// One room of a gate: a rectangular floor, the enemies that appear when the party reaches it,
    /// and optionally a checkpoint. Its doorways are the gate's (<see cref="GateDefinition.Doorways"/>).
    /// </summary>
    public sealed class RoomDefinition
    {
        /// <summary>Across the gate's direction of travel (along X, unless <see cref="Turned"/>), in metres.</summary>
        public float Width { get; set; } = 10f;

        /// <summary>Along the gate's direction of travel (along Z, unless <see cref="Turned"/>), in metres.</summary>
        public float Length { get; set; } = 10f;

        /// <summary>
        /// A quarter turn clockwise seen from above (ticket 73): the room lies with its length along X, and its
        /// spawns, checkpoint and places turn with it. For a corridor that runs east-west.
        /// </summary>
        public bool Turned { get; set; }

        /// <summary>A side room (ticket 73): it need not be cleared for a gate without a boss to be cleared.</summary>
        public bool IsSideRoom { get; set; }

        /// <summary>What the content check calls this room (its label in the gate); null for "room N".</summary>
        public string Label { get; set; }

        /// <summary>Its floor's size across X, then along Z, once turned.</summary>
        public (float x, float z) Footprint => Turned ? (Length, Width) : (Width, Length);

        public List<RoomSpawn> Spawns { get; } = new List<RoomSpawn>();

        public bool HasCheckpoint { get; set; }

        /// <summary>Where the checkpoint stands, from the room's centre.</summary>
        public Vec3 CheckpointOffset { get; set; }
    }

    /// <summary>The four sides of a room, seen from above: north is +Z, east is +X.</summary>
    public enum RoomSide : byte
    {
        North,
        East,
        South,
        West,
    }

    /// <summary>
    /// A way between two rooms of a gate (ticket 73): through a side of <see cref="From"/> into <see cref="To"/>.
    /// It goes both ways; each is listed once.
    /// </summary>
    public sealed class DoorwayDefinition
    {
        /// <summary>The room it is listed on, by its number in the gate.</summary>
        public int From { get; set; }

        /// <summary>Which side of <see cref="From"/> it is in.</summary>
        public RoomSide Side { get; set; }

        /// <summary>The room it leads to, by its number in the gate (-1: one the gate does not have).</summary>
        public int To { get; set; }

        /// <summary>
        /// How far <see cref="To"/>'s centre sits from <see cref="From"/>'s along that side, in metres: + is east (on
        /// a north or south side) or north (on an east or west side). 0 lines their centres up.
        /// </summary>
        public float Shift { get; set; }

        /// <summary>How wide the way through is, in metres (at most the shorter of the two walls).</summary>
        public float Width { get; set; } = GateLayout.DefaultDoorwayWidth;
    }

    /// <summary>
    /// A gate: the way into a dungeon, as rooms from the kit, entrance first. With no doorways, rooms run
    /// end to end along +Z from the entrance, each centred on the same line, so a narrower room between two
    /// wide ones reads as a corridor (ADR 0006). With doorways, a layout step places them on a grid and they
    /// can turn, branch and loop (ticket 73). The way onward is never locked.
    /// </summary>
    public sealed class GateDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<RoomDefinition> Rooms { get; } = new List<RoomDefinition>();

        /// <summary>How the rooms join (ticket 73). Empty for the straight line of ADR 0006.</summary>
        public List<DoorwayDefinition> Doorways { get; } = new List<DoorwayDefinition>();

        /// <summary>
        /// The guild rank this gate is licensed at (ticket 25): the board offers it once the host's world has
        /// that rank. Null for a gate licensed at any rank. A gate above the world's rank can still be walked into (ADR 0015).
        /// </summary>
        public string Rank { get; set; }

        /// <summary>Solo: how many times a fallen player may revive at the latest checkpoint before the gate starts again.</summary>
        public int SoloRevives { get; set; } = 3;

        /// <summary>How close a living player must come to a checkpoint to reach it.</summary>
        public float CheckpointRadius { get; set; } = 2f;

        /// <summary>Co-op: how long after the whole party is down before everyone returns at the latest checkpoint.</summary>
        public float WipeDelaySeconds { get; set; } = 3f;

        /// <summary>Set for a raid gate (ticket 29): its boss fight has crystals, a shield and a final phase. Null for a normal gate.</summary>
        public RaidDefinition Raid { get; set; }

        /// <summary>The clear reward: each player present draws one they do not have yet (spec: a fixed pool, random draw, no repeats until it is all owned).</summary>
        public List<LootDefinition> RewardPool { get; } = new List<LootDefinition>();

        /// <summary>
        /// The elites that may turn up here (ticket 68). When a room fills, each ordinary spawn of an enemy one of these
        /// is based on has <see cref="EliteChancePercent"/> chance of being that elite instead, until
        /// <see cref="MaxElites"/> have appeared in the attempt. Each must be in the game's elite list.
        /// </summary>
        public List<EliteDefinition> Elites { get; } = new List<EliteDefinition>();

        /// <summary>The chance, 0 to 100, that a spawn with an elite version here is the elite.</summary>
        public int EliteChancePercent { get; set; }

        /// <summary>How many elites can appear in one attempt at the gate (rooms that start over give theirs back).</summary>
        public int MaxElites { get; set; } = 1;

        /// <summary>True when some room holds a boss: then defeating the bosses is what clears the gate.</summary>
        public bool HasBoss
        {
            get
            {
                foreach (var room in Rooms)
                foreach (var spawn in room.Spawns)
                    if (spawn.Enemy.Boss != null) return true;
                return false;
            }
        }
    }

    public enum RoomState : byte
    {
        /// <summary>Nobody has been in yet (or a wipe reset it): its enemies are not in the world.</summary>
        NotEntered,

        /// <summary>The party has reached it and its enemies are out.</summary>
        Entered,

        /// <summary>All its enemies are defeated (or it never had any).</summary>
        Cleared,
    }

    /// <summary>A room's floor in the world.</summary>
    public readonly struct RoomRect
    {
        public readonly float MinX, MaxX, MinZ, MaxZ;

        public RoomRect(float minX, float maxX, float minZ, float maxZ)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }

        public Vec3 Centre => new Vec3((MinX + MaxX) / 2f, 0f, (MinZ + MaxZ) / 2f);

        public bool Contains(Vec3 p) => p.X >= MinX && p.X <= MaxX && p.Z >= MinZ && p.Z <= MaxZ;

        /// <summary>The point of this floor nearest to <paramref name="p"/> (<paramref name="p"/> itself when inside).</summary>
        public Vec3 Nearest(Vec3 p) => new Vec3(Math.Min(Math.Max(p.X, MinX), MaxX), p.Y, Math.Min(Math.Max(p.Z, MinZ), MaxZ));
    }

    /// <summary>A checkpoint's place in the world, and the room it stands in.</summary>
    public readonly struct CheckpointPlace
    {
        public readonly int Room;
        public readonly Vec3 Position;

        public CheckpointPlace(int room, Vec3 position)
        {
            Room = room;
            Position = position;
        }
    }

    /// <summary>
    /// A running gate as presentation and tests see it: which rooms are entered or cleared, which
    /// checkpoints are activated, and each player's revives. A live view of the world's gate.
    /// </summary>
    public sealed class GateState
    {
        private readonly SimulationWorld _world;

        internal GateState(SimulationWorld world, GateDefinition definition, GateLayout layout)
        {
            _world = world;
            Definition = definition;
            Layout = layout;
        }

        public GateDefinition Definition { get; }
        public GateLayout Layout { get; }

        public RoomState RoomState(int room) => _world.GateRoomState(room);

        public bool IsCheckpointActivated(int checkpoint) => _world.GateCheckpointActivated(checkpoint);

        /// <summary>The furthest checkpoint reached, or -1 when only the entrance has been.</summary>
        public int LatestCheckpoint => _world.GateLatestCheckpoint();

        /// <summary>Where the latest checkpoint is; the entrance when none has been reached.</summary>
        public Vec3 LatestCheckpointPosition => LatestCheckpoint >= 0 ? Layout.Checkpoints[LatestCheckpoint].Position : Layout.Entrance;

        /// <summary>
        /// The gate is done: its boss is defeated, or, in a gate without a boss, every room is
        /// cleared. Stays true for the rest of the attempt.
        /// </summary>
        public bool IsCleared => _world.GateIsCleared();

        /// <summary>True when the gate ends in a boss (see <see cref="GateDefinition.HasBoss"/>).</summary>
        public bool HasBoss => Definition.HasBoss;

        /// <summary>1 for the first attempt; one more each time the gate starts again from the entrance.</summary>
        public int Attempt => _world.GateAttempt();

        /// <summary>Solo revives the player has left this attempt. Kept per player, whoever comes and goes.</summary>
        public int RevivesLeft(PlayerId player) => _world.GateRevivesLeft(player);

        /// <summary>The party-size tier for the players present now: what the next enemies to spawn are scaled for.</summary>
        public PartyTierKind PartyTier => _world.GatePartyTier();

        /// <summary>True while exactly one player is present: the solo death rule applies.</summary>
        public bool IsSolo => _world.GateIsSolo();

        /// <summary>Co-op: seconds until a party that is all down returns at the latest checkpoint; null when no wipe is pending.</summary>
        public float? SecondsUntilWipe => _world.GateSecondsUntilWipe();

        /// <summary>After the clear, in a game with a hub: where the return portal stands. Null before the clear.</summary>
        public Vec3? ReturnPortal => _world.Hub != null && IsCleared ? _world.GatePortalPosition() : (Vec3?)null;

        /// <summary>After the clear, in a game with a hub: seconds until the party is brought home. Null otherwise.</summary>
        public float? SecondsUntilReturn => _world.GateSecondsUntilReturn();

        /// <summary>The raid's phases (ticket 29); null when this gate is not a raid.</summary>
        public RaidState Raid => _world.GateRaid();

        /// <summary>Where a player joining or rejoining the run appears: at the latest checkpoint (ADR 0003), a step to one side.</summary>
        public Vec3 JoinPosition(PlayerId player) => _world.GateStandingPlace(LatestCheckpointPosition, player);
    }
}
