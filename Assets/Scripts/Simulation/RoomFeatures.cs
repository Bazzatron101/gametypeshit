using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>The kinds of thing a room can hold besides enemies (ticket 76).</summary>
    public enum RoomFeatureKind : byte
    {
        /// <summary>A pillar or low wall: blocks walking and blocks shots.</summary>
        Cover,

        /// <summary>A floor trap: rests, shows a warning, then hurts everyone standing in it.</summary>
        Trap,

        /// <summary>A chest each hunter can open once for their own loot.</summary>
        Chest,

        /// <summary>A raised floor with sheer sides: reached by a jump, or by stairs.</summary>
        Ledge,

        /// <summary>A ramp of steps that rises toward one side of its rectangle: walked up and down by players and enemies.</summary>
        Stairs,
    }

    /// <summary>What a trap does (ticket 76): the same cycle with a different shape and feel.</summary>
    public enum TrapKind : byte { Spikes, FireFloor, Blades }

    /// <summary>
    /// One feature of a room (ticket 76), from the room's centre, turned with the room. Reusable data: a room lists its features, and the same
    /// kind can appear in any number of rooms. Which fields matter depends on the kind.
    /// </summary>
    public sealed class RoomFeature
    {
        public RoomFeatureKind Kind { get; set; }

        /// <summary>Where it stands, from the room's centre (X and Z).</summary>
        public Vec3 Offset { get; set; }

        /// <summary>Cover: the pillar's radius. Trap: the area it covers.</summary>
        public float Radius { get; set; } = 1f;

        /// <summary>Ledge and stairs: the rectangle's size across X and along Z before the room turns, in metres.</summary>
        public float Width { get; set; } = 3f;
        public float Depth { get; set; } = 3f;

        /// <summary>Ledge: how high it stands. Stairs: how high they climb, from nothing at one end to this at the other.</summary>
        public float Height { get; set; } = 1f;

        /// <summary>Stairs: the side of the rectangle they climb toward, before the room turns.</summary>
        public RoomSide RiseToward { get; set; } = RoomSide.North;

        public TrapKind Trap { get; set; }

        /// <summary>Trap: seconds at rest, seconds the warning shows before it hurts, and seconds it hurts. A cycle is the three in a row.</summary>
        public float RestSeconds { get; set; } = 2.5f;
        public float WarnSeconds { get; set; } = 1f;
        public float ArmedSeconds { get; set; } = 0.8f;

        /// <summary>Trap: the damage each half second while it hurts, to hunters and to enemies alike.</summary>
        public int Damage { get; set; } = 20;
    }

    /// <summary>A room's feature placed in the world (ticket 76): where it ended up once the room was laid out and turned.</summary>
    public sealed class PlacedFeature
    {
        public int Room { get; }
        public int Index { get; }
        public RoomFeature Feature { get; }
        public Vec3 Position { get; }

        /// <summary>The floor a ledge or stairs cover, in the world.</summary>
        public RoomRect Rect { get; }

        /// <summary>The side the stairs climb toward, in the world (the room's turn applied).</summary>
        public RoomSide Toward { get; }

        public PlacedFeature(int room, int index, RoomFeature feature, Vec3 position, RoomRect rect, RoomSide toward)
        {
            Room = room;
            Index = index;
            Feature = feature;
            Position = position;
            Rect = rect;
            Toward = toward;
        }
    }

    /// <summary>Where a trap is in its cycle.</summary>
    public enum TrapPhase : byte { Resting, Warning, Armed }

    /// <summary>A trap as the views and the bots see it (ticket 76).</summary>
    public readonly struct TrapState
    {
        public readonly int Room;
        public readonly int Index;
        public readonly Vec3 Position;
        public readonly float Radius;
        public readonly TrapKind Kind;
        public readonly TrapPhase Phase;

        public TrapState(int room, int index, Vec3 position, float radius, TrapKind kind, TrapPhase phase)
        {
            Room = room;
            Index = index;
            Position = position;
            Radius = radius;
            Kind = kind;
            Phase = phase;
        }

        /// <summary>It is about to hurt or hurting: stay out of it.</summary>
        public bool IsLive => Phase != TrapPhase.Resting;
    }

    public sealed partial class SimulationWorld
    {
        /// <summary>How close a hunter stands to open a chest.</summary>
        public const float ChestReach = 2f;

        /// <summary>The cycle a trap runs, in ticks: rest, warning, armed.</summary>
        private (int rest, int warn, int armed) TrapTicks(RoomFeature feature) =>
            (SecondsToTicks(feature.RestSeconds), Math.Max(1, SecondsToTicks(feature.WarnSeconds)), Math.Max(1, SecondsToTicks(feature.ArmedSeconds)));

        /// <summary>Where a trap is in its cycle at <paramref name="tick"/>: a fixed function of the tick and the trap's place, so every machine agrees and nothing about it need be saved.</summary>
        private TrapPhase PhaseOf(PlacedFeature placed, int tick)
        {
            var (rest, warn, armed) = TrapTicks(placed.Feature);
            var cycle = rest + warn + armed;
            var phase = (int)(((long)tick + placed.Room * 131L + placed.Index * 37L) % cycle);
            return phase < rest ? TrapPhase.Resting : phase < rest + warn ? TrapPhase.Warning : TrapPhase.Armed;
        }

        /// <summary>The traps of the floor the party is on and what each is doing now (the next tick's state); none outside a gate.</summary>
        public IReadOnlyList<TrapState> Traps()
        {
            var list = new List<TrapState>();
            if (_gate == null) return list;
            foreach (var placed in _gate.Layout.Features.Where(f => f.Feature.Kind == RoomFeatureKind.Trap))
                list.Add(new TrapState(placed.Room, placed.Index, placed.Position, placed.Feature.Radius, placed.Feature.Trap, PhaseOf(placed, Tick + 1)));
            return list;
        }

        /// <summary>Armed traps hurt everyone standing in them, twice a second: hunters (a dodge's invulnerability protects) and enemies alike.</summary>
        private void UpdateTraps(int tick)
        {
            if (_gate == null) return;
            foreach (var placed in _gate.Layout.Features)
            {
                if (placed.Feature.Kind != RoomFeatureKind.Trap || PhaseOf(placed, tick) != TrapPhase.Armed) continue;
                var (rest, warn, armed) = TrapTicks(placed.Feature);
                var sinceArmed = (int)(((long)tick + placed.Room * 131L + placed.Index * 37L) % (rest + warn + armed)) - rest - warn;
                if (sinceArmed % PulseTicks != 0) continue;
                var radius = placed.Feature.Radius;
                foreach (var player in _players)
                {
                    if (!player.IsAlive || player.Away || Flat(player.Position - placed.Position).Length > radius || player.IsInvulnerable(tick)) continue;
                    if (HeightAboveGround(player) > 0.5f) continue; // a jump clears spikes and flames
                    NoteFight(player, tick);
                    var amount = player.TakeDamage(placed.Feature.Damage, out var defeated);
                    if (amount <= 0) continue;
                    _events.Add(new PlayerDamaged(tick, default(EnemyId), player.Id, amount, player.Health));
                    if (defeated) _events.Add(new PlayerDefeated(tick, player.Id, default(EnemyId)));
                }
                foreach (var enemy in _enemies.ToList())
                {
                    if (enemy.Health <= 0 || Flat(enemy.Position - placed.Position).Length > radius) continue;
                    var credit = _players.Where(p => p.IsAlive && !p.Away).OrderBy(p => Flat(p.Position - enemy.Position).Length).FirstOrDefault();
                    if (credit != null) DamageEnemy(credit, enemy, placed.Feature.Damage, tick, null, secondary: true, from: placed.Position); // credited to the nearest hunter
                }
            }
        }

        // --- Chests ------------------------------------------------------------------------------

        /// <summary>The chest this hunter stands at, or null. Never outside a gate.</summary>
        public PlacedFeature ChestInReach(PlayerId id)
        {
            if (_gate == null) return null;
            var at = FindPlayer(id).Position;
            return _gate.Layout.Features.Where(f => f.Feature.Kind == RoomFeatureKind.Chest && Flat(at - f.Position).Length <= ChestReach)
                .OrderBy(f => Flat(at - f.Position).Length).FirstOrDefault();
        }

        /// <summary>Whether this hunter has opened this chest in this run of the floor.</summary>
        public bool HasOpenedChest(PlayerId id, int room, int index) => _gate != null && _gate.OpenedChests.Contains((room, index, id.Value));

        /// <summary>The command text for opening a chest: <c>open:ROOM:INDEX</c>.</summary>
        public static string OpenChestCommand(int room, int index) => $"open:{room}:{index}";

        /// <summary>
        /// The open command (ticket 76): a chest in reach, in a room with no enemy still standing, not yet opened by this hunter. Each hunter who opens
        /// it draws from the gate's drop list for themselves, as at a clear, and nobody else's loot changes.
        /// </summary>
        private bool TryOpenChest(Player player, string text, int tick)
        {
            if (!text.StartsWith("open:", StringComparison.Ordinal)) return false;
            var parts = text.Substring(5).Split(':');
            var chest = ChestInReach(player.Id);
            if (chest == null || !player.IsAlive || parts.Length != 2 || !int.TryParse(parts[0], out var room) || !int.TryParse(parts[1], out var index)) return true;
            if (chest.Room != room || chest.Index != index || _gate.OpenedChests.Contains((room, index, player.Id.Value))) return true;
            if (_gate.RoomEnemies[room].Any(id => _enemiesById.TryGetValue(id, out var e) && e.Health > 0)) return true; // guarded
            _gate.OpenedChests.Add((room, index, player.Id.Value));
            var pool = _gate.Definition.RewardPool.Where(item => !(item is ScrollDefinition)).ToList();
            if (pool.Count > 0)
                GrantDraw(player, pool, Math.Max(0, _config.Progression.RankIndexOf(_gate.Definition.Rank)), Mix((uint)tick, (uint)player.Id.Value, (uint)(room * 64 + index) + 7777u), tick, null);
            return true;
        }

        /// <summary>Content check for a gate's features (ticket 76).</summary>
        internal static void AddFeatureProblems(GateDefinition gate, List<GateProblem> problems)
        {
            for (var room = 0; room < gate.Rooms.Count; room++)
            {
                var def = gate.Rooms[room];
                var (fx, fz) = def.Footprint;
                for (var i = 0; i < def.Features.Count; i++)
                {
                    var f = def.Features[i];
                    var name = string.IsNullOrEmpty(def.Label) ? $"room {room + 1}" : $"'{def.Label}'";
                    var turned = GateLayout.Turn(def.Turned, f.Offset);
                    var half = f.Kind == RoomFeatureKind.Ledge || f.Kind == RoomFeatureKind.Stairs ? new Vec3(def.Turned ? f.Depth / 2f : f.Width / 2f, 0f, def.Turned ? f.Width / 2f : f.Depth / 2f)
                        : new Vec3(f.Radius, 0f, f.Radius);
                    if (Math.Abs(turned.X) + half.X > fx / 2f + 1e-3f || Math.Abs(turned.Z) + half.Z > fz / 2f + 1e-3f)
                        problems.Add(new GateProblem($"{name}: its {f.Kind} number {i + 1} sticks out of the room", room));
                    if ((f.Kind == RoomFeatureKind.Cover || f.Kind == RoomFeatureKind.Trap) && !(f.Radius > 0f)) problems.Add(new GateProblem($"{name}: its {f.Kind} number {i + 1} has no radius", room));
                    if ((f.Kind == RoomFeatureKind.Ledge || f.Kind == RoomFeatureKind.Stairs) && (!(f.Width > 0f) || !(f.Depth > 0f) || !(f.Height > 0f)))
                        problems.Add(new GateProblem($"{name}: its {f.Kind} number {i + 1} has no size or height", room));
                    if (f.Kind == RoomFeatureKind.Trap && (f.WarnSeconds <= 0f || f.ArmedSeconds <= 0f || f.RestSeconds < 0f || f.Damage < 1))
                        problems.Add(new GateProblem($"{name}: its trap number {i + 1} must warn first and then hurt", room));
                }
            }
        }
    }
}
