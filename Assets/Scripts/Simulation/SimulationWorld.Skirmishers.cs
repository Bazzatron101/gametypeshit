using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Skirmishers (ticket 65), such as the dire wolf: fast enemies that dart in, bite and back off before the player
    /// can answer, hunting in packs. A skirmisher circles its target at <see cref="SkirmisherDefinition.CircleDistance"/>,
    /// each one in the pack taking its own place round the target so they come from different sides. When ready it
    /// crouches (the telegraph: its windup), then lunges along the line to where its target stood, biting the first
    /// player it reaches. Then it backs off and circles again for <see cref="SkirmisherDefinition.CircleSeconds"/>.
    /// A lunge is dodged by stepping off its line or by a dodge's invulnerability.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private void UpdateSkirmisher(Enemy enemy, int tick)
        {
            var definition = enemy.Definition;
            var skirmisher = definition.Skirmisher;

            if (enemy.Charging)
            {
                ContinueLunge(enemy, tick);
                return;
            }
            if (enemy.BackingOff)
            {
                ContinueBackOff(enemy, tick);
                return;
            }
            if (enemy.AttackLandsAtTick != 0)
            {
                if (tick < enemy.AttackLandsAtTick) return; // crouched: about to spring
                enemy.Charging = true;
                enemy.ChargeTravelled = 0f;
                enemy.ChargeHit.Clear();
                enemy.ChargeReach = Ground.ReachAlong(enemy.Position, enemy.AttackDirection, skirmisher.LungeDistance);
                ContinueLunge(enemy, tick);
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

            // Ready, and at its place in the circle: crouch, aimed where the target stands now. Waiting for its own place
            // first is what makes a pack spring from every side rather than one.
            var place = target.Position + PackOffset(enemy, target) * skirmisher.CircleDistance;
            if (tick >= enemy.AttackReadyAtTick && distance <= skirmisher.CircleDistance + 0.75f && Flat(place - enemy.Position).Length <= 1.5f)
            {
                enemy.AttackTarget = target;
                enemy.AttackOrigin = enemy.Position;
                enemy.AttackDirection = distance > Epsilon ? toTarget * (1f / distance) : enemy.Facing;
                enemy.AttackLandsAtTick = tick + enemy.WindupTicks;
                _events.Add(new EnemyAttackStarted(tick, enemy.Id, target.Id, enemy.AttackLandsAtTick));
                return;
            }

            // Otherwise circle: to its own place round the target, so the pack comes from every side.
            MoveEnemyToward(enemy, place, MathF.Min(definition.MoveSpeed * TickDelta, Flat(place - enemy.Position).Length), tick);
        }

        /// <summary>
        /// The direction from <paramref name="target"/> to this skirmisher's place in its pack: the pack's skirmishers
        /// after the same target share the circle evenly, in id order, starting from where the first of them stands.
        /// </summary>
        private Vec3 PackOffset(Enemy enemy, Player target)
        {
            Enemy first = null;
            int index = 0, count = 0;
            foreach (var other in _enemies)
            {
                if (other.Health <= 0 || other.Definition.Skirmisher == null) continue;
                var hunting = other.Home.HasValue ? NearestLivePlayerNearHome(other, out _) : NearestLivePlayer(other.Position, out _);
                if (hunting != target) continue;
                if (first == null || other.Id.Value < first.Id.Value) first = other;
                if (other.Id.Value < enemy.Id.Value) index++;
                count++;
            }
            var from = first != null ? Flat(first.Position - target.Position) : Flat(enemy.Position - target.Position);
            var start = from.Length > Epsilon ? MathF.Atan2(from.X, from.Z) : 0f;
            var angle = start + 2f * MathF.PI * index / Math.Max(1, count);
            return new Vec3(MathF.Sin(angle), 0f, MathF.Cos(angle));
        }

        /// <summary>One tick of a lunge: along its line, biting the first player it reaches (a dodging one it passes); then it backs off.</summary>
        private void ContinueLunge(Enemy enemy, int tick)
        {
            var skirmisher = enemy.Definition.Skirmisher;
            var step = MathF.Min(skirmisher.LungeSpeed * TickDelta, enemy.ChargeReach - enemy.ChargeTravelled);
            var next = Ground.Confine(enemy.Position, enemy.Position + enemy.AttackDirection * Math.Max(0f, step));
            var blocked = Flat(next - (enemy.Position + enemy.AttackDirection * Math.Max(0f, step))).Length > 1e-3f;
            enemy.ChargeTravelled += Flat(next - enemy.Position).Length;
            enemy.Position = next;

            var bitten = false;
            foreach (var player in _players)
            {
                if (!player.IsAlive || player.Away || enemy.ChargeHit.Contains(player.Id.Value)) continue;
                if (Flat(player.Position - enemy.Position).Length > enemy.Definition.AttackRange) continue;
                enemy.ChargeHit.Add(player.Id.Value);
                if (player.IsInvulnerable(tick))
                {
                    _events.Add(new AttackDodged(tick, enemy.Id, player.Id));
                    if (player.IsCharging) CounterWithCharge(player, enemy, tick); // a perfect dodge
                    if (enemy.Health <= 0) return;
                    continue;
                }
                NoteFight(player, tick);
                var amount = player.TakeDamage(WithThickHide(player, enemy.Position, PartyScalingDefinition.Scale(enemy.Definition.AttackDamage, enemy.DamagePercent)), out var defeated);
                if (amount > 0)
                {
                    Dismount(player, tick);
                    _events.Add(new PlayerDamaged(tick, enemy.Id, player.Id, amount, player.Health));
                    if (defeated) _events.Add(new PlayerDefeated(tick, player.Id, enemy.Id));
                }
                bitten = true;
                break; // one bite per lunge
            }

            if (bitten || blocked || step <= 0f || enemy.ChargeTravelled >= enemy.ChargeReach - 1e-4f)
            {
                enemy.Charging = false;
                enemy.AttackLandsAtTick = 0;
                enemy.AttackTarget = null;
                enemy.ChargeHit.Clear();
                enemy.BackingOff = true;
                enemy.ChargeTravelled = 0f;
                enemy.ChargeReach = skirmisher.BackOffDistance;
            }
        }

        /// <summary>One tick of backing off after a lunge, straight back the way it came; then it circles until it is ready again.</summary>
        private void ContinueBackOff(Enemy enemy, int tick)
        {
            var skirmisher = enemy.Definition.Skirmisher;
            var step = MathF.Min(enemy.Definition.MoveSpeed * TickDelta, enemy.ChargeReach - enemy.ChargeTravelled);
            var back = enemy.AttackDirection * -1f;
            var next = Ground.Confine(enemy.Position, enemy.Position + back * Math.Max(0f, step));
            var moved = Flat(next - enemy.Position).Length;
            enemy.ChargeTravelled += moved;
            enemy.Position = next;
            if (step <= 0f || moved < step * 0.5f || enemy.ChargeTravelled >= enemy.ChargeReach - 1e-4f)
            {
                enemy.BackingOff = false;
                enemy.ChargeTravelled = 0f;
                enemy.ChargeReach = 0f;
                enemy.AttackReadyAtTick = tick + SecondsToTicks(skirmisher.CircleSeconds);
            }
        }
    }
}
