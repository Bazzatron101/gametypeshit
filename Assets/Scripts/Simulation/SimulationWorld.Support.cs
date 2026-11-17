using System;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Support enemies (ticket 67), such as the goblin shaman. One keeps back from the hunters and, when ready, casts on
    /// an ally in range: the most hurt one, or if none is hurt, one that is not strengthened yet. The cast is telegraphed
    /// (<see cref="EnemyCastStarted"/>) and any hit on the caster during it interrupts it. When it lands, a hurt ally is
    /// healed by a share of its maximum health (so the heal grows with party scaling); a whole one is strengthened for a
    /// while, hitting harder and moving faster.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private void UpdateSupport(Enemy enemy, int tick)
        {
            var support = enemy.Definition.Support;
            if (enemy.AttackLandsAtTick != 0)
            {
                if (tick < enemy.AttackLandsAtTick) return; // casting: it holds still
                LandCast(enemy, tick);
                return;
            }

            // Keep back from the hunters.
            var nearest = enemy.Home.HasValue ? NearestLivePlayerNearHome(enemy, out var distance) : NearestLivePlayer(enemy.Position, out distance);
            if (nearest != null && distance < support.KeepDistance)
            {
                var toPlayer = Flat(nearest.Position - enemy.Position);
                var away = distance > Epsilon ? toPlayer * (-1f / distance) : enemy.Facing * -1f;
                enemy.Position = Ground.Confine(enemy.Position, enemy.Position + away * (SpeedOf(enemy) * TickDelta));
                if (tick < enemy.AttackReadyAtTick) return;
            }

            if (tick >= enemy.AttackReadyAtTick)
            {
                var target = ChooseCastTarget(enemy, tick);
                if (target != null)
                {
                    FaceTowards(enemy, Flat(target.Position - enemy.Position));
                    enemy.CastTargetId = target.Id.Value;
                    enemy.AttackLandsAtTick = tick + Math.Max(1, SecondsToTicks(support.CastSeconds));
                    _events.Add(new EnemyCastStarted(tick, enemy.Id, target.Id, enemy.AttackLandsAtTick));
                    return;
                }
            }

            // Nobody to help in range: drift towards the nearest ally, staying behind the line.
            var ally = NearestAlly(enemy, out var allyDistance);
            if (ally != null && allyDistance > support.CastRange * 0.75f && (nearest == null || distance >= support.KeepDistance))
                MoveEnemyToward(enemy, ally.Position, MathF.Min(SpeedOf(enemy) * TickDelta, allyDistance - support.CastRange * 0.5f), tick);
        }

        /// <summary>The ally to cast on: the most hurt in range; else the nearest in range that is not strengthened. Null for none.</summary>
        private Enemy ChooseCastTarget(Enemy caster, int tick)
        {
            var range = caster.Definition.Support.CastRange;
            Enemy hurt = null, whole = null;
            var hurtShare = 1f;
            var wholeDistance = float.MaxValue;
            foreach (var other in _enemies)
            {
                if (other == caster || other.Health <= 0 || IsCrystal(other)) continue;
                var d = Flat(other.Position - caster.Position).Length;
                if (d > range) continue;
                var share = (float)other.Health / Math.Max(1, other.MaxHealth);
                if (share < hurtShare || (share == hurtShare && hurt != null && other.Id.Value < hurt.Id.Value))
                {
                    hurtShare = share;
                    hurt = other;
                }
                if (share >= 1f && tick >= other.BuffedUntilTick && d < wholeDistance)
                {
                    wholeDistance = d;
                    whole = other;
                }
            }
            return hurt ?? whole;
        }

        private Enemy NearestAlly(Enemy enemy, out float distance)
        {
            Enemy best = null;
            distance = float.MaxValue;
            foreach (var other in _enemies)
            {
                if (other == enemy || other.Health <= 0 || IsCrystal(other) || other.Definition.Support != null) continue;
                var d = Flat(other.Position - enemy.Position).Length;
                if (d < distance) { distance = d; best = other; }
            }
            return best;
        }

        /// <summary>The cast lands: heal the target if it is hurt, else strengthen it. It fizzles if the target fell or got out of range.</summary>
        private void LandCast(Enemy caster, int tick)
        {
            var support = caster.Definition.Support;
            _enemiesById.TryGetValue(new EnemyId(caster.CastTargetId), out var target);
            caster.AttackLandsAtTick = 0;
            caster.CastTargetId = 0;
            caster.AttackReadyAtTick = tick + SecondsToTicks(support.CooldownSeconds);
            if (target == null || target.Health <= 0 || Flat(target.Position - caster.Position).Length > support.CastRange + 1f) return;

            if (target.Health < target.MaxHealth)
            {
                var heal = Math.Min(target.MaxHealth - target.Health, Math.Max(1, PartyScalingDefinition.Scale(target.MaxHealth, support.HealPercent)));
                target.Health += heal;
                _events.Add(new EnemyHealed(tick, caster.Id, target.Id, heal, target.Health));
                return;
            }
            target.BuffedUntilTick = tick + Math.Max(1, SecondsToTicks(support.BuffSeconds));
            target.BuffDamagePercent = support.BuffDamagePercent;
            target.BuffSpeedPercent = support.BuffSpeedPercent;
            _events.Add(new EnemyBuffed(tick, caster.Id, target.Id, target.BuffedUntilTick));
        }

        /// <summary>A hit on a caster mid-cast breaks the cast (ticket 67); it can start again after half its cooldown. True if it did.</summary>
        private bool InterruptCast(Enemy enemy, int tick)
        {
            if (enemy.Definition.Support == null || enemy.AttackLandsAtTick == 0) return false;
            enemy.AttackLandsAtTick = 0;
            enemy.CastTargetId = 0;
            enemy.AttackReadyAtTick = tick + SecondsToTicks(enemy.Definition.Support.CooldownSeconds / 2f);
            return true;
        }

        /// <summary>Whether a shaman's strength is on <paramref name="enemy"/> in the tick being worked out (Tick moves on only at the end of a step).</summary>
        private bool IsBuffed(Enemy enemy) => Tick + 1 < enemy.BuffedUntilTick;

        /// <summary>The percentage an enemy's hits are scaled by: the party's, and a shaman's strength while it lasts (ticket 67).</summary>
        private int HitPercent(Enemy enemy) =>
            IsBuffed(enemy) ? (int)((long)enemy.DamagePercent * (100 + enemy.BuffDamagePercent) / 100) : enemy.DamagePercent;

        /// <summary>How fast an enemy moves now: its own speed, quicker while a shaman's strength lasts (ticket 67).</summary>
        private float SpeedOf(Enemy enemy) =>
            IsBuffed(enemy) ? enemy.Definition.MoveSpeed * (100 + enemy.BuffSpeedPercent) / 100f : enemy.Definition.MoveSpeed;
    }
}
