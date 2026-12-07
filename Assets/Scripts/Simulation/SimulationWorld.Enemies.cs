using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>Enemy behaviour: chase, telegraphed attacks, and hits on players.</summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>Winding up: hold still until the hit lands. Otherwise attack a target in reach, or chase the nearest one.</summary>
        private void UpdateEnemy(Enemy enemy, int tick)
        {
            if (IsCrystal(enemy)) return; // a raid's crystal (ticket 29) only stands there
            if (enemy.Definition.Animal != null)
            {
                UpdateAnimal(enemy, tick); // a wild animal grazes and flees, and never attacks (ticket 171)
                return;
            }
            if (enemy.Definition.Boss != null)
            {
                UpdateBoss(enemy, tick);
                return;
            }
            if (enemy.Definition.Support != null)
            {
                UpdateSupport(enemy, tick); // ticket 67
                return;
            }
            if (enemy.Definition.Skirmisher != null)
            {
                UpdateSkirmisher(enemy, tick); // ticket 65
                return;
            }
            if (enemy.Definition.Siren != null)
            {
                UpdateSiren(enemy, tick); // ticket 98
                return;
            }
            if (enemy.Definition.Ranged != null)
            {
                UpdateArcher(enemy, tick); // ticket 64
                return;
            }

            if (enemy.AttackLandsAtTick != 0)
            {
                if (tick < enemy.AttackLandsAtTick) return;
                ResolveEnemyAttack(enemy, tick);
                return;
            }

            var target = enemy.Home.HasValue ? NearestLivePlayerNearHome(enemy, out var distance) : NearestLivePlayer(enemy.Position, out distance);

            // A summon nearer than any hunter draws the attack (ticket 57). An enemy tied to its gate's home only fights by it.
            var summonDistance = float.MaxValue;
            var summon = enemy.Home.HasValue ? null : NearestSummon(enemy.Position, out summonDistance);
            if (summon != null && (target == null || summonDistance < distance))
            {
                if (summonDistance <= enemy.Definition.AttackRange && tick >= enemy.AttackReadyAtTick)
                {
                    enemy.AttackSummonId = summon.Id;
                    enemy.AttackLandsAtTick = tick + enemy.WindupTicks;
                    return;
                }
                var toSummon = summonDistance - enemy.Definition.StopDistance;
                if (toSummon > 0f) MoveEnemyToward(enemy, summon.Position, MathF.Min(SpeedOf(enemy) * TickDelta, toSummon), tick);
                return;
            }

            if (target == null)
            {
                if (enemy.Home.HasValue) WalkHome(enemy, tick); // nobody near its gate: back to it
                return;
            }

            var guard = enemy.Definition.Guard;
            if (guard != null) TurnTowards(enemy, Flat(target.Position - enemy.Position), guard.TurnDegreesPerSecond); // slowly (ticket 66)

            var breath = enemy.Definition.Breath;
            if (breath != null && tick >= enemy.BreathReadyAtTick && tick >= enemy.AttackReadyAtTick && distance <= breath.Range && distance > enemy.Definition.AttackRange)
            {
                // Ticket 99: rears back and breathes. The windup is the telegraph, aimed where the target stands now.
                enemy.Breathing = true;
                enemy.AttackTarget = target;
                enemy.AttackOrigin = enemy.Position;
                enemy.AttackDirection = distance > Epsilon ? Flat(target.Position - enemy.Position) * (1f / distance) : enemy.Facing;
                enemy.AttackLandsAtTick = tick + Math.Max(1, SecondsToTicks(breath.WindupSeconds));
                _events.Add(new EnemyAttackStarted(tick, enemy.Id, target.Id, enemy.AttackLandsAtTick));
                return;
            }

            if (distance <= enemy.Definition.AttackRange && tick >= enemy.AttackReadyAtTick && (guard == null || InGuard(enemy, target.Position)))
            {
                enemy.AttackTarget = target;
                enemy.AttackLandsAtTick = tick + enemy.WindupTicks;
                _events.Add(new EnemyAttackStarted(tick, enemy.Id, target.Id, enemy.AttackLandsAtTick));
                return;
            }

            var gap = distance - enemy.Definition.StopDistance;
            if (gap <= 0f) return;
            var step = MathF.Min(SpeedOf(enemy) * TickDelta, gap);
            MoveEnemyToward(enemy, target.Position, step, tick);
        }

        /// <summary>The breath lands (ticket 99): everyone in the cone who is not dodging is burned.</summary>
        private void Breathe(Enemy enemy, int tick)
        {
            var breath = enemy.Definition.Breath;
            enemy.Breathing = false;
            enemy.AttackLandsAtTick = 0;
            enemy.AttackTarget = null;
            enemy.AttackReadyAtTick = tick + enemy.AttackCooldownTicks;
            enemy.BreathReadyAtTick = tick + Math.Max(1, SecondsToTicks(breath.CooldownSeconds));
            var minCos = HalfAngleCos(breath.ArcDegrees);
            foreach (var player in _players)
            {
                if (!player.IsAlive || player.Away) continue;
                var offset = Flat(player.Position - enemy.Position);
                var distance = offset.Length;
                if (distance > breath.Range || (distance > Epsilon && !WithinCone(enemy.AttackDirection, offset, distance, minCos))) continue;
                if (player.IsInvulnerable(tick))
                {
                    _events.Add(new AttackDodged(tick, enemy.Id, player.Id));
                    if (player.IsCharging) CounterWithCharge(player, enemy, tick);
                    continue;
                }
                NoteFight(player, tick);
                var amount = player.TakeDamage(WithThickHide(player, enemy.Position, PartyScalingDefinition.Scale(breath.Damage, HitPercent(enemy))), out var defeated);
                if (amount <= 0) continue;
                Dismount(player, tick);
                _events.Add(new PlayerDamaged(tick, enemy.Id, player.Id, amount, player.Health));
                if (defeated) _events.Add(new PlayerDefeated(tick, player.Id, enemy.Id));
            }
        }

        private void ResolveEnemyAttack(Enemy enemy, int tick)
        {
            if (enemy.Breathing)
            {
                Breathe(enemy, tick);
                return;
            }
            if (enemy.AttackSummonId != 0)
            {
                var summon = _summons.FirstOrDefault(s => s.Id == enemy.AttackSummonId);
                enemy.AttackSummonId = 0;
                enemy.AttackLandsAtTick = 0;
                enemy.AttackReadyAtTick = tick + enemy.AttackCooldownTicks;
                if (summon != null && Flat(summon.Position - enemy.Position).Length <= enemy.Definition.AttackRange)
                    DamageSummon(summon, enemy.Id, PartyScalingDefinition.Scale(enemy.Definition.AttackDamage, HitPercent(enemy)), tick);
                return;
            }

            var target = enemy.AttackTarget;
            enemy.AttackLandsAtTick = 0;
            enemy.AttackTarget = null;
            enemy.AttackReadyAtTick = tick + enemy.AttackCooldownTicks;

            if (!target.IsAlive || target.Away || Flat(target.Position - enemy.Position).Length > enemy.Definition.AttackRange) return; // whiff
            if (enemy.Definition.Guard != null && !InGuard(enemy, target.Position)) return; // ticket 66: got round its gore

            if (target.IsInvulnerable(tick))
            {
                _events.Add(new AttackDodged(tick, enemy.Id, target.Id));
                if (target.IsCharging) CounterWithCharge(target, enemy, tick); // a perfect dodge
                return;
            }

            NoteFight(target, tick);
            var damage = WithThickHide(target, enemy.Position, PartyScalingDefinition.Scale(enemy.Definition.AttackDamage, HitPercent(enemy))); // the wombat's perk (ticket 81)
            var amount = target.TakeDamage(damage, out var defeated);
            if (amount == 0) return; // a zero-damage hit is not news
            Dismount(target, tick); // a hit knocks a rider off (ticket 42)
            _events.Add(new PlayerDamaged(tick, enemy.Id, target.Id, amount, target.Health));
            if (defeated) _events.Add(new PlayerDefeated(tick, target.Id, enemy.Id));
        }

        /// <summary>Whether <paramref name="point"/> is in front of <paramref name="enemy"/>, within its guard's arc (ticket 66).</summary>
        private static bool InGuard(Enemy enemy, Vec3 point)
        {
            var offset = Flat(point - enemy.Position);
            var distance = offset.Length;
            if (distance < 1e-4f) return true;
            var cos = (offset.X * enemy.Facing.X + offset.Z * enemy.Facing.Z) / distance;
            return cos >= MathF.Cos(enemy.Definition.Guard.ArcDegrees * MathF.PI / 360f) - 1e-5f;
        }

        /// <summary>
        /// A hit of <paramref name="damage"/> coming from <paramref name="from"/>, as <paramref name="enemy"/>'s guard lets it through
        /// (ticket 66). From the side or back, or with the guard broken, all of it. Into the guard, only what it does not block,
        /// except that heavy damage wears the guard down, and the heavy hit that breaks it lands in full.
        /// </summary>
        private int Guarded(Enemy enemy, int damage, Vec3 from, int tick, out bool blocked, out bool broke)
        {
            blocked = broke = false;
            var guard = enemy.Definition.Guard;
            if (guard == null || damage <= 0 || tick < enemy.GuardBrokenUntilTick || !InGuard(enemy, from)) return damage;
            if (_heavySwing)
            {
                enemy.GuardWear += damage;
                if (enemy.GuardWear >= guard.BreakDamage)
                {
                    enemy.GuardWear = 0;
                    enemy.GuardBrokenUntilTick = tick + Math.Max(1, SecondsToTicks(guard.BrokenSeconds));
                    broke = true;
                    return damage;
                }
            }
            blocked = true;
            return (int)(((long)damage * (100 - guard.BlockPercent) + 50) / 100);
        }

        private Player NearestLivePlayer(Vec3 from, out float distance)
        {
            Player nearest = null;
            distance = float.MaxValue;
            foreach (var player in _players)
            {
                if (!player.IsAlive || player.Away) continue;
                var d = Flat(player.Position - from).Length;
                if (d < distance) { distance = d; nearest = player; }
            }
            return nearest;
        }
    }
}
