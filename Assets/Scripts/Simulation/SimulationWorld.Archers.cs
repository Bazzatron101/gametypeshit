using System;
using System.Collections.Generic;
using System.IO;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Ranged enemies (ticket 64), such as the goblin archer. One keeps to its preferred distance from its target,
    /// backs off when someone closes in, and shoots: a telegraphed windup aimed where the target stood when it
    /// began, then a shot that flies along that line. Sidestepping it, dodging through it (invulnerability) or
    /// jumping over it avoids it. It hits the first player or summon in its way, and stops at walls.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>A shot in flight. Fixed at launch: damage, line, speed and reach.</summary>
        private sealed class EnemyShot
        {
            public int Id;
            public EnemyId Owner;
            public int Damage;
            public Vec3 Position;
            public Vec3 Direction;
            public float Speed;
            public float Radius;
            public float Clearance;
            /// <summary>How far it can fly: its range, or less when a wall is in the way.</summary>
            public float Reach;
            public float Travelled;
            public int LaunchTick;
            /// <summary>Players it has already passed (jumped or dodged), by id, so it does not catch them again further on.</summary>
            public readonly List<int> Passed = new List<int>();
        }

        /// <summary>A jump does not take a player out of a shot's height: that is the shot's own clearance rule, so the height check allows for it.</summary>
        private const float ShotJumpAllowance = 3f;

        private readonly List<EnemyShot> _enemyShots = new List<EnemyShot>();
        private int _nextEnemyShotId = 1;

        /// <summary>Enemies' shots in flight (ticket 64), for drawing.</summary>
        public IReadOnlyList<EnemyShotState> EnemyShots
        {
            get
            {
                var list = new List<EnemyShotState>(_enemyShots.Count);
                foreach (var s in _enemyShots) list.Add(new EnemyShotState(s.Id, s.Owner, s.Position, s.Direction, s.Radius));
                return list;
            }
        }

        /// <summary>
        /// The tick an attack announced by <paramref name="started"/> reaches its target: when it lands for a swing; for
        /// a shot, once it has flown there from where the enemy stands; for a lunge, once it has closed in. For bots timing their dodge.
        /// </summary>
        public int HitArrivesAtTick(EnemyAttackStarted started)
        {
            if (!_enemiesById.TryGetValue(started.Enemy, out var enemy) || !_playersById.TryGetValue(started.Target, out var target))
                return started.LandsAtTick;
            var skirmisher = enemy.Definition.Skirmisher;
            if (skirmisher != null) // ticket 65: a lunge bites once it has closed to its bite's reach
            {
                var closing = MathF.Max(0f, Flat(target.Position - enemy.Position).Length - enemy.Definition.AttackRange);
                return started.LandsAtTick + (int)MathF.Ceiling(closing / (MathF.Max(0.1f, skirmisher.LungeSpeed) * TickDelta));
            }
            if (enemy.Definition.Ranged == null) return started.LandsAtTick;
            var ranged = enemy.Definition.Ranged;
            var gap = MathF.Max(0f, Flat(target.Position - enemy.Position).Length - ranged.ShotRadius); // it hits on touching
            var perTick = MathF.Max(0.1f, ranged.ShotSpeed) * TickDelta;
            return started.LandsAtTick + Math.Max(1, (int)MathF.Ceiling(gap / perTick)); // it flies from the tick after it is loosed
        }

        private void UpdateArcher(Enemy enemy, int tick)
        {
            var definition = enemy.Definition;
            var ranged = definition.Ranged;
            if (enemy.AttackLandsAtTick != 0)
            {
                if (tick < enemy.AttackLandsAtTick) return; // aimed: it holds still and draws
                FireShot(enemy, tick);
                return;
            }

            var target = enemy.Home.HasValue ? NearestLivePlayerNearHome(enemy, out var distance) : NearestLivePlayer(enemy.Position, out distance);
            var summonDistance = float.MaxValue;
            var summon = enemy.Home.HasValue ? null : NearestSummon(enemy.Position, out summonDistance);
            if (summon != null && (target == null || summonDistance < distance))
            {
                target = null;
                distance = summonDistance;
            }
            else summon = null;

            if (target == null && summon == null)
            {
                if (enemy.Home.HasValue) WalkHome(enemy, tick);
                return;
            }

            var at = target != null ? target.Position : summon.Position;
            var toTarget = Flat(at - enemy.Position);
            FaceTowards(enemy, toTarget);

            // Ready and in range: draw and aim at where the target stands now, however close they are.
            if (distance <= definition.AttackRange && tick >= enemy.AttackReadyAtTick)
            {
                enemy.AttackTarget = target;
                enemy.AttackSummonId = summon?.Id ?? 0;
                enemy.AttackOrigin = enemy.Position;
                enemy.AttackDirection = distance > Epsilon ? toTarget * (1f / distance) : enemy.Facing;
                enemy.AttackLandsAtTick = tick + enemy.WindupTicks;
                if (target != null) _events.Add(new EnemyAttackStarted(tick, enemy.Id, target.Id, enemy.AttackLandsAtTick));
                return;
            }

            // Reloading with someone too close: back away (a wall behind it stops it).
            if (distance < ranged.RetreatDistance)
            {
                var away = distance > Epsilon ? toTarget * (-1f / distance) : enemy.Facing * -1f;
                enemy.Position = Ground.Confine(enemy.Position, enemy.Position + away * (SpeedOf(enemy) * TickDelta));
                return;
            }

            var gap = distance - ranged.PreferredDistance;
            if (gap > 0f) MoveEnemyToward(enemy, at, MathF.Min(SpeedOf(enemy) * TickDelta, gap), tick);
        }

        private void FireShot(Enemy enemy, int tick)
        {
            var ranged = enemy.Definition.Ranged;
            var origin = enemy.Position;
            var direction = enemy.AttackDirection;
            // It aims at the height its target stands at, so a ledge matters for both sides (ticket 140). A jump later still passes under it.
            if (enemy.AttackTarget != null && direction.Length >= 0.5f)
            {
                var rise = (Ground.HeightAt(enemy.AttackTarget.Position) - origin.Y) / MathF.Max(0.5f, Flat(enemy.AttackTarget.Position - origin).Length);
                direction = WithRise(direction, Math.Clamp(rise, -1.5f, 1.5f));
            }
            enemy.AttackLandsAtTick = 0;
            enemy.AttackTarget = null;
            enemy.AttackSummonId = 0;
            enemy.AttackReadyAtTick = tick + enemy.AttackCooldownTicks;
            if (direction.Length < 0.5f) return;
            _enemyShots.Add(new EnemyShot
            {
                Id = _nextEnemyShotId++, Owner = enemy.Id, Damage = PartyScalingDefinition.Scale(enemy.Definition.AttackDamage, HitPercent(enemy)),
                Position = origin, Direction = direction, Speed = ranged.ShotSpeed, Radius = ranged.ShotRadius, Clearance = ranged.JumpClearance,
                Reach = Ground.ReachAlong(origin, Flat(direction), ranged.ShotRange), LaunchTick = tick,
            });
        }

        /// <summary>One tick of flight for every enemy shot: on along its line, into the first player or summon in its way.</summary>
        private void UpdateEnemyShots(int tick)
        {
            for (var i = _enemyShots.Count - 1; i >= 0; i--)
            {
                var shot = _enemyShots[i];
                if (shot.LaunchTick == tick) continue; // it leaves the bow this tick and flies from the next
                var step = MathF.Min(shot.Speed * TickDelta, shot.Reach - shot.Travelled);
                var from = shot.Position;
                var landed = false;
                while (!landed)
                {
                    var player = FirstPlayerAlong(shot, from, step, out var playerAlong);
                    var summon = FirstSummonAlong(from, shot.Direction, step, shot.Radius, out var summonAlong);
                    if (player == null && summon == null) break;
                    if (summon != null && (player == null || summonAlong < playerAlong))
                    {
                        shot.Position = from + shot.Direction * summonAlong;
                        DamageSummon(summon, shot.Owner, shot.Damage, tick);
                        landed = true;
                        break;
                    }
                    landed = ShotReaches(shot, player, tick);
                    if (landed) shot.Position = from + shot.Direction * playerAlong;
                }
                if (landed)
                {
                    PuddleWhereShotEnded(shot, tick); // ticket 96
                    _enemyShots.RemoveAt(i);
                    continue;
                }
                shot.Position = from + shot.Direction * step;
                shot.Travelled += step;
                if (step <= 0f || shot.Travelled >= shot.Reach - Epsilon)
                {
                    PuddleWhereShotEnded(shot, tick);
                    _enemyShots.RemoveAt(i);
                }
            }
        }

        /// <summary>The shot reaches <paramref name="player"/>: over them if they are high enough in a jump, through them if dodging, else it hits.</summary>
        private bool ShotReaches(EnemyShot shot, Player player, int tick)
        {
            shot.Passed.Add(player.Id.Value);
            if (HeightAboveGround(player) >= shot.Clearance)
            {
                _events.Add(new AttackJumped(tick, shot.Owner, player.Id));
                return false;
            }
            if (player.IsInvulnerable(tick))
            {
                _events.Add(new AttackDodged(tick, shot.Owner, player.Id));
                if (player.IsCharging && _enemiesById.TryGetValue(shot.Owner, out var owner) && owner.Health > 0) CounterWithCharge(player, owner, tick); // a perfect dodge
                return false;
            }
            NoteFight(player, tick);
            var amount = player.TakeDamage(WithThickHide(player, shot.Position - shot.Direction, shot.Damage), out var defeated);
            if (amount > 0)
            {
                Dismount(player, tick);
                _events.Add(new PlayerDamaged(tick, shot.Owner, player.Id, amount, player.Health));
                if (defeated) _events.Add(new PlayerDefeated(tick, player.Id, shot.Owner));
            }
            return true;
        }

        private Player FirstPlayerAlong(EnemyShot shot, Vec3 from, float length, out float along)
        {
            Player first = null;
            along = float.MaxValue;
            foreach (var player in _players)
            {
                if (!player.IsAlive || player.Away || shot.Passed.Contains(player.Id.Value)) continue;
                var contact = ContactAlong(from, shot.Direction, length, shot.Radius, player.Position);
                if (contact == float.MaxValue || !AtHeight(from, shot.Direction, contact, player.Position.Y - ShotJumpAllowance, PlayerHeight + ShotJumpAllowance, shot.Radius)) continue;
                if (contact < along) { along = contact; first = player; }
            }
            return first;
        }

        private Summon FirstSummonAlong(Vec3 from, Vec3 direction, float length, float radius, out float along)
        {
            Summon first = null;
            along = float.MaxValue;
            foreach (var summon in _summons)
            {
                var contact = ContactAlong(from, direction, length, radius, summon.Position);
                if (contact < along) { along = contact; first = summon; }
            }
            return first;
        }

        /// <summary>How far along a line from <paramref name="from"/> a circle of <paramref name="radius"/> first touches <paramref name="point"/>; MaxValue if it misses.</summary>
        private static float ContactAlong(Vec3 from, Vec3 direction, float length, float radius, Vec3 point)
        {
            var offset = Flat(point - from);
            var t = Math.Clamp(offset.X * direction.X + offset.Z * direction.Z, 0f, length);
            var miss = Flat(offset - direction * t).Length;
            if (miss > radius) return float.MaxValue;
            return Math.Max(0f, t - MathF.Sqrt(MathF.Max(0f, radius * radius - miss * miss)));
        }

        /// <summary>Every shot in flight goes (a gate starting, starting again, or ending).</summary>
        private void ClearEnemyShots() => _enemyShots.Clear();

        private void WriteEnemyShots(BinaryWriter w)
        {
            w.Write(_nextEnemyShotId);
            w.Write(_enemyShots.Count);
            foreach (var s in _enemyShots)
            {
                w.Write(s.Id);
                w.Write(s.Owner.Value);
                w.Write(s.Damage);
                WriteVec(w, s.Position);
                WriteVec(w, s.Direction);
                w.Write(s.Speed);
                w.Write(s.Radius);
                w.Write(s.Clearance);
                w.Write(s.Reach);
                w.Write(s.Travelled);
                w.Write(s.LaunchTick);
                WriteIds(w, s.Passed);
            }
        }

        private static (int nextId, List<EnemyShot> shots) ReadEnemyShots(BinaryReader r)
        {
            var nextId = r.ReadInt32();
            var shots = new List<EnemyShot>();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var s = new EnemyShot
                {
                    Id = r.ReadInt32(), Owner = new EnemyId(r.ReadInt32()), Damage = r.ReadInt32(), Position = ReadVec(r), Direction = ReadVec(r),
                    Speed = r.ReadSingle(), Radius = r.ReadSingle(), Clearance = r.ReadSingle(), Reach = r.ReadSingle(), Travelled = r.ReadSingle(),
                    LaunchTick = r.ReadInt32(),
                };
                s.Passed.AddRange(ReadIds(r));
                shots.Add(s);
            }
            return (nextId, shots);
        }
    }

    /// <summary>A ranged enemy's shot in flight (ticket 64).</summary>
    public readonly struct EnemyShotState
    {
        public readonly int Id;
        public readonly EnemyId Owner;
        public readonly Vec3 Position;
        public readonly Vec3 Direction;
        public readonly float Radius;

        public EnemyShotState(int id, EnemyId owner, Vec3 position, Vec3 direction, float radius)
        {
            Id = id;
            Owner = owner;
            Position = position;
            Direction = direction;
            Radius = radius;
        }
    }
}
