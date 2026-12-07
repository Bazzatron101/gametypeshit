namespace HunterSystem.Simulation
{
    /// <summary>Data for one enemy type. Content is data, not code: new enemies are new definitions.</summary>
    public sealed class EnemyDefinition
    {
        public string Name { get; set; } = "Enemy";
        public int MaxHealth { get; set; } = 30;

        /// <summary>Chase speed in metres per second.</summary>
        public float MoveSpeed { get; set; } = 3f;

        /// <summary>The enemy stops chasing once it is this close to its target, in metres.</summary>
        public float StopDistance { get; set; } = 1.2f;

        public int AttackDamage { get; set; } = 10;

        /// <summary>The enemy starts an attack when its target is this close, and the hit lands only if the target still is.</summary>
        public float AttackRange { get; set; } = 1.6f;

        /// <summary>Telegraph time between starting an attack and the hit landing. This is the player's chance to dodge.</summary>
        public float AttackWindupSeconds { get; set; } = 0.5f;

        /// <summary>Time after a hit lands (or misses) before the next attack can start.</summary>
        public float AttackCooldownSeconds { get; set; } = 1.5f;

        /// <summary>XP every player in the world gains when this enemy is defeated.</summary>
        public int XpReward { get; set; } = 25;

        /// <summary>How tall it stands, in metres: what a jump must clear to pass over it (a boss's charge).</summary>
        public float Height { get; set; } = 1.8f;

        /// <summary>Set for a boss: its telegraphed attacks and enrage replace the plain attack above. Null for ordinary enemies.</summary>
        public BossDefinition Boss { get; set; }

        /// <summary>Set for a wild animal (ticket 171): it grazes and flees and never attacks; killed, it drops from its list. Null for monsters.</summary>
        public AnimalDefinition Animal { get; set; }

        /// <summary>What it is (ticket 63): its look and the tags it is weak or strong against. Null for none (a raid's crystal).</summary>
        public RaceDefinition Race { get; set; }

        /// <summary>
        /// Set for an enemy that fights from range (ticket 64): it shoots instead of swinging. It starts a shot when its
        /// target is within <see cref="AttackRange"/>; the windup, cooldown and damage are the attack's above.
        /// </summary>
        public RangedAttackDefinition Ranged { get; set; }

        /// <summary>
        /// Set for a skirmisher (ticket 65): it circles, crouches (its windup), lunges and bites, then backs off. Its
        /// <see cref="AttackRange"/> is how close the lunge must pass to bite; its damage and windup are the attack's above.
        /// </summary>
        public SkirmisherDefinition Skirmisher { get; set; }

        /// <summary>Set for a siren (ticket 98): a telegraphed song pulls hunters in its cone toward her. Null for most enemies.</summary>
        public SirenDefinition Siren { get; set; }

        /// <summary>Set for a bloater (ticket 96): when it dies it bursts into a sickness cloud. Null for most enemies.</summary>
        public BurstDefinition Burst { get; set; }

        /// <summary>Set for an enemy that breathes fire (ticket 99): a telegraphed cone, from further off than its bite. Null for most.</summary>
        public BreathDefinition Breath { get; set; }

        /// <summary>
        /// Set for a shielded brute (ticket 66): an armoured front that blocks hits, a slow turn so flanking works, and a
        /// gore that lands only on someone still in front of it. Heavy attacks into the guard wear it down until it breaks.
        /// </summary>
        public GuardDefinition Guard { get; set; }

        /// <summary>
        /// Set for a support caster (ticket 67): it keeps back and heals or strengthens its allies instead of attacking.
        /// A hit while it casts interrupts the cast.
        /// </summary>
        public SupportDefinition Support { get; set; }

        /// <summary>
        /// Set when this is an elite (ticket 68): the named, tougher version of another enemy. Its numbers above are
        /// already the elite's (see <see cref="EliteDefinition.Enemy"/>); this says which elite, for its look, name and loot.
        /// </summary>
        public EliteDefinition Elite { get; set; }
    }

    /// <summary>How a support enemy keeps back, and what its cast does (ticket 67).</summary>
    public sealed class SupportDefinition
    {
        /// <summary>It backs away from any hunter closer than this.</summary>
        public float KeepDistance { get; set; } = 6f;

        /// <summary>How far away an ally can be for it to cast on them.</summary>
        public float CastRange { get; set; } = 8f;

        /// <summary>The cast's telegraph: hitting it in this time interrupts it.</summary>
        public float CastSeconds { get; set; } = 1.2f;

        /// <summary>After a cast lands (or fizzles), before the next can start. Half this after an interruption.</summary>
        public float CooldownSeconds { get; set; } = 4f;

        /// <summary>A heal restores this percentage of the ally's maximum health (so it grows with party scaling).</summary>
        public int HealPercent { get; set; } = 25;

        /// <summary>A strengthened ally's hits do this many percent more damage...</summary>
        public int BuffDamagePercent { get; set; } = 30;

        /// <summary>...and it moves this many percent faster...</summary>
        public int BuffSpeedPercent { get; set; } = 25;

        /// <summary>...for this long.</summary>
        public float BuffSeconds { get; set; } = 6f;
    }

    /// <summary>An enemy's armoured front (ticket 66).</summary>
    public sealed class GuardDefinition
    {
        /// <summary>The full width of the front it guards, centred on where it faces.</summary>
        public float ArcDegrees { get; set; } = 140f;

        /// <summary>The percentage of a hit into its front that the guard stops (100: all of it).</summary>
        public int BlockPercent { get; set; } = 80;

        /// <summary>Heavy-attack damage into its front (before blocking) that breaks the guard.</summary>
        public int BreakDamage { get; set; } = 60;

        /// <summary>How long a broken guard leaves it open to hits from every side.</summary>
        public float BrokenSeconds { get; set; } = 4f;

        /// <summary>How fast it turns to face its target: slow enough that getting round it works.</summary>
        public float TurnDegreesPerSecond { get; set; } = 90f;
    }

    /// <summary>
    /// A siren's song (ticket 98): she keeps her distance and, when ready, sings. The windup (the enemy's own) is the telegraph; when it ends,
    /// every hunter in her cone is pulled toward her for <see cref="PullSeconds"/> at <see cref="PullSpeed"/>. A dodge breaks the pull, and so does
    /// being out of the cone when the song lands.
    /// </summary>
    public sealed class SirenDefinition
    {
        /// <summary>How far the song reaches.</summary>
        public float Range { get; set; } = 9f;

        /// <summary>The cone's full angle, in degrees.</summary>
        public float ArcDegrees { get; set; } = 70f;

        /// <summary>How long a hunter caught by the song is pulled.</summary>
        public float PullSeconds { get; set; } = 1.2f;

        /// <summary>How fast the pull drags them, in metres per second.</summary>
        public float PullSpeed { get; set; } = 4f;

        /// <summary>She walks in until her target is this close, and no closer.</summary>
        public float KeepDistance { get; set; } = 7f;
    }

    /// <summary>
    /// A dragon-kin brute's fire breath (ticket 99): when its target is past its bite but within <see cref="Range"/>, it rears for the enemy's
    /// windup (the telegraph), then everyone in the cone takes <see cref="Damage"/>. A dodge as it lands avoids it, and stepping out of the cone
    /// during the windup does too.
    /// </summary>
    public sealed class BreathDefinition
    {
        public float Range { get; set; } = 7f;
        public float ArcDegrees { get; set; } = 60f;
        public int Damage { get; set; } = 20;
        public float WindupSeconds { get; set; } = 1.2f;
        public float CooldownSeconds { get; set; } = 6f;
    }

    /// <summary>
    /// A bloater's burst (ticket 96): where it falls a cloud is marked (the telegraph, harmless), and after <see cref="WarnSeconds"/> it turns
    /// to sickness that hurts everyone standing in it, <see cref="DamagePerSecond"/>, for <see cref="CloudSeconds"/>.
    /// </summary>
    public sealed class BurstDefinition
    {
        public float Radius { get; set; } = 3.5f;
        public float WarnSeconds { get; set; } = 1.2f;
        public float CloudSeconds { get; set; } = 5f;
        public int DamagePerSecond { get; set; } = 8;
    }

    /// <summary>How a skirmisher circles, lunges and backs off (ticket 65).</summary>
    public sealed class SkirmisherDefinition
    {
        /// <summary>It circles its target this far out between lunges.</summary>
        public float CircleDistance { get; set; } = 5f;

        /// <summary>How far one lunge carries it (it crouches once its target is within this, plus its bite).</summary>
        public float LungeDistance { get; set; } = 7f;

        /// <summary>The lunge's speed in metres per second.</summary>
        public float LungeSpeed { get; set; } = 12f;

        /// <summary>How far it backs off after a lunge.</summary>
        public float BackOffDistance { get; set; } = 3f;

        /// <summary>How long it circles after backing off before it can crouch again.</summary>
        public float CircleSeconds { get; set; } = 1.5f;

        /// <summary>A winged skirmisher (ticket 99) hovers this high (metres) while it circles and winds up, and dives to the ground in its lunge. 0 for a ground one. Looks only.</summary>
        public float DiveHeight { get; set; }
    }

    /// <summary>How a ranged enemy keeps its distance and what its shot is like (ticket 64).</summary>
    public sealed class RangedAttackDefinition
    {
        /// <summary>It walks in until its target is this close, and no closer.</summary>
        public float PreferredDistance { get; set; } = 7f;

        /// <summary>It backs away from a target closer than this (unless something is behind it).</summary>
        public float RetreatDistance { get; set; } = 4f;

        /// <summary>The shot's speed in metres per second: slow enough to see coming and sidestep.</summary>
        public float ShotSpeed { get; set; } = 14f;

        /// <summary>How far the shot flies before it falls.</summary>
        public float ShotRange { get; set; } = 14f;

        /// <summary>How close to its line a player or summon must be to be hit.</summary>
        public float ShotRadius { get; set; } = 0.4f;

        /// <summary>A jumping player this high off the ground or higher lets it pass under them.</summary>
        public float JumpClearance { get; set; } = 0.5f;

        /// <summary>Ticket 96: where its shot ends (on a hunter or at the end of its flight) it leaves a puddle of sickness for this long. 0 for none.</summary>
        public float PuddleSeconds { get; set; }

        public float PuddleRadius { get; set; } = 1.5f;
        public int PuddleDamagePerSecond { get; set; } = 6;
    }

    public enum AttackKind
    {
        Light,
        Heavy,
    }

    /// <summary>Data for one attack. Light and heavy attacks share this shape; skills will follow it.</summary>
    public sealed class AttackDefinition
    {
        public int Damage { get; set; } = 10;

        /// <summary>How far the attack reaches from the attacker, in metres.</summary>
        public float Range { get; set; } = 2f;

        /// <summary>Total width of the hit cone, centred on the attacker's facing.</summary>
        public float ArcDegrees { get; set; } = 120f;

        /// <summary>
        /// Time from pressing to the hit landing. 0 hits on the press tick. During a windup the
        /// player is committed: no moving or other attacks, though a dodge cancels it.
        /// </summary>
        public float WindupSeconds { get; set; }

        /// <summary>Time from pressing until this attack can be used again.</summary>
        public float CooldownSeconds { get; set; } = 0.4f;
    }

    /// <summary>
    /// Aim assist applied when an attack starts: the attack turns toward the nearest live enemy
    /// it can reach inside a cone around the player's aim, turning at most half the cone. Aiming
    /// away (outside the cone) overrides it.
    /// </summary>
    public sealed class SoftLockOnDefinition
    {
        public bool Enabled { get; set; } = true;

        /// <summary>Upper limit in metres. The attack's own range also limits it: the assist only turns toward enemies the swing can reach.</summary>
        public float Range { get; set; } = 4f;

        /// <summary>Total width of the assist cone around the aim direction.</summary>
        public float ConeDegrees { get; set; } = 90f;
    }

    /// <summary>The player's dodge: a short dash with invulnerability frames.</summary>
    public sealed class DodgeDefinition
    {
        /// <summary>How far the dash carries the player, in metres.</summary>
        public float Distance { get; set; } = 3f;

        /// <summary>How long the dash lasts. The player cannot steer or attack until it ends.</summary>
        public float DurationSeconds { get; set; } = 0.25f;

        /// <summary>How long damage is ignored, starting on the tick the dodge begins.</summary>
        public float InvulnerabilitySeconds { get; set; } = 0.3f;

        public float CooldownSeconds { get; set; } = 0.8f;
    }
}
