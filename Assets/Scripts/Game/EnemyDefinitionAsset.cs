using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one enemy type. The simulation only ever sees the plain <see cref="EnemyDefinition"/>.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Enemy Definition", fileName = "NewEnemy")]
    public sealed class EnemyDefinitionAsset : ScriptableObject
    {
        [SerializeField] private string displayName = "Enemy";
        [SerializeField, Tooltip("What it is (ticket 63): its look and weaknesses. Empty only for things that are no race, such as a raid's crystal")] private RaceAsset race;
        [SerializeField, Min(1)] private int maxHealth = 30;
        [SerializeField, Min(0f), Tooltip("Metres per second")] private float moveSpeed = 3f;
        [SerializeField, Min(0f), Tooltip("Stops chasing this close to its target, in metres")] private float stopDistance = 1.2f;
        [SerializeField, Min(0.1f), Tooltip("How tall it stands: what a jump must clear to pass over it")] private float height = 1.8f;

        [Header("Attack")]
        [SerializeField, Min(0)] private int attackDamage = 10;
        [SerializeField, Min(0f), Tooltip("Starts an attack when the target is this close; the hit lands only if it still is")] private float attackRange = 1.6f;
        [SerializeField, Min(0f), Tooltip("Telegraph before the hit lands: the player's window to dodge")] private float attackWindupSeconds = 0.5f;
        [SerializeField, Min(0f)] private float attackCooldownSeconds = 1.5f;

        [Header("Ranged (ticket 64)")]
        [SerializeField, Tooltip("Shoots instead of swinging: the attack above is its shot (range: where it starts shooting from)")] private bool ranged;
        [SerializeField, Min(0f), Tooltip("Ranged: walks in until its target is this close, no closer")] private float preferredDistance = 7f;
        [SerializeField, Min(0f), Tooltip("Ranged: backs away from anyone closer than this")] private float retreatDistance = 4f;
        [SerializeField, Min(0.1f), Tooltip("Ranged: the shot's speed, metres per second")] private float shotSpeed = 14f;
        [SerializeField, Min(0.1f), Tooltip("Ranged: how far the shot flies")] private float shotRange = 14f;
        [SerializeField, Min(0.05f), Tooltip("Ranged: how close to its line counts as a hit")] private float shotRadius = 0.4f;
        [SerializeField, Min(0.05f), Tooltip("Ranged: a jump this high or higher lets the shot pass under")] private float jumpClearance = 0.5f;

        [Header("Fire breath (ticket 99)")]
        [SerializeField, Tooltip("Breathes fire: a telegraphed cone from past its bite")] private bool breathes;
        [SerializeField, Min(0.1f)] private float breathRange = 7f;
        [SerializeField, Range(1f, 360f)] private float breathArcDegrees = 60f;
        [SerializeField, Min(1)] private int breathDamage = 20;
        [SerializeField, Min(0.1f), Tooltip("Seconds it rears before the breath lands: the telegraph")] private float breathWindupSeconds = 1.2f;
        [SerializeField, Min(0.1f)] private float breathCooldownSeconds = 6f;
        [SerializeField, Min(0f), Tooltip("Skirmisher: hovers this high while it circles, and dives in its lunge. Looks only (ticket 99)")] private float diveHeight;

        [Header("Sickness (ticket 96)")]
        [SerializeField, Tooltip("Bloater: bursts into a sickness cloud when it dies")] private bool bursts;
        [SerializeField, Min(0.1f), Tooltip("Bloater: the cloud's radius")] private float burstRadius = 3.5f;
        [SerializeField, Min(0.1f), Tooltip("Bloater: how long the cloud is only a warning mark")] private float burstWarnSeconds = 1.2f;
        [SerializeField, Min(0.1f), Tooltip("Bloater: how long the cloud then lasts")] private float burstCloudSeconds = 5f;
        [SerializeField, Min(1), Tooltip("Bloater: damage a second to anyone standing in it")] private int burstDamagePerSecond = 8;
        [SerializeField, Min(0f), Tooltip("Ranged: its shot leaves a puddle this many seconds where it ends. 0 for none")] private float puddleSeconds;
        [SerializeField, Min(0.1f)] private float puddleRadius = 1.5f;
        [SerializeField, Min(1)] private int puddleDamagePerSecond = 6;

        [Header("Siren (ticket 98)")]
        [SerializeField, Tooltip("A siren: her telegraphed song pulls hunters in her cone toward her")] private bool siren;
        [SerializeField, Min(0.1f), Tooltip("Siren: how far the song reaches")] private float sirenRange = 9f;
        [SerializeField, Range(1f, 360f), Tooltip("Siren: the cone's full angle")] private float sirenArcDegrees = 70f;
        [SerializeField, Min(0.1f), Tooltip("Siren: how long a caught hunter is pulled")] private float pullSeconds = 1.2f;
        [SerializeField, Min(0.1f), Tooltip("Siren: the pull's speed, metres per second")] private float pullSpeed = 4f;
        [SerializeField, Min(0.1f), Tooltip("Siren: she keeps this far from her target")] private float sirenKeepDistance = 7f;

        [Header("Skirmisher (ticket 65)")]
        [SerializeField, Tooltip("Circles, crouches, lunges and bites, then backs off. Attack range is how close the lunge must pass to bite")] private bool skirmisher;
        [SerializeField, Min(0.1f), Tooltip("Skirmisher: circles its target this far out")] private float circleDistance = 5f;
        [SerializeField, Min(0.1f), Tooltip("Skirmisher: how far one lunge carries it (must be more than the circle)")] private float lungeDistance = 7f;
        [SerializeField, Min(0.1f), Tooltip("Skirmisher: the lunge's speed, metres per second")] private float lungeSpeed = 12f;
        [SerializeField, Min(0f), Tooltip("Skirmisher: how far it backs off after a lunge")] private float backOffDistance = 3f;
        [SerializeField, Min(0f), Tooltip("Skirmisher: seconds it circles before it can lunge again")] private float circleSeconds = 1.5f;

        [Header("Guard (ticket 66)")]
        [SerializeField, Tooltip("An armoured front that blocks hits; it turns slowly and gores only what is in front of it")] private bool guard;
        [SerializeField, Range(10f, 350f), Tooltip("Guard: the full width of the front it guards")] private float guardArcDegrees = 140f;
        [SerializeField, Range(0, 100), Tooltip("Guard: the percentage of a hit into its front that it stops")] private int blockPercent = 80;
        [SerializeField, Min(1), Tooltip("Guard: heavy-attack damage into its front that breaks the guard")] private int guardBreakDamage = 60;
        [SerializeField, Min(0f), Tooltip("Guard: seconds a broken guard leaves it open")] private float guardBrokenSeconds = 4f;
        [SerializeField, Min(1f), Tooltip("Guard: how fast it turns to face its target, degrees per second")] private float guardTurnDegreesPerSecond = 90f;

        [Header("Support (ticket 67)")]
        [SerializeField, Tooltip("Keeps back and heals or strengthens its allies instead of attacking; a hit mid-cast interrupts it")] private bool support;
        [SerializeField, Min(0f), Tooltip("Support: backs away from hunters closer than this")] private float keepDistance = 6f;
        [SerializeField, Min(0.5f), Tooltip("Support: how far away an ally can be to cast on")] private float castRange = 8f;
        [SerializeField, Min(0.1f), Tooltip("Support: the cast's telegraph, in seconds; a hit in this time interrupts it")] private float castSeconds = 1.2f;
        [SerializeField, Min(0f), Tooltip("Support: seconds after a cast before the next")] private float castCooldownSeconds = 4f;
        [SerializeField, Range(0, 100), Tooltip("Support: a heal restores this percentage of the ally's maximum health")] private int healPercent = 25;
        [SerializeField, Min(0), Tooltip("Support: a strengthened ally does this many percent more damage")] private int buffDamagePercent = 30;
        [SerializeField, Min(0), Tooltip("Support: and moves this many percent faster")] private int buffSpeedPercent = 25;
        [SerializeField, Min(0f), Tooltip("Support: for this many seconds")] private float buffSeconds = 6f;

        [Header("Reward")]
        [SerializeField, Min(0), Tooltip("XP every player gains when this enemy is defeated")] private int xpReward = 25;

        public RaceAsset Race => race;

        public EnemyDefinition ToDefinition() => new EnemyDefinition
        {
            Race = race != null ? race.ToDefinition() : null,
            Ranged = ranged
                ? new RangedAttackDefinition
                {
                    PreferredDistance = preferredDistance, RetreatDistance = retreatDistance, ShotSpeed = shotSpeed,
                    ShotRange = shotRange, ShotRadius = shotRadius, JumpClearance = jumpClearance,
                    PuddleSeconds = puddleSeconds, PuddleRadius = puddleRadius, PuddleDamagePerSecond = puddleDamagePerSecond,
                }
                : null,
            Support = support
                ? new SupportDefinition
                {
                    KeepDistance = keepDistance, CastRange = castRange, CastSeconds = castSeconds, CooldownSeconds = castCooldownSeconds,
                    HealPercent = healPercent, BuffDamagePercent = buffDamagePercent, BuffSpeedPercent = buffSpeedPercent, BuffSeconds = buffSeconds,
                }
                : null,
            Guard = guard
                ? new GuardDefinition
                {
                    ArcDegrees = guardArcDegrees, BlockPercent = blockPercent, BreakDamage = guardBreakDamage,
                    BrokenSeconds = guardBrokenSeconds, TurnDegreesPerSecond = guardTurnDegreesPerSecond,
                }
                : null,
            Breath = breathes
                ? new BreathDefinition { Range = breathRange, ArcDegrees = breathArcDegrees, Damage = breathDamage, WindupSeconds = breathWindupSeconds, CooldownSeconds = breathCooldownSeconds }
                : null,
            Burst = bursts
                ? new BurstDefinition { Radius = burstRadius, WarnSeconds = burstWarnSeconds, CloudSeconds = burstCloudSeconds, DamagePerSecond = burstDamagePerSecond }
                : null,
            Siren = siren
                ? new SirenDefinition { Range = sirenRange, ArcDegrees = sirenArcDegrees, PullSeconds = pullSeconds, PullSpeed = pullSpeed, KeepDistance = sirenKeepDistance }
                : null,
            Skirmisher = skirmisher
                ? new SkirmisherDefinition
                {
                    CircleDistance = circleDistance, LungeDistance = lungeDistance, LungeSpeed = lungeSpeed,
                    BackOffDistance = backOffDistance, CircleSeconds = circleSeconds, DiveHeight = diveHeight,
                }
                : null,
            Name = displayName,
            MaxHealth = maxHealth,
            MoveSpeed = moveSpeed,
            StopDistance = stopDistance,
            AttackDamage = attackDamage,
            AttackRange = attackRange,
            AttackWindupSeconds = attackWindupSeconds,
            AttackCooldownSeconds = attackCooldownSeconds,
            XpReward = xpReward,
            Height = height,
        };

        /// <summary>For editor tooling that creates definitions in code.</summary>
        public void SetAttackAndReward(int damage, float range, float windupSeconds, float cooldownSeconds, int xpReward)
        {
            attackDamage = damage;
            attackRange = range;
            attackWindupSeconds = windupSeconds;
            attackCooldownSeconds = cooldownSeconds;
            this.xpReward = xpReward;
        }

        public bool IsRanged => ranged;

        public bool IsSkirmisher => skirmisher;
        public bool IsGuarded => guard;
        public bool IsSupport => support;

        /// <summary>For editor tooling: makes it a support caster (ticket 67).</summary>
        public void SetSupport(float keep, float range, float castFor, float cooldown, int heal, int buffDamage, int buffSpeed, float buffFor)
        {
            support = true;
            keepDistance = keep;
            castRange = range;
            castSeconds = castFor;
            castCooldownSeconds = cooldown;
            healPercent = heal;
            buffDamagePercent = buffDamage;
            buffSpeedPercent = buffSpeed;
            buffSeconds = buffFor;
        }

        /// <summary>For editor tooling: gives it an armoured front (ticket 66).</summary>
        public void SetGuard(float arcDegrees, int block, int breakDamage, float brokenSeconds, float turnDegreesPerSecond)
        {
            guard = true;
            guardArcDegrees = arcDegrees;
            blockPercent = block;
            guardBreakDamage = breakDamage;
            guardBrokenSeconds = brokenSeconds;
            guardTurnDegreesPerSecond = turnDegreesPerSecond;
        }

        /// <summary>For editor tooling: makes it breathe fire (ticket 99).</summary>
        public void SetBreath(float range, float arcDegrees, int damage, float windup, float cooldown)
        {
            breathes = true;
            breathRange = range;
            breathArcDegrees = arcDegrees;
            breathDamage = damage;
            breathWindupSeconds = windup;
            breathCooldownSeconds = cooldown;
        }

        /// <summary>For editor tooling: a winged skirmisher hovers this high and dives (ticket 99).</summary>
        public void SetDive(float height) => diveHeight = height;

        /// <summary>For editor tooling: makes it a bloater (ticket 96).</summary>
        public void SetBurst(float radius, float warn, float cloud, int perSecond)
        {
            bursts = true;
            burstRadius = radius;
            burstWarnSeconds = warn;
            burstCloudSeconds = cloud;
            burstDamagePerSecond = perSecond;
        }

        /// <summary>For editor tooling: its ranged shot leaves a puddle (ticket 96).</summary>
        public void SetPuddle(float seconds, float radius, int perSecond)
        {
            puddleSeconds = seconds;
            puddleRadius = radius;
            puddleDamagePerSecond = perSecond;
        }

        /// <summary>For editor tooling: makes it a siren (ticket 98).</summary>
        public void SetSiren(float range, float arcDegrees, float pullFor, float speed, float keep)
        {
            siren = true;
            sirenRange = range;
            sirenArcDegrees = arcDegrees;
            pullSeconds = pullFor;
            pullSpeed = speed;
            sirenKeepDistance = keep;
        }

        /// <summary>For editor tooling: makes it a skirmisher (ticket 65).</summary>
        public void SetSkirmisher(float circle, float lunge, float speed, float backOff, float circleFor)
        {
            skirmisher = true;
            circleDistance = circle;
            lungeDistance = lunge;
            lungeSpeed = speed;
            backOffDistance = backOff;
            circleSeconds = circleFor;
        }

        /// <summary>For editor tooling: how tall it stands.</summary>
        public void SetHeight(float metres) => height = metres;

        /// <summary>For editor tooling: makes it shoot (ticket 64).</summary>
        public void SetRanged(float preferred, float retreat, float speed, float range, float radius = 0.4f, float clearance = 0.5f)
        {
            ranged = true;
            preferredDistance = preferred;
            retreatDistance = retreat;
            shotSpeed = speed;
            shotRange = range;
            shotRadius = radius;
            jumpClearance = clearance;
        }

        /// <summary>For editor tooling: the race it belongs to (ticket 63).</summary>
        public void SetRace(RaceAsset raceAsset) => race = raceAsset;

        /// <summary>For editor tooling that creates definitions in code. Attack values keep their defaults unless set.</summary>
        public void SetStats(string name, int maxHealth, float moveSpeed, float stopDistance)
        {
            displayName = name;
            this.maxHealth = maxHealth;
            this.moveSpeed = moveSpeed;
            this.stopDistance = stopDistance;
        }
    }
}
