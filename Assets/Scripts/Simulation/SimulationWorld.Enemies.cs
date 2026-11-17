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
            if (enemy.Definition.Boss != null)
            {
                UpdateBoss(enemy, tick);
                return;
            }
            if (enemy.Definition.Skirmisher != null)
            {
                UpdateSkirmisher(enemy, tick); // ticket 65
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
                if (toSummon > 0f) MoveEnemyToward(enemy, summon.Position, MathF.Min(enemy.Definition.MoveSpeed * TickDelta, toSummon), tick);
                return;
            }

            if (target == null)
            {
                if (enemy.Home.HasValue) WalkHome(enemy, tick); // nobody near its gate: back to it
                return;
            }

            if (distance <= enemy.Definition.AttackRange && tick >= enemy.AttackReadyAtTick)
            {
                enemy.AttackTarget = target;
                enemy.AttackLandsAtTick = tick + enemy.WindupTicks;
                _events.Add(new EnemyAttackStarted(tick, enemy.Id, target.Id, enemy.AttackLandsAtTick));
                return;
            }

            var gap = distance - enemy.Definition.StopDistance;
            if (gap <= 0f) return;
            var step = MathF.Min(enemy.Definition.MoveSpeed * TickDelta, gap);
            MoveEnemyToward(enemy, target.Position, step, tick);
        }

        private void ResolveEnemyAttack(Enemy enemy, int tick)
        {
            if (enemy.AttackSummonId != 0)
            {
                var summon = _summons.FirstOrDefault(s => s.Id == enemy.AttackSummonId);
                enemy.AttackSummonId = 0;
                enemy.AttackLandsAtTick = 0;
                enemy.AttackReadyAtTick = tick + enemy.AttackCooldownTicks;
                if (summon != null && Flat(summon.Position - enemy.Position).Length <= enemy.Definition.AttackRange)
                    DamageSummon(summon, enemy.Id, PartyScalingDefinition.Scale(enemy.Definition.AttackDamage, enemy.DamagePercent), tick);
                return;
            }

            var target = enemy.AttackTarget;
            enemy.AttackLandsAtTick = 0;
            enemy.AttackTarget = null;
            enemy.AttackReadyAtTick = tick + enemy.AttackCooldownTicks;

            if (!target.IsAlive || target.Away || Flat(target.Position - enemy.Position).Length > enemy.Definition.AttackRange) return; // whiff

            if (target.IsInvulnerable(tick))
            {
                _events.Add(new AttackDodged(tick, enemy.Id, target.Id));
                if (target.IsCharging) CounterWithCharge(target, enemy, tick); // a perfect dodge
                return;
            }

            NoteFight(target, tick);
            var damage = WithThickHide(target, enemy.Position, PartyScalingDefinition.Scale(enemy.Definition.AttackDamage, enemy.DamagePercent)); // the wombat's perk (ticket 81)
            var amount = target.TakeDamage(damage, out var defeated);
            if (amount == 0) return; // a zero-damage hit is not news
            Dismount(target, tick); // a hit knocks a rider off (ticket 42)
            _events.Add(new PlayerDamaged(tick, enemy.Id, target.Id, amount, target.Health));
            if (defeated) _events.Add(new PlayerDefeated(tick, target.Id, enemy.Id));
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
