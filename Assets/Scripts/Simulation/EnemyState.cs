namespace HunterSystem.Simulation
{
    /// <summary>Read-only snapshot of one enemy's simulation state.</summary>
    public readonly struct EnemyState
    {
        public readonly EnemyId Id;
        public readonly EnemyDefinition Definition;
        public readonly Vec3 Position;
        public readonly int Health;

        /// <summary>Its full health: the definition's, scaled for the party when it spawned.</summary>
        public readonly int MaxHealth;

        /// <summary>Which way it faces on the floor.</summary>
        public readonly Vec3 Facing;

        /// <summary>A boss's attack being wound up or carried out (a charge), or null. With the fields below, everything needed to draw its telegraph.</summary>
        public readonly BossAttackDefinition CurrentBossAttack;
        public readonly Vec3 AttackOrigin;
        public readonly Vec3 AttackDirection;

        /// <summary>The tick its current attack lands (a charge starts running), or 0.</summary>
        public readonly int AttackLandsAtTick;

        public readonly bool IsCharging;
        public readonly bool IsEnraged;

        /// <summary>A charge's actual length (to the wall, if one is in the way); 0 for other attacks.</summary>
        public readonly float AttackReach;

        /// <summary>A travelling sweep's hit is on its way round the arc (ticket 60).</summary>
        public readonly bool IsSweeping;

        /// <summary>How many ticks the current sweep's hit takes to cross its arc, from <see cref="AttackLandsAtTick"/>; 0 when it is not a travelling sweep.</summary>
        public readonly int SweepTicks;

        /// <summary>A guarded enemy (ticket 66): heavy damage its guard has soaked, and the tick a broken guard is whole again.</summary>
        public readonly int GuardWear;
        public readonly int GuardBrokenUntilTick;

        /// <summary>Whether its guard is broken on <paramref name="tick"/> (always false with no guard).</summary>
        public bool GuardBrokenAt(int tick) => Definition?.Guard != null && tick < GuardBrokenUntilTick;

        /// <summary>A support enemy's cast (ticket 67): the ally it is casting on (0: none), the cast landing at <see cref="AttackLandsAtTick"/>.</summary>
        public readonly int CastTargetId;

        /// <summary>Strengthened by a shaman (ticket 67) until this tick.</summary>
        public readonly int BuffedUntilTick;

        public bool IsCasting => Definition?.Support != null && AttackLandsAtTick != 0;

        /// <summary>Whether a shaman's strength is on it on <paramref name="tick"/>.</summary>
        public bool BuffedAt(int tick) => tick < BuffedUntilTick;

        public EnemyState(EnemyId id, EnemyDefinition definition, Vec3 position, int health, int maxHealth, int guardWear, int guardBrokenUntilTick,
            int castTargetId, int buffedUntilTick, Vec3 facing = default,
            BossAttackDefinition currentBossAttack = null, Vec3 attackOrigin = default, Vec3 attackDirection = default,
            int attackLandsAtTick = 0, bool isCharging = false, bool isEnraged = false, float attackReach = 0f,
            bool isSweeping = false, int sweepTicks = 0)
        {
            GuardWear = guardWear;
            CastTargetId = castTargetId;
            BuffedUntilTick = buffedUntilTick;
            GuardBrokenUntilTick = guardBrokenUntilTick;
            IsSweeping = isSweeping;
            SweepTicks = sweepTicks;
            MaxHealth = maxHealth;
            AttackReach = attackReach;
            Id = id;
            Definition = definition;
            Position = position;
            Health = health;
            Facing = facing;
            CurrentBossAttack = currentBossAttack;
            AttackOrigin = attackOrigin;
            AttackDirection = attackDirection;
            AttackLandsAtTick = attackLandsAtTick;
            IsCharging = isCharging;
            IsEnraged = isEnraged;
        }

        public bool IsBoss => Definition?.Boss != null;

        /// <summary>An elite (ticket 68): bigger, with an aura and its name over its head.</summary>
        public bool IsElite => Definition?.Elite != null;

        /// <summary>How far round its arc (0 to 1) a travelling sweep's hit is on <paramref name="tick"/>: 0 during the windup.</summary>
        public float SweepProgress(int tick) =>
            SweepTicks <= 0 || AttackLandsAtTick == 0 ? 0f : System.Math.Clamp((float)(tick - AttackLandsAtTick) / SweepTicks, 0f, 1f);

        /// <summary>
        /// The tick the current boss attack reaches <paramref name="point"/> (assumed inside its marked area): when it
        /// lands, or for a travelling sweep, when its hit gets round to there. 0 with no attack.
        /// </summary>
        public int HitsAtTick(Vec3 point)
        {
            if (CurrentBossAttack == null || AttackLandsAtTick == 0) return 0;
            if (SweepTicks <= 0) return AttackLandsAtTick;
            return AttackLandsAtTick + (int)(CurrentBossAttack.SweepReachesAt(AttackOrigin, AttackDirection, point) * SweepTicks);
        }

        public bool IsDefeated => Health <= 0;
    }
}
