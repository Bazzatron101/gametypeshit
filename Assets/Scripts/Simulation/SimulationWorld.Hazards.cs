using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>A patch of sickness on the ground (ticket 96): a bloater's cloud or a spitter's puddle. Marked first, harmless, then it hurts.</summary>
    public readonly struct HazardState
    {
        public readonly int Id;
        public readonly Vec3 Position;
        public readonly float Radius;

        /// <summary>False while it is only the warning mark.</summary>
        public readonly bool IsHarmful;

        public HazardState(int id, Vec3 position, float radius, bool harmful)
        {
            Id = id;
            Position = position;
            Radius = radius;
            IsHarmful = harmful;
        }
    }

    /// <summary>
    /// Hazards (ticket 96): a bloater's death cloud, with a telegraph before it turns harmful, and the puddle a zombie spitter's shot leaves.
    /// Everyone standing in a harmful one is hurt twice a second while it lasts. A dodge's invulnerability protects as it does from any hit.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private sealed class Hazard
        {
            public int Id;
            public EnemyId Owner;
            public Vec3 Position;
            public float Radius;
            public int ArmedAtTick;
            public int ExpiresAtTick;
            public int DamagePerPulse;
        }

        private readonly List<Hazard> _hazards = new List<Hazard>();
        private int _nextHazardId = 1;

        /// <summary>The patches on the ground now, for drawing.</summary>
        public IReadOnlyList<HazardState> Hazards => _hazards.Select(h => new HazardState(h.Id, h.Position, h.Radius, Tick + 1 >= h.ArmedAtTick)).ToList();

        private int PulseTicks => Math.Max(1, _config.TickRate / 2);

        private void SpawnHazard(EnemyId owner, Vec3 position, float radius, float warnSeconds, float lastSeconds, int damagePerSecond, int tick)
        {
            var armed = tick + SecondsToTicks(warnSeconds);
            _hazards.Add(new Hazard
            {
                Id = _nextHazardId++, Owner = owner, Position = OnGround(position), Radius = radius, ArmedAtTick = armed,
                ExpiresAtTick = armed + Math.Max(1, SecondsToTicks(lastSeconds)), DamagePerPulse = Math.Max(1, damagePerSecond / 2),
            });
        }

        /// <summary>A dying bloater bursts where it fell.</summary>
        private void BurstIfBloater(Enemy enemy, int tick)
        {
            var burst = enemy.Definition.Burst;
            if (burst != null) SpawnHazard(enemy.Id, enemy.Position, burst.Radius, burst.WarnSeconds, burst.CloudSeconds, burst.DamagePerSecond, tick);
        }

        /// <summary>A spitter's shot has ended at <paramref name="at"/>: a puddle where it fell.</summary>
        private void PuddleWhereShotEnded(EnemyShot shot, int tick)
        {
            if (!_enemiesById.TryGetValue(shot.Owner, out var owner)) return;
            var ranged = owner.Definition.Ranged;
            if (ranged == null || ranged.PuddleSeconds <= 0f) return;
            SpawnHazard(shot.Owner, shot.Position, ranged.PuddleRadius, 0.3f, ranged.PuddleSeconds, ranged.PuddleDamagePerSecond, tick);
        }

        private void UpdateHazards(int tick)
        {
            _hazards.RemoveAll(h => tick >= h.ExpiresAtTick);
            foreach (var hazard in _hazards)
            {
                if (tick < hazard.ArmedAtTick || (tick - hazard.ArmedAtTick) % PulseTicks != 0) continue;
                foreach (var player in _players)
                {
                    if (!player.IsAlive || player.Away || Flat(player.Position - hazard.Position).Length > hazard.Radius) continue;
                    if (player.IsInvulnerable(tick)) continue;
                    NoteFight(player, tick);
                    var amount = player.TakeDamage(hazard.DamagePerPulse, out var defeated);
                    if (amount <= 0) continue;
                    _events.Add(new PlayerDamaged(tick, hazard.Owner, player.Id, amount, player.Health));
                    if (defeated) _events.Add(new PlayerDefeated(tick, player.Id, hazard.Owner));
                }
            }
        }

        private void WriteHazards(BinaryWriter w)
        {
            w.Write(_nextHazardId);
            w.Write(_hazards.Count);
            foreach (var h in _hazards)
            {
                w.Write(h.Id); w.Write(h.Owner.Value); WriteVec(w, h.Position); w.Write(h.Radius);
                w.Write(h.ArmedAtTick); w.Write(h.ExpiresAtTick); w.Write(h.DamagePerPulse);
            }
        }

        private static (int nextId, List<Hazard> hazards) ReadHazards(BinaryReader r, Func<int> count)
        {
            var nextId = r.ReadInt32();
            var list = new List<Hazard>();
            for (int i = 0, n = count(); i < n; i++)
                list.Add(new Hazard
                {
                    Id = r.ReadInt32(), Owner = new EnemyId(r.ReadInt32()), Position = ReadVec(r), Radius = r.ReadSingle(),
                    ArmedAtTick = r.ReadInt32(), ExpiresAtTick = r.ReadInt32(), DamagePerPulse = r.ReadInt32(),
                });
            return (nextId, list);
        }
    }
}
