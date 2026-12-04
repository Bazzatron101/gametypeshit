namespace HunterSystem.Simulation
{
    /// <summary>Something that happened during a tick. Presentation, tests and (later) the network read these.</summary>
    public abstract class SimulationEvent
    {
        /// <summary>The tick the event happened on (the value of <see cref="SimulationWorld.Tick"/> after that step).</summary>
        public int Tick { get; }

        protected SimulationEvent(int tick) => Tick = tick;
    }

    /// <summary>A player's attack swung (landed its hit frame), whether or not it hit anything.</summary>
    public sealed class AttackPerformed : SimulationEvent
    {
        public PlayerId Player { get; }
        public AttackKind Kind { get; }

        /// <summary>The worn weapon's hit (ticket 46), or null for the default attack.</summary>
        public SkillDefinition Weapon { get; }

        /// <summary>With a weapon: the hit's reach and radius after modifiers, as for <see cref="SkillUsed"/>. Otherwise 0.</summary>
        public float Range { get; }
        public float Radius { get; }

        public AttackPerformed(int tick, PlayerId player, AttackKind kind, SkillDefinition weapon = null, float range = 0f, float radius = 0f) : base(tick)
        {
            Player = player;
            Kind = kind;
            Weapon = weapon;
            Range = range;
            Radius = radius;
        }
    }

    /// <summary>A player started an attack with a windup (the heavy attack). It swings on <see cref="LandsAtTick"/> unless cancelled.</summary>
    public sealed class AttackWindupStarted : SimulationEvent
    {
        public PlayerId Player { get; }
        public AttackKind Kind { get; }
        public int LandsAtTick { get; }

        public AttackWindupStarted(int tick, PlayerId player, AttackKind kind, int landsAtTick) : base(tick)
        {
            Player = player;
            Kind = kind;
            LandsAtTick = landsAtTick;
        }
    }

    public sealed class DamageDealt : SimulationEvent
    {
        public PlayerId Attacker { get; }
        public EnemyId Target { get; }

        /// <summary>The skill that dealt it, or null for a light or heavy attack.</summary>
        public SkillDefinition Skill { get; }

        /// <summary>True for knock-on damage (an explosion), false for the skill's or attack's own hit.</summary>
        public bool IsSecondary { get; }

        /// <summary>Health actually removed. Never more than the target had left.</summary>
        public int Amount { get; }

        public int RemainingHealth { get; }

        /// <summary>The percentage the target's race took of the hit (ticket 63): over 100 when it was weak to it, under when strong.</summary>
        public int RacePercent { get; }

        /// <summary>The hit was strong against the target's race.</summary>
        public bool IsStrongAgainstRace => RacePercent > 100;

        /// <summary>The hit went into the target's guard (ticket 66), which stopped most or all of it.</summary>
        public bool Blocked { get; }

        /// <summary>This hit broke the target's guard (ticket 66): it landed in full, and the target is open for a while.</summary>
        public bool BrokeGuard { get; }

        /// <summary>This hit broke the target's cast (ticket 67).</summary>
        public bool InterruptedCast { get; }

        public DamageDealt(int tick, PlayerId attacker, EnemyId target, int amount, int remainingHealth, SkillDefinition skill = null,
            bool isSecondary = false, int racePercent = 100, bool blocked = false, bool brokeGuard = false, bool interruptedCast = false)
            : base(tick)
        {
            InterruptedCast = interruptedCast;
            Blocked = blocked;
            BrokeGuard = brokeGuard;
            RacePercent = racePercent;
            Skill = skill;
            IsSecondary = isSecondary;
            Attacker = attacker;
            Target = target;
            Amount = amount;
            RemainingHealth = remainingHealth;
        }
    }

    /// <summary>A player started a dodge. Invulnerability begins this same tick.</summary>
    public sealed class DodgePerformed : SimulationEvent
    {
        public PlayerId Player { get; }

        public DodgePerformed(int tick, PlayerId player) : base(tick) => Player = player;
    }

    /// <summary>An enemy began winding up an attack. This is the telegraph: the hit lands on <see cref="LandsAtTick"/>.</summary>
    public sealed class EnemyAttackStarted : SimulationEvent
    {
        public EnemyId Enemy { get; }
        public PlayerId Target { get; }
        public int LandsAtTick { get; }

        public EnemyAttackStarted(int tick, EnemyId enemy, PlayerId target, int landsAtTick) : base(tick)
        {
            Enemy = enemy;
            Target = target;
            LandsAtTick = landsAtTick;
        }
    }

    public sealed class PlayerDamaged : SimulationEvent
    {
        public EnemyId Attacker { get; }
        public PlayerId Target { get; }

        /// <summary>Health actually removed. Never more than the player had left.</summary>
        public int Amount { get; }

        public int RemainingHealth { get; }

        public PlayerDamaged(int tick, EnemyId attacker, PlayerId target, int amount, int remainingHealth) : base(tick)
        {
            Attacker = attacker;
            Target = target;
            Amount = amount;
            RemainingHealth = remainingHealth;
        }
    }

    /// <summary>An enemy hit would have landed, but the player was inside a dodge's invulnerability window.</summary>
    public sealed class AttackDodged : SimulationEvent
    {
        public EnemyId Attacker { get; }
        public PlayerId Player { get; }

        public AttackDodged(int tick, EnemyId attacker, PlayerId player) : base(tick)
        {
            Attacker = attacker;
            Player = player;
        }
    }

    public sealed class PlayerDefeated : SimulationEvent
    {
        public PlayerId Player { get; }

        /// <summary>The enemy that landed the final hit.</summary>
        public EnemyId DefeatedBy { get; }

        public PlayerDefeated(int tick, PlayerId player, EnemyId defeatedBy) : base(tick)
        {
            Player = player;
            DefeatedBy = defeatedBy;
        }
    }

    /// <summary>A player earned XP. <see cref="Amount"/> is what actually counted (nothing past the level cap).</summary>
    public sealed class XpGained : SimulationEvent
    {
        public PlayerId Player { get; }
        public int Amount { get; }

        /// <summary>The defeated enemy it came from, or null for XP granted directly (quests, the test arena).</summary>
        public EnemyId? Source { get; }

        public XpGained(int tick, PlayerId player, int amount, EnemyId? source) : base(tick)
        {
            Player = player;
            Amount = amount;
            Source = source;
        }
    }

    /// <summary>One level gained. A large XP gain emits one of these per level.</summary>
    public sealed class PlayerLeveledUp : SimulationEvent
    {
        public PlayerId Player { get; }
        public int NewLevel { get; }
        public int StatPointsGranted { get; }

        public PlayerLeveledUp(int tick, PlayerId player, int newLevel, int statPointsGranted) : base(tick)
        {
            Player = player;
            NewLevel = newLevel;
            StatPointsGranted = statPointsGranted;
        }
    }

    public sealed class StatPointAllocated : SimulationEvent
    {
        public PlayerId Player { get; }
        public Stat Stat { get; }
        public int NewValue { get; }

        public StatPointAllocated(int tick, PlayerId player, Stat stat, int newValue) : base(tick)
        {
            Player = player;
            Stat = stat;
            NewValue = newValue;
        }
    }

    public sealed class SkillUsed : SimulationEvent
    {
        public PlayerId Player { get; }
        public SkillDefinition Skill { get; }
        public int Slot { get; }

        /// <summary>Cone reach or projectile range for this use, after modifiers.</summary>
        public float Range { get; }

        /// <summary>Area radius or projectile hit radius for this use, after modifiers.</summary>
        public float Radius { get; }

        /// <summary>0 for a tap, up to 1 for a full charge.</summary>
        public float ChargeFraction { get; }

        /// <summary>True when a perfect dodge launched it at the attacker.</summary>
        public bool IsCounter { get; }

        public SkillUsed(int tick, PlayerId player, SkillDefinition skill, int slot, float range, float radius,
            float chargeFraction = 0f, bool isCounter = false) : base(tick)
        {
            Player = player;
            Skill = skill;
            Slot = slot;
            Range = range;
            Radius = radius;
            ChargeFraction = chargeFraction;
            IsCounter = isCounter;
        }
    }

    /// <summary>A player began charging a skill by holding its key.</summary>
    public sealed class SkillChargeStarted : SimulationEvent
    {
        public PlayerId Player { get; }
        public SkillDefinition Skill { get; }
        public int Slot { get; }

        public SkillChargeStarted(int tick, PlayerId player, SkillDefinition skill, int slot) : base(tick)
        {
            Player = player;
            Skill = skill;
            Slot = slot;
        }
    }

    /// <summary>A skill's charged version became available on level-up (only when later than the skill itself).</summary>
    public sealed class SkillChargeUnlocked : SimulationEvent
    {
        public PlayerId Player { get; }
        public SkillDefinition Skill { get; }

        public SkillChargeUnlocked(int tick, PlayerId player, SkillDefinition skill) : base(tick)
        {
            Player = player;
            Skill = skill;
        }
    }

    /// <summary>
    /// A bar slot's contents changed: <see cref="Skill"/> is what it holds now, or null if empty.
    /// A move or swap emits one of these for each slot it touched.
    /// </summary>
    public sealed class SkillSlotChanged : SimulationEvent
    {
        public PlayerId Player { get; }
        public int Slot { get; }
        public SkillDefinition Skill { get; }

        public SkillSlotChanged(int tick, PlayerId player, int slot, SkillDefinition skill) : base(tick)
        {
            Player = player;
            Slot = slot;
            Skill = skill;
        }
    }

    /// <summary>A modifier came into effect for a player at the start of this tick.</summary>
    public sealed class ModifierGranted : SimulationEvent
    {
        public PlayerId Player { get; }
        public ModifierDefinition Modifier { get; }

        public ModifierGranted(int tick, PlayerId player, ModifierDefinition modifier) : base(tick)
        {
            Player = player;
            Modifier = modifier;
        }
    }

    /// <summary>A modifier stopped applying to a player at the start of this tick.</summary>
    public sealed class ModifierRevoked : SimulationEvent
    {
        public PlayerId Player { get; }
        public string ModifierId { get; }

        public ModifierRevoked(int tick, PlayerId player, string modifierId) : base(tick)
        {
            Player = player;
            ModifierId = modifierId;
        }
    }

    /// <summary>A player learned a skill on level-up. <see cref="Slot"/> is where it went, or null if the bar was full.</summary>
    public sealed class SkillUnlocked : SimulationEvent
    {
        public PlayerId Player { get; }
        public SkillDefinition Skill { get; }
        public int? Slot { get; }

        public SkillUnlocked(int tick, PlayerId player, SkillDefinition skill, int? slot) : base(tick)
        {
            Player = player;
            Skill = skill;
            Slot = slot;
        }
    }

    /// <summary>A skill hit burst at an enemy (from a modifier such as Ember Core).</summary>
    public sealed class Explosion : SimulationEvent
    {
        public PlayerId Player { get; }
        public SkillDefinition Skill { get; }
        public Vec3 Position { get; }
        public float Radius { get; }

        public Explosion(int tick, PlayerId player, SkillDefinition skill, Vec3 position, float radius) : base(tick)
        {
            Player = player;
            Skill = skill;
            Position = position;
            Radius = radius;
        }
    }

    /// <summary>A projectile hit an enemy or reached its range.</summary>
    public sealed class ProjectileEnded : SimulationEvent
    {
        public int Projectile { get; }
        public bool HitEnemy { get; }
        public Vec3 Position { get; }

        public ProjectileEnded(int tick, int projectile, bool hitEnemy, Vec3 position) : base(tick)
        {
            Projectile = projectile;
            HitEnemy = hitEnemy;
            Position = position;
        }
    }

    /// <summary>The party reached a room of the gate and its enemies appeared.</summary>
    public sealed class RoomEntered : SimulationEvent
    {
        public int Room { get; }

        public RoomEntered(int tick, int room) : base(tick) => Room = room;
    }

    /// <summary>Every enemy of a gate room is defeated.</summary>
    public sealed class RoomCleared : SimulationEvent
    {
        public int Room { get; }

        public RoomCleared(int tick, int room) : base(tick) => Room = room;
    }

    /// <summary>A living player reached a checkpoint for the first time this attempt.</summary>
    public sealed class CheckpointActivated : SimulationEvent
    {
        /// <summary>Its number along the gate (see <see cref="GateLayout.Checkpoints"/>).</summary>
        public int Checkpoint { get; }

        public PlayerId Player { get; }

        public CheckpointActivated(int tick, int checkpoint, PlayerId player) : base(tick)
        {
            Checkpoint = checkpoint;
            Player = player;
        }
    }

    /// <summary>A fallen player is back on their feet at a checkpoint (or the entrance) of the gate.</summary>
    public sealed class PlayerRevived : SimulationEvent
    {
        /// <summary><see cref="RevivesLeft"/> for a co-op revive, which uses none up.</summary>
        public const int NoLimit = -1;

        public PlayerId Player { get; }

        /// <summary>The checkpoint they came back at, or -1 for the entrance.</summary>
        public int Checkpoint { get; }

        /// <summary>Solo revives left after this one, or <see cref="NoLimit"/> when a teammate brought them back.</summary>
        public int RevivesLeft { get; }

        public PlayerRevived(int tick, PlayerId player, int checkpoint, int revivesLeft) : base(tick)
        {
            Player = player;
            Checkpoint = checkpoint;
            RevivesLeft = revivesLeft;
        }
    }

    /// <summary>Co-op: the whole party was down. Everyone is back at a checkpoint (-1: the entrance) and unfinished rooms start over.</summary>
    public sealed class GateWiped : SimulationEvent
    {
        public int Checkpoint { get; }

        public GateWiped(int tick, int checkpoint) : base(tick) => Checkpoint = checkpoint;
    }

    /// <summary>Solo, out of revives: the gate starts again from the entrance.</summary>
    public sealed class GateRestarted : SimulationEvent
    {
        /// <summary>Which attempt is starting (2 for the first restart).</summary>
        public int Attempt { get; }

        public GateRestarted(int tick, int attempt) : base(tick) => Attempt = attempt;
    }

    /// <summary>The party took stairs to another floor (ticket 117): <see cref="Floor"/> is the one they are on now, from 0.</summary>
    public sealed class FloorChanged : SimulationEvent
    {
        public int Floor { get; }

        public FloorChanged(int tick, int floor) : base(tick) => Floor = floor;
    }

    /// <summary>The party camped (ticket 120): rations used of those needed, the kit's condition before (-1 for none), how much it restored, and the damage it left.</summary>
    public sealed class CampMade : SimulationEvent
    {
        public int RationsUsed { get; }
        public int RationsNeeded { get; }
        public int KitCondition { get; }
        public int RestorePercent { get; }
        public int DamagePercent { get; }

        public CampMade(int tick, int rationsUsed, int rationsNeeded, int kitCondition, int restorePercent, int damagePercent) : base(tick)
        {
            RationsUsed = rationsUsed;
            RationsNeeded = rationsNeeded;
            KitCondition = kitCondition;
            RestorePercent = restorePercent;
            DamagePercent = damagePercent;
        }
    }

    /// <summary>The gate is cleared: its boss defeated, or every room cleared in a gate without one.</summary>
    public sealed class GateCleared : SimulationEvent
    {
        public string GateId { get; }

        public GateCleared(int tick, string gateId) : base(tick) => GateId = gateId;
    }

    /// <summary>A boss began an attack: the area it marks (see <see cref="BossAttackDefinition.Covers"/>) is hit on <see cref="LandsAtTick"/>.</summary>
    public sealed class BossAttackStarted : SimulationEvent
    {
        public EnemyId Enemy { get; }
        public BossAttackKind Kind { get; }
        public Vec3 Origin { get; }
        public Vec3 Direction { get; }
        public int LandsAtTick { get; }

        public BossAttackStarted(int tick, EnemyId enemy, BossAttackKind kind, Vec3 origin, Vec3 direction, int landsAtTick) : base(tick)
        {
            Enemy = enemy;
            Kind = kind;
            Origin = origin;
            Direction = direction;
            LandsAtTick = landsAtTick;
        }
    }

    /// <summary>A boss reached its enrage threshold: it attacks faster from now on, and its adds have joined the fight.</summary>
    public sealed class BossEnraged : SimulationEvent
    {
        public EnemyId Enemy { get; }

        public BossEnraged(int tick, EnemyId enemy) : base(tick) => Enemy = enemy;
    }

    /// <summary>A raid's boss room has filled (ticket 29): the boss is shielded until its crystals are all broken together.</summary>
    public sealed class RaidShieldRaised : SimulationEvent
    {
        public EnemyId Boss { get; }
        public int Crystals { get; }

        public RaidShieldRaised(int tick, EnemyId boss, int crystals) : base(tick)
        {
            Boss = boss;
            Crystals = crystals;
        }
    }

    /// <summary>The raid's crystals were not all broken in time: the broken ones have grown back whole.</summary>
    public sealed class RaidCrystalsRegrew : SimulationEvent
    {
        public int Count { get; }

        public RaidCrystalsRegrew(int tick, int count) : base(tick) => Count = count;
    }

    /// <summary>Every crystal was broken together: the raid boss's shield is down.</summary>
    public sealed class RaidShieldBroken : SimulationEvent
    {
        public EnemyId Boss { get; }

        public RaidShieldBroken(int tick, EnemyId boss) : base(tick) => Boss = boss;
    }

    /// <summary>The raid boss is low: from now on it also winds up room-wide blasts.</summary>
    public sealed class RaidFinalPhase : SimulationEvent
    {
        public EnemyId Boss { get; }

        public RaidFinalPhase(int tick, EnemyId boss) : base(tick) => Boss = boss;
    }

    /// <summary>A blast is coming: on <see cref="LandsAtTick"/> everyone outside the shelter (see <see cref="RaidDefinition.InShelter"/>) is hit.</summary>
    public sealed class RaidShelterMarked : SimulationEvent
    {
        public EnemyId Boss { get; }
        public Vec3 Position { get; }
        public float Radius { get; }
        public int LandsAtTick { get; }

        public RaidShelterMarked(int tick, EnemyId boss, Vec3 position, float radius, int landsAtTick) : base(tick)
        {
            Boss = boss;
            Position = position;
            Radius = radius;
            LandsAtTick = landsAtTick;
        }
    }

    /// <summary>The blast has landed; <see cref="Caught"/> players were outside the shelter.</summary>
    public sealed class RaidBlastLanded : SimulationEvent
    {
        public EnemyId Boss { get; }
        public int Caught { get; }

        public RaidBlastLanded(int tick, EnemyId boss, int caught) : base(tick)
        {
            Boss = boss;
            Caught = caught;
        }
    }

    /// <summary>
    /// A player's reward for clearing a gate: an item from the gate's pool, already added to their
    /// character (a modifier kept for good, or gear put in the bag), or a duplicate to sell.
    /// </summary>
    public sealed class GateRewardGranted : SimulationEvent
    {
        public PlayerId Player { get; }

        /// <summary>The reward drawn, or null for none.</summary>
        public LootDefinition Reward { get; }

        /// <summary>The reward when it is a modifier, else null.</summary>
        public ModifierDefinition Modifier => Reward as ModifierDefinition;

        /// <summary>The reward when it is gear, else null.</summary>
        public GearDefinition Gear => Reward as GearDefinition;

        /// <summary>True when the player already owned the whole pool: a duplicate, kept to sell (ticket 22).</summary>
        public bool IsDuplicate { get; }

        /// <summary>The elite whose loot this is (ticket 68), or null for the gate's clear reward.</summary>
        public EnemyId? Source { get; }

        public GateRewardGranted(int tick, PlayerId player, LootDefinition reward, bool isDuplicate = false, EnemyId? source = null) : base(tick)
        {
            Player = player;
            Reward = reward;
            IsDuplicate = isDuplicate;
            Source = source;
        }
    }

    /// <summary>In the hub, a player marked themselves ready for the next gate, or not.</summary>
    public sealed class ReadyChanged : SimulationEvent
    {
        public PlayerId Player { get; }
        public bool Ready { get; }

        public ReadyChanged(int tick, PlayerId player, bool ready) : base(tick)
        {
            Player = player;
            Ready = ready;
        }
    }

    /// <summary>The party is back in the hub from a gate: through the portal or the countdown after a clear, or because the host left the run.</summary>
    public sealed class ReturnedToHub : SimulationEvent
    {
        public string GateId { get; }

        /// <summary>True when the gate had been cleared.</summary>
        public bool Cleared { get; }

        public ReturnedToHub(int tick, string gateId, bool cleared) : base(tick)
        {
            GateId = gateId;
            Cleared = cleared;
        }
    }

    /// <summary>A story scene begins (it plays once per host world). Every player reads it at their own pace.</summary>
    public sealed class StorySceneStarted : SimulationEvent
    {
        public string SceneId { get; }

        public StorySceneStarted(int tick, string sceneId) : base(tick) => SceneId = sceneId;
    }

    /// <summary>A player jumped.</summary>
    public sealed class PlayerJumped : SimulationEvent
    {
        public PlayerId Player { get; }

        public PlayerJumped(int tick, PlayerId player) : base(tick) => Player = player;
    }

    /// <summary>A player was in the air and an attack passed under them (a slam's shockwave, or a charge they jumped over).</summary>
    public sealed class AttackJumped : SimulationEvent
    {
        public EnemyId Attacker { get; }
        public PlayerId Player { get; }

        public AttackJumped(int tick, EnemyId attacker, PlayerId player) : base(tick)
        {
            Attacker = attacker;
            Player = player;
        }
    }

    /// <summary>A support enemy began a cast on an ally (ticket 67): hit it before <see cref="LandsAtTick"/> to interrupt it.</summary>
    public sealed class EnemyCastStarted : SimulationEvent
    {
        public EnemyId Caster { get; }
        public EnemyId Target { get; }
        public int LandsAtTick { get; }

        public EnemyCastStarted(int tick, EnemyId caster, EnemyId target, int landsAtTick) : base(tick)
        {
            Caster = caster;
            Target = target;
            LandsAtTick = landsAtTick;
        }
    }

    /// <summary>A support enemy healed an ally (ticket 67).</summary>
    public sealed class EnemyHealed : SimulationEvent
    {
        public EnemyId Caster { get; }
        public EnemyId Target { get; }

        /// <summary>Health actually restored.</summary>
        public int Amount { get; }
        public int Health { get; }

        public EnemyHealed(int tick, EnemyId caster, EnemyId target, int amount, int health) : base(tick)
        {
            Caster = caster;
            Target = target;
            Amount = amount;
            Health = health;
        }
    }

    /// <summary>A support enemy strengthened an ally (ticket 67) until <see cref="UntilTick"/>.</summary>
    public sealed class EnemyBuffed : SimulationEvent
    {
        public EnemyId Caster { get; }
        public EnemyId Target { get; }
        public int UntilTick { get; }

        public EnemyBuffed(int tick, EnemyId caster, EnemyId target, int untilTick) : base(tick)
        {
            Caster = caster;
            Target = target;
            UntilTick = untilTick;
        }
    }

    public sealed class EnemyDefeated : SimulationEvent
    {
        public EnemyId Enemy { get; }

        /// <summary>The player who landed the final hit.</summary>
        public PlayerId DefeatedBy { get; }

        public EnemyDefeated(int tick, EnemyId enemy, PlayerId defeatedBy) : base(tick)
        {
            Enemy = enemy;
            DefeatedBy = defeatedBy;
        }
    }

    /// <summary>Out in the world, <see cref="Player"/> came near a hidden gate and found it (ticket 38). It is the host's world's from now on.</summary>
    public sealed class GateFound : SimulationEvent
    {
        public string GateId { get; }
        public PlayerId Player { get; }

        public GateFound(int tick, string gateId, PlayerId player) : base(tick)
        {
            GateId = gateId;
            Player = player;
        }
    }

    /// <summary>A hunter got a pet (ticket 157): tamed a wild one, or won it from a gate.</summary>
    /// <summary>A side quest was taken, moved on, or finished (ticket 161): <see cref="State"/> 1, 2 or 3.</summary>
    public sealed class SideQuestChanged : SimulationEvent
    {
        public string QuestId { get; }
        public int State { get; }

        public SideQuestChanged(int tick, string questId, int state) : base(tick) { QuestId = questId; State = state; }
    }

    /// <summary>The party crossed on a ferry (ticket 125): <see cref="ToHarbour"/> true going out to the island, false coming back.</summary>
    public sealed class FerryCrossed : SimulationEvent
    {
        public string FerryId { get; }
        public bool ToHarbour { get; }

        public FerryCrossed(int tick, string ferryId, bool toHarbour) : base(tick) { FerryId = ferryId; ToHarbour = toHarbour; }
    }

    public sealed class PetJoined : SimulationEvent
    {
        public PlayerId Player { get; }
        public string PetId { get; }

        public PetJoined(int tick, PlayerId player, string petId) : base(tick)
        {
            Player = player;
            PetId = petId;
        }
    }

    /// <summary>A hunter's pet out gained a level (ticket 157).</summary>
    public sealed class PetLeveledUp : SimulationEvent
    {
        public PlayerId Player { get; }
        public string PetId { get; }
        public int Level { get; }

        public PetLeveledUp(int tick, PlayerId player, string petId, int level) : base(tick)
        {
            Player = player;
            PetId = petId;
            Level = level;
        }
    }

    /// <summary>A player got on their mount, or off it (ticket 42): by choice, a hit, fighting, or riding where riding ends.</summary>
    public sealed class MountChanged : SimulationEvent
    {
        public PlayerId Player { get; }
        public bool Mounted { get; }

        public MountChanged(int tick, PlayerId player, bool mounted) : base(tick)
        {
            Player = player;
            Mounted = mounted;
        }
    }

    /// <summary>A player's character was given a mount (ticket 42; the D-rank promotion, ticket 25).</summary>
    public sealed class MountGranted : SimulationEvent
    {
        public PlayerId Player { get; }

        public MountGranted(int tick, PlayerId player) : base(tick) => Player = player;
    }

    /// <summary>
    /// The host's world was promoted to <see cref="Rank"/> (ticket 25): the guild granted the host a higher
    /// licence, and the rank's regions are open. Its promotion scene follows once the party is home.
    /// </summary>
    public sealed class RankPromoted : SimulationEvent
    {
        public string Rank { get; }
        public PlayerId Player { get; }

        public RankPromoted(int tick, string rank, PlayerId player) : base(tick)
        {
            Rank = rank;
            Player = player;
        }
    }

    /// <summary>
    /// <see cref="Player"/> passed their class's <see cref="Rank"/>-rank trial (ticket 26): they may now pick one of
    /// <see cref="ClassId"/>'s specialties at that tier, for good.
    /// </summary>
    public sealed class SpecialtyUnlocked : SimulationEvent
    {
        public PlayerId Player { get; }
        public string ClassId { get; }
        public string Rank { get; }

        public SpecialtyUnlocked(int tick, PlayerId player, string classId, string rank) : base(tick)
        {
            Player = player;
            ClassId = classId;
            Rank = rank;
        }
    }

    /// <summary><see cref="Player"/> took the specialty <see cref="SpecialtyId"/> (ticket 26). Permanent.</summary>
    public sealed class SpecialtyChosen : SimulationEvent
    {
        public PlayerId Player { get; }
        public string SpecialtyId { get; }

        public SpecialtyChosen(int tick, PlayerId player, string specialtyId) : base(tick)
        {
            Player = player;
            SpecialtyId = specialtyId;
        }
    }

    /// <summary><see cref="Player"/> was healed by <see cref="Healer"/>'s skill (ticket 56), or drained life with their own (ticket 58).</summary>
    public sealed class PlayerHealed : SimulationEvent
    {
        public PlayerId Player { get; }

        /// <summary>Health actually restored: never past the player's max.</summary>
        public int Amount { get; }

        public int Health { get; }
        public PlayerId Healer { get; }
        public SkillDefinition Skill { get; }

        public PlayerHealed(int tick, PlayerId player, int amount, int health, PlayerId healer, SkillDefinition skill) : base(tick)
        {
            Player = player;
            Amount = amount;
            Health = health;
            Healer = healer;
            Skill = skill;
        }
    }

    /// <summary>A summon (ticket 57) appeared beside <see cref="Owner"/>, called by <see cref="Skill"/>.</summary>
    public sealed class SummonAppeared : SimulationEvent
    {
        public int Summon { get; }
        public PlayerId Owner { get; }
        public SkillDefinition Skill { get; }
        public Vec3 Position { get; }

        public SummonAppeared(int tick, int summon, PlayerId owner, SkillDefinition skill, Vec3 position) : base(tick)
        {
            Summon = summon;
            Owner = owner;
            Skill = skill;
            Position = position;
        }
    }

    /// <summary>An enemy hit a summon (ticket 57).</summary>
    public sealed class SummonDamaged : SimulationEvent
    {
        public int Summon { get; }
        public EnemyId Attacker { get; }
        public int Amount { get; }
        public int RemainingHealth { get; }

        public SummonDamaged(int tick, int summon, EnemyId attacker, int amount, int remainingHealth) : base(tick)
        {
            Summon = summon;
            Attacker = attacker;
            Amount = amount;
            RemainingHealth = remainingHealth;
        }
    }

    /// <summary>A summon went (ticket 57): it fell, or its time was up or its summoner called another past the cap.</summary>
    public sealed class SummonEnded : SimulationEvent
    {
        public int Summon { get; }
        public bool Fell { get; }

        public SummonEnded(int tick, int summon, bool fell) : base(tick)
        {
            Summon = summon;
            Fell = fell;
        }
    }
}
