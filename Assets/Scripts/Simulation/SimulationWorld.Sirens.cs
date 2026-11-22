using System;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Sirens (ticket 98), the mermaids' singers of ruin: they keep their distance and, when ready, begin a song. The windup is the telegraph
    /// (<see cref="EnemyAttackStarted"/>, aimed at the target). When it ends, each hunter within the cone is pulled toward her for a moment;
    /// a hunter who is dodging when it lands is untouched, and a dodge during the pull breaks it. Stepping out of the cone during the windup
    /// avoids the song altogether.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private void UpdateSiren(Enemy enemy, int tick)
        {
            var siren = enemy.Definition.Siren;
            if (enemy.AttackLandsAtTick != 0)
            {
                if (tick < enemy.AttackLandsAtTick) return; // singing: she stands and sings
                Sing(enemy, siren, tick);
                return;
            }

            var target = enemy.Home.HasValue ? NearestLivePlayerNearHome(enemy, out var distance) : NearestLivePlayer(enemy.Position, out distance);
            if (target == null)
            {
                if (enemy.Home.HasValue) WalkHome(enemy, tick);
                return;
            }
            var toTarget = Flat(target.Position - enemy.Position);
            FaceTowards(enemy, toTarget);
            if (distance <= siren.Range && tick >= enemy.AttackReadyAtTick)
            {
                enemy.AttackTarget = target;
                enemy.AttackDirection = distance > Epsilon ? toTarget * (1f / distance) : enemy.Facing;
                enemy.AttackLandsAtTick = tick + enemy.WindupTicks;
                _events.Add(new EnemyAttackStarted(tick, enemy.Id, target.Id, enemy.AttackLandsAtTick));
                return;
            }
            var gap = distance - siren.KeepDistance;
            if (gap <= 0f) return;
            MoveEnemyToward(enemy, target.Position, MathF.Min(SpeedOf(enemy) * TickDelta, gap), tick);
        }

        /// <summary>The song lands: everyone in her cone who is not dodging is caught.</summary>
        private void Sing(Enemy enemy, SirenDefinition siren, int tick)
        {
            enemy.AttackLandsAtTick = 0;
            enemy.AttackTarget = null;
            enemy.AttackReadyAtTick = tick + enemy.AttackCooldownTicks;
            var minCos = HalfAngleCos(siren.ArcDegrees);
            foreach (var player in _players)
            {
                if (!player.IsAlive || player.Away) continue;
                var offset = Flat(player.Position - enemy.Position);
                var distance = offset.Length;
                if (distance > siren.Range || (distance > Epsilon && !WithinCone(enemy.AttackDirection, offset, distance, minCos))) continue;
                if (player.IsInvulnerable(tick))
                {
                    _events.Add(new AttackDodged(tick, enemy.Id, player.Id));
                    if (player.IsCharging) CounterWithCharge(player, enemy, tick);
                    continue;
                }
                player.PulledBy = enemy.Id.Value;
                player.PulledUntilTick = tick + Math.Max(1, SecondsToTicks(siren.PullSeconds));
            }
        }

        /// <summary>Each tick: a hunter caught by a song is dragged toward the siren; a dodge breaks it, and it ends when they reach her or it runs out.</summary>
        private void UpdatePulls(int tick)
        {
            foreach (var player in _players)
            {
                if (player.PulledUntilTick == 0) continue;
                var siren = player.PulledBy != 0 && _enemiesById.TryGetValue(new EnemyId(player.PulledBy), out var e) && e.Health > 0 ? e : null;
                if (tick >= player.PulledUntilTick || siren == null || !player.IsAlive || player.IsDodging(tick))
                {
                    player.PulledUntilTick = 0;
                    player.PulledBy = 0;
                    continue;
                }
                var toSiren = Flat(siren.Position - player.Position);
                var distance = toSiren.Length;
                if (distance <= 1.2f) { player.PulledUntilTick = 0; player.PulledBy = 0; continue; }
                var step = Math.Min(distance - 1.2f, siren.Definition.Siren.PullSpeed * TickDelta);
                var next = player.Position + toSiren * (step / distance);
                player.Position = OnGround(Ground.Confine(player.Position, next));
            }
        }
    }
}
