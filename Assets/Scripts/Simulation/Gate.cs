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

        /// <summary>Ore veins in this room (ticket 129), from the room's centre: press E to mine 2 to 4 ore of the gate's rank, once per game day per hunter.</summary>
        public List<Vec3> Veins { get; } = new List<Vec3>();

        /// <summary>The shape of the floor inside the box (ticket 75): the whole box, a circle, or the union of <see cref="Parts"/>.</summary>
        public RoomShape Shape { get; set; }

        /// <summary>For <see cref="RoomShape.Parts"/>: the rectangles that make the floor (an L, alcoves, a T), from the centre.</summary>
        public List<RoomPart> Parts { get; } = new List<RoomPart>();

        /// <summary>Cover, traps, chests, ledges and stairs in this room (ticket 76), each from the room's centre.</summary>
        public List<RoomFeature> Features { get; } = new List<RoomFeature>();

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
    /// <summary>What taking a gate's rank-up quest changes (ticket 109): a scene on entering and a harder boss.</summary>
    public sealed class RankUpQuestDefinition
    {
        /// <summary>The boss's health while the quest is taken, as a percentage of its normal health (each gate ticket sets its own change).</summary>
        public int BossHealthPercent { get; set; } = 100;

        /// <summary>The boss's damage while the quest is taken, as a percentage.</summary>
        public int BossDamagePercent { get; set; } = 100;

        /// <summary>While the quest is taken, the boss enrages at this percentage of its health instead of its usual one (0: unchanged). An earlier enrage is the quest's harder boss until its move set is designed.</summary>
        public int BossEnrageAtHealthPercent { get; set; }
    }

    public sealed partial class GateDefinition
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

        /// <summary>
        /// The rank-up quest this gate carries (ticket 109), or null. Clearing the gate through it promotes the host's world
        /// from this gate's <see cref="Rank"/> to the next. Only offered while the world is at this gate's rank.
        /// </summary>
        public RankUpQuestDefinition RankUpQuest { get; set; }

        /// <summary>
        /// The quest reward (ticket 115): class id to scroll id. Each hunter who clears the gate for the first time gets the scroll for their
        /// class. A class with no entry, or an empty one, gets nothing; the developer picks each scroll.
        /// </summary>
        public Dictionary<string, string> ClassScrollIds { get; } = new Dictionary<string, string>();

        /// <summary>A pet this gate gives each hunter on a clear, if they do not have it yet (ticket 157); null for none.</summary>
        public string RewardPetId { get; set; }

        /// <summary>The theme kit that dresses this gate (ticket 77), by id; null for the plain look. Only the views read it.</summary>
        public string ThemeId { get; set; }

        /// <summary>The lighting mood this gate names (ticket 80); null for the overworld's. Presentation only.</summary>
        public string MoodId { get; set; }

        /// <summary>The level this gate is tuned to (ticket 116), inside its rank's band: its enemies' health and damage come from the per-level table. 0 means the first level of its rank.</summary>
        public int Level { get; set; }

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

        /// <summary>
        /// The floors below this one (ticket 117): each is a gate-shaped definition holding only its own rooms and doorways. This definition's
        /// own rooms are the first floor, so a gate with no <see cref="Floors"/> is one floor and plays exactly as before. The boss is on the last.
        /// </summary>
        public List<GateDefinition> Floors { get; } = new List<GateDefinition>();

        /// <summary>Where the stairs down are on this floor, if it is not the last: a room of the floor, and an offset from its centre.</summary>
        public int StairsRoom { get; set; } = -1;

        public Vec3 StairsOffset { get; set; }

        /// <summary>How close a hunter must stand to count as in a stairs area.</summary>
        public float StairsRadius { get; set; } = 3f;

        /// <summary>How many floors the gate has.</summary>
        public int FloorCount => 1 + Floors.Count;

        private List<GateDefinition> _floorViews;

        /// <summary>
        /// Floor <paramref name="index"/> as a gate in its own right: this gate's rank, rewards, revives and elites with that floor's
        /// rooms. Floor 0 is this definition. Made once and kept, so every machine runs the same objects.
        /// </summary>
        public GateDefinition FloorAt(int index)
        {
            if (index < 0 || index >= FloorCount) throw new ArgumentOutOfRangeException(nameof(index));
            if (index == 0) return this;
            if (_floorViews == null) _floorViews = new List<GateDefinition>();
            while (_floorViews.Count < Floors.Count)
            {
                var floor = Floors[_floorViews.Count];
                var view = new GateDefinition
                {
                    Id = Id, Name = Name, Rank = Rank, RankUpQuest = RankUpQuest, ThemeId = ThemeId, MoodId = MoodId, Level = Level, SoloRevives = SoloRevives, CheckpointRadius = CheckpointRadius,
                    WipeDelaySeconds = WipeDelaySeconds, EliteChancePercent = EliteChancePercent, MaxElites = MaxElites,
                    StairsRoom = floor.StairsRoom, StairsOffset = floor.StairsOffset, StairsRadius = StairsRadius,
                };
                view.Rooms.AddRange(floor.Rooms);
                view.Doorways.AddRange(floor.Doorways);
                view.RewardPool.AddRange(RewardPool);
                view.Elites.AddRange(Elites);
                _floorViews.Add(view);
            }
            return _floorViews[index - 1];
        }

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

        /// <summary>This run takes the gate's rank-up quest (ticket 109).</summary>
        public bool TakingRankUpQuest => _world.GateTakingQuest();

        /// <summary>The floor the party is on, from 0, and how many there are (ticket 117).</summary>
        public int Floor => _world.GateFloor();
        public int FloorCount => _world.GateFloorCount();

        /// <summary>How long the party has been awake in the gate, in seconds (ticket 121), the limit before fatigue, and whether it has set in.</summary>
        public float AwakeSeconds => _world.GateAwakeTicks() * _world.TickDelta;
        public float AwakeLimitSeconds => _world.AwakeLimitSeconds;
        public bool IsFatigued => _world.GateFatigued();

        /// <summary>A camp vote is open at the stairs the party stands on, and which way the stairs lead: +1 down, -1 up (ticket 120).</summary>
        public bool CampVoteOpen => _world.GateCampOpen();
        public int CampDirection => _world.GateCampDelta();

        /// <summary>Where the stairs down and up are on this floor, or null when it has none (the last floor has no way down, the first no way up).</summary>
        public Vec3? StairsDown => _world.GateStairsDown();
        public Vec3? StairsUp => _world.GateStairsUp();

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
