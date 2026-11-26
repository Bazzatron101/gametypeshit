using System.Linq;
using System;
using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// The headless gameplay simulation. Each <see cref="Step"/> advances exactly one fixed tick
    /// from the commands given for that tick, and records what happened in <see cref="Events"/>.
    /// It has no dependency on rendering, scene objects or networking. Presentation reads from it.
    /// Split by topic: core and stepping here; .Entities (internal state records), .Players
    /// (movement, dodge, attacks, lock-on), .Enemies, .Progression.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>Distances and input lengths below this count as zero.</summary>
        private const float Epsilon = 1e-4f;
        private static readonly Vec3 DefaultFacing = new Vec3(0f, 0f, 1f);
        private readonly SimulationConfig _config;
        private static readonly int AttackKindCount = Enum.GetValues(typeof(AttackKind)).Length;
        private readonly ResolvedAttack[] _attacks;
        private readonly float _softLockMinCos;
        private readonly int _damagePerMillePerStrength;
        private readonly int _damagePerMillePerIntelligence;
        private readonly int _damagePerMillePerAgility;
        private readonly int _damagePerMillePerSense;
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly HashSet<string> _knownTags;
        private int _nextProjectileId = 1;
        private readonly int _dodgeTicks;
        private readonly int _dodgeInvulnerableTicks;
        private readonly int _dodgeCooldownTicks;

        // Lists keep iteration order fixed (join/spawn order) so every run resolves the same way.
        private readonly List<Player> _players = new List<Player>();
        private readonly Dictionary<PlayerId, Player> _playersById = new Dictionary<PlayerId, Player>();
        private readonly List<PlayerId> _playerIds = new List<PlayerId>();
        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly Dictionary<EnemyId, Enemy> _enemiesById = new Dictionary<EnemyId, Enemy>();
        private readonly List<EnemyId> _enemyIds = new List<EnemyId>();
        private readonly List<SimulationEvent> _events = new List<SimulationEvent>();
        private int _nextEnemyId = 1;
        private readonly FloorGround _hubGround;

        public SimulationWorld(SimulationConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            if (config.TickRate <= 0) throw new ArgumentOutOfRangeException(nameof(config), "TickRate must be positive.");
            if (config.LightAttack == null) throw new ArgumentException("LightAttack must be set.", nameof(config));
            if (config.HeavyAttack == null) throw new ArgumentException("HeavyAttack must be set.", nameof(config));
            if (config.SoftLockOn == null) throw new ArgumentException("SoftLockOn must be set.", nameof(config));
            if (config.Dodge == null) throw new ArgumentException("Dodge must be set.", nameof(config));
            if (config.StatEffects == null) throw new ArgumentException("StatEffects must be set.", nameof(config));
            if (config.Overworld != null && config.Hub == null) throw new ArgumentException("An overworld needs a hub: the guild town in it.", nameof(config));
            var progression = config.Progression ?? throw new ArgumentException("Progression must be set.", nameof(config));
            if (progression.LevelCap < 1) throw new ArgumentException("LevelCap must be at least 1.", nameof(config));
            if (progression.XpToNextLevel == null || progression.XpToNextLevel.Length < progression.LevelCap - 1)
                throw new ArgumentException($"XpToNextLevel needs {progression.LevelCap - 1} entries for a level cap of {progression.LevelCap}.", nameof(config));
            for (var i = 0; i < progression.LevelCap - 1; i++)
                if (progression.XpToNextLevel[i] <= 0)
                    throw new ArgumentException($"XpToNextLevel[{i}] (level {i + 1} to {i + 2}) must be positive.", nameof(config));
            // Per-mille integer so damage scaling is exact: 10 damage at +5% is 10.5, which rounds to 11.
            _damagePerMillePerStrength = (int)MathF.Round(config.StatEffects.DamagePerStrength * 1000f);
            _damagePerMillePerIntelligence = (int)MathF.Round(config.StatEffects.DamagePerIntelligence * 1000f);
            _damagePerMillePerAgility = (int)MathF.Round(config.StatEffects.DamagePerAgility * 1000f);
            _damagePerMillePerSense = (int)MathF.Round(config.StatEffects.DamagePerSense * 1000f);
            _knownTags = new HashSet<string>(config.KnownTags ?? SkillTags.Standard, StringComparer.OrdinalIgnoreCase);
            ValidateSkills(config.Skills, progression.LevelCap, _knownTags, config.Classes);
            SpeciesDefinition.Validate(config.Species); // ticket 81
            ValidateSpecialties();
            IndexLootAndValidateShops();
            IndexAndValidateGear();
            IndexAndValidateScrolls();
            ValidateFusions();
            ValidateCooking();
            ValidateCrafting();
            ValidateRecipePages();
            ValidateElites(config); // first: the enemy checks below build each elite's enemy
            ValidateEnemies(config);
            TickDelta = 1f / config.TickRate;
            _attacks = new ResolvedAttack[AttackKindCount];
            _attacks[(int)AttackKind.Light] = Resolve(AttackKind.Light, config.LightAttack);
            _attacks[(int)AttackKind.Heavy] = Resolve(AttackKind.Heavy, config.HeavyAttack);
            _softLockMinCos = HalfAngleCos(config.SoftLockOn.ConeDegrees);
            _dodgeTicks = Math.Max(1, SecondsToTicks(config.Dodge.DurationSeconds));
            _dodgeInvulnerableTicks = SecondsToTicks(config.Dodge.InvulnerabilitySeconds);
            _dodgeCooldownTicks = SecondsToTicks(config.Dodge.CooldownSeconds);
            _hubGround = config.Hub != null ? new FloorGround(new[] { config.Hub.Floor }) : null;
        }

        /// <summary>Number of ticks simulated so far.</summary>
        public int Tick { get; private set; }

        /// <summary>Seconds of game time per tick.</summary>
        public float TickDelta { get; }

        /// <summary>Players in the order they joined.</summary>
        public IReadOnlyList<PlayerId> PlayerIds => _playerIds;

        /// <summary>Enemies in the order they spawned, defeated ones included.</summary>
        public IReadOnlyList<EnemyId> EnemyIds => _enemyIds;

        /// <summary>What happened during the most recent <see cref="Step"/>, in order.</summary>
        public IReadOnlyList<SimulationEvent> Events => _events;

        public void AddPlayer(PlayerId id, Vec3 spawnPosition) => AddPlayer(id, spawnPosition, (ClassDefinition)null);

        private void AddPlayer(PlayerId id, Vec3 spawnPosition, ClassDefinition characterClass)
        {
            if (_playersById.ContainsKey(id)) throw new ArgumentException($"{id} is already in the simulation.", nameof(id));
            spawnPosition = OnGround(spawnPosition); // standing on the ground from the start, so a client's first prediction agrees
            var stats = new int[PlayerStats.Count];
            for (var i = 0; i < stats.Length; i++) stats[i] = _config.Progression.StartingStatValue;
            var player = new Player
            {
                Id = id, Position = spawnPosition, SetOffFrom = spawnPosition, Facing = DefaultFacing, Stats = stats,
                Class = characterClass, JumpHeightPercent = characterClass?.JumpHeightPercent ?? 100,
            };
            if (_config.KnowEverySkillAtStart)
                foreach (var skill in _config.Skills)
                    if (skill.SpecialtyId == null && (skill.ClassId == null || skill.ClassId == characterClass?.Id)) Learn(player, skill);
            IssueStartingWeapon(player);
            player.MaxHealth = ComputeMaxHealth(player); // after the weapon: its stat bonuses count (ticket 51)
            player.Health = player.MaxHealth;
            _players.Add(player);
            _playersById.Add(id, player);
            _playerIds.Add(id);
            NoteWhereTheyStand(player);
        }

        public bool HasPlayer(PlayerId id) => _playersById.ContainsKey(id);

        public PlayerState GetPlayer(PlayerId id)
        {
            var p = FindPlayer(id);
            return new PlayerState(p.Id, p.Position, p.Facing, p.Health, p.MaxHealth,
                p.LifeState, p.IsDodging(Tick), p.IsInvulnerable(Tick), p.IsWindingUp,
                p.Level, p.Xp, XpToNextLevel(p), p.Level >= _config.Progression.LevelCap, p.UnspentStatPoints, new PlayerStats(p.Stats),
                SkillBarSnapshot(p), p.KnownSkills.ToArray(), p.Modifiers.ToArray(),
                p.Charge?.Slot, p.IsCharging ? ChargeFraction(p.Charge, Tick) : 0f, p.Away, p.Ready, p.IsAirborne, p.Sprinting, p.Class, p.JumpHeightPercent, p.Gold, p.Duplicates.ToArray(),
                p.Bag.ToArray(), (GearDefinition[])p.Worn.Clone(), p.Name, p.Look,
                hasMount: p.HasMount, isMounted: p.Mounted, specialties: p.Specialties.ToArray(), passedTrials: p.PassedTrials.ToArray(), specialtyPickWaiting: PickWaiting(p),
                gearStats: GearStatsOf(p), species: p.Species, speciesStats: SpeciesStatsOf(p), flightHeight: p.FlightHeight,
                mana: ManaOf(p), maxMana: ComputeMaxMana(p), materials: new Dictionary<string, int>(p.Materials),
                storedGear: p.StoredGear.ToArray(), storedMaterials: new Dictionary<string, int>(p.StoredMaterials),
                potions: new Dictionary<string, int>(p.PotionStacks), potionCooldownTicks: Math.Max(0, p.PotionReadyAtTick - (Tick + 1)),
                food: new Dictionary<string, int>(p.FoodStacks), campKits: p.CampKits.Select(k => new CampKitState(k.Id, k.Condition)).ToArray(), campDamagePercent: p.CampDamagePercent, scrolls: p.Scrolls.ToArray(), foundFusions: p.FoundFusions.ToArray(), knownRecipes: p.KnownRecipes.ToArray(), mealsCooked: p.MealsCooked, mealName: p.MealName, mealPercent: p.MealPercent, mealStats: new PlayerStats(p.MealStats), knownGearRecipes: p.KnownGearRecipes.ToArray(), craftCount: p.CraftCount);
        }

        private PlayerStats SpeciesStatsOf(Player p)
        {
            var bonuses = new int[PlayerStats.Count];
            for (var i = 0; i < bonuses.Length; i++) bonuses[i] = SpeciesStatBonus(p, (Stat)i);
            return new PlayerStats(bonuses);
        }

        private static PlayerStats GearStatsOf(Player p)
        {
            var bonuses = new int[PlayerStats.Count];
            for (var i = 0; i < bonuses.Length; i++) bonuses[i] = GearStatBonus(p, (Stat)i);
            return new PlayerStats(bonuses);
        }

        public EnemyId SpawnEnemy(EnemyDefinition definition, Vec3 position) => SpawnEnemy(definition, position, null);

        /// <summary>Spawns an enemy, scaled by <paramref name="tier"/> when given (gate rooms and bosses' adds), as authored otherwise.</summary>
        private EnemyId SpawnEnemy(EnemyDefinition definition, Vec3 position, PartyTier tier)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            position = OnGround(position);
            var id = new EnemyId(_nextEnemyId++);
            var enemy = new Enemy
            {
                Id = id,
                Definition = definition,
                WindupTicks = Math.Max(1, SecondsToTicks(definition.AttackWindupSeconds)),
                AttackCooldownTicks = SecondsToTicks(definition.AttackCooldownSeconds),
                Position = position,
                SetOffFrom = position,
                MaxHealth = Math.Max(1, PartyScalingDefinition.Scale(definition.MaxHealth, tier?.HealthPercent ?? 100)),
                DamagePercent = tier?.DamagePercent ?? 100,
            };
            enemy.Health = enemy.MaxHealth;
            var nearest = NearestLivePlayer(position, out _);
            if (nearest != null) FaceTowards(enemy, Flat(nearest.Position - position));
            _enemies.Add(enemy);
            _enemiesById.Add(id, enemy);
            _enemyIds.Add(id);
            return id;
        }

        /// <summary>
        /// Ticket 63: every race an enemy in the gates names has an id and a name, and takes a known tag at a
        /// percentage from 0 up (each tag once). Ticket 64: a ranged enemy's numbers make sense. Bosses' adds are
        /// checked with the rest.
        /// </summary>
        private void ValidateEnemies(SimulationConfig config)
        {
            var seen = new HashSet<EnemyDefinition>();
            void Check(EnemyDefinition enemy)
            {
                if (enemy == null || !seen.Add(enemy)) return;
                if (enemy.Boss != null) foreach (var add in enemy.Boss.EnrageAdds) Check(add.Enemy);
                var ranged = enemy.Ranged;
                if (ranged != null)
                {
                    void RequireRanged(bool ok, string problem)
                    {
                        if (!ok) throw new ArgumentException($"Ranged enemy '{enemy.Name}': {problem}", nameof(config));
                    }
                    RequireRanged(ranged.ShotSpeed > 0f, "its shot needs speed.");
                    RequireRanged(ranged.ShotRange > 0f && ranged.ShotRadius > 0f, "its shot needs a range and a radius.");
                    RequireRanged(ranged.JumpClearance > 0f, "a jump clearance of 0 would let everyone stand under its shots.");
                    RequireRanged(ranged.RetreatDistance >= 0f && ranged.RetreatDistance < ranged.PreferredDistance, "it must back off closer in than it likes to stand.");
                    RequireRanged(ranged.PreferredDistance <= enemy.AttackRange && enemy.AttackRange <= ranged.ShotRange,
                        "it must shoot from where it likes to stand (preferred distance within attack range), and no further than its shot flies.");
                    RequireRanged(enemy.Boss == null, "a boss's attacks are its own.");
                }
                var breath = enemy.Breath;
                if (breath != null && !(breath.Range > enemy.AttackRange && breath.ArcDegrees > 0f && breath.ArcDegrees <= 360f && breath.Damage > 0 && breath.WindupSeconds > 0f && breath.CooldownSeconds > 0f))
                    throw new ArgumentException($"Fire breather '{enemy.Name}': its breath must reach past its bite, have a cone, damage, a windup (the telegraph) and a cooldown.", nameof(config));
                var burst = enemy.Burst;
                if (burst != null && !(burst.Radius > 0f && burst.WarnSeconds > 0f && burst.CloudSeconds > 0f && burst.DamagePerSecond > 0))
                    throw new ArgumentException($"Bloater '{enemy.Name}': its cloud needs a radius, a warning (the telegraph), a time and damage.", nameof(config));
                var siren = enemy.Siren;
                if (siren != null)
                {
                    void RequireSiren(bool ok, string problem)
                    {
                        if (!ok) throw new ArgumentException($"Siren '{enemy.Name}': {problem}", nameof(config));
                    }
                    RequireSiren(siren.Range > 0f && siren.ArcDegrees > 0f && siren.ArcDegrees <= 360f, "its song needs a reach and a cone.");
                    RequireSiren(siren.PullSeconds > 0f && siren.PullSpeed > 0f, "its pull needs time and speed.");
                    RequireSiren(siren.KeepDistance > 0f && siren.KeepDistance <= siren.Range, "it must sing from where it stands (keep distance within its range).");
                    RequireSiren(enemy.Boss == null && enemy.Ranged == null && enemy.Skirmisher == null, "a siren is only a siren.");
                }
                var skirmisher = enemy.Skirmisher;
                if (skirmisher != null)
                {
                    void RequireSkirmisher(bool ok, string problem)
                    {
                        if (!ok) throw new ArgumentException($"Skirmisher '{enemy.Name}': {problem}", nameof(config));
                    }
                    RequireSkirmisher(skirmisher.LungeSpeed > 0f, "its lunge needs speed.");
                    RequireSkirmisher(enemy.AttackRange > 0f, "it needs a bite (attack range above 0).");
                    RequireSkirmisher(skirmisher.CircleDistance > 0f && skirmisher.LungeDistance > skirmisher.CircleDistance,
                        "its lunge must carry it further than it circles, or it could never reach.");
                    RequireSkirmisher(skirmisher.BackOffDistance >= 0f && skirmisher.CircleSeconds >= 0f, "it cannot back off or circle for less than nothing.");
                    RequireSkirmisher(enemy.Boss == null && enemy.Ranged == null, "an enemy fights one way: a skirmisher is not also a boss or ranged.");
                }
                var guard = enemy.Guard;
                if (guard != null)
                {
                    void RequireGuard(bool ok, string problem)
                    {
                        if (!ok) throw new ArgumentException($"Guarded enemy '{enemy.Name}': {problem}", nameof(config));
                    }
                    RequireGuard(guard.ArcDegrees > 0f && guard.ArcDegrees < 360f, "its guard must cover some of it but not all round (flanking is the answer).");
                    RequireGuard(guard.BlockPercent >= 0 && guard.BlockPercent <= 100, "it blocks from 0 to 100 percent.");
                    RequireGuard(guard.BreakDamage > 0 && guard.BrokenSeconds >= 0f, "its guard must take some heavy damage to break.");
                    RequireGuard(guard.TurnDegreesPerSecond > 0f, "it must turn to face its target.");
                    RequireGuard(enemy.Boss == null && enemy.Ranged == null && enemy.Skirmisher == null, "a guard is for a plain melee brute.");
                }
                var support = enemy.Support;
                if (support != null)
                {
                    void RequireSupport(bool ok, string problem)
                    {
                        if (!ok) throw new ArgumentException($"Support enemy '{enemy.Name}': {problem}", nameof(config));
                    }
                    RequireSupport(support.CastRange > 0f && support.CastSeconds > 0f, "it needs a cast range and a cast time (something to interrupt).");
                    RequireSupport(support.KeepDistance >= 0f && support.CooldownSeconds >= 0f && support.BuffSeconds >= 0f, "no distances or times below nothing.");
                    RequireSupport(support.HealPercent > 0 || support.BuffDamagePercent > 0 || support.BuffSpeedPercent > 0, "its cast must heal or strengthen.");
                    RequireSupport(support.BuffDamagePercent >= 0 && support.BuffSpeedPercent >= 0, "a strengthening cannot weaken.");
                    RequireSupport(enemy.Boss == null && enemy.Ranged == null && enemy.Skirmisher == null && enemy.Guard == null, "an enemy fights one way: a support caster is only that.");
                }
                var race = enemy.Race;
                if (race == null) return;
                void Require(bool ok, string problem)
                {
                    if (!ok) throw new ArgumentException($"Enemy '{enemy.Name}', race '{race.Id}': {problem}", nameof(config));
                }
                Require(!string.IsNullOrWhiteSpace(race.Id), "a race needs an id.");
                Require(!string.IsNullOrWhiteSpace(race.Name), "a race needs a name.");
                var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in race.TagDamage)
                {
                    Require(entry.Tag != null && _knownTags.Contains(entry.Tag), $"tag '{entry.Tag}' is not a known tag.");
                    Require(tags.Add(entry.Tag), $"tag '{entry.Tag}' is listed twice.");
                    Require(entry.Percent >= 0, $"tag '{entry.Tag}' takes {entry.Percent}%: it must be 0 or more.");
                }
                Require(race.BodyWidth > 0f && race.BodyHeight > 0f && race.BodyLength > 0f, "its body shape must be bigger than nothing.");
            }
            foreach (var gate in config.Gates ?? Array.Empty<GateDefinition>())
                foreach (var room in gate.Rooms)
                    foreach (var spawn in room.Spawns)
                        Check(spawn.Enemy);
            foreach (var elite in config.Elites ?? Array.Empty<EliteDefinition>())
                if (elite?.BasedOn != null && elite.BasedOn.Boss == null) Check(elite.Enemy); // ticket 68: it fights as its base does
        }

        public EnemyState GetEnemy(EnemyId id)
        {
            if (!_enemiesById.TryGetValue(id, out var e)) throw new ArgumentException($"{id} is not in the simulation.", nameof(id));
            return new EnemyState(e.Id, e.Definition, e.Position, e.Health, e.MaxHealth, e.GuardWear, e.GuardBrokenUntilTick, e.CastTargetId, e.BuffedUntilTick, e.Facing,
                e.BossAttack >= 0 ? e.Definition.Boss.Attacks[e.BossAttack] : null, e.AttackOrigin, e.AttackDirection,
                e.AttackLandsAtTick, e.Charging, e.Enraged, e.ChargeReach,
                e.Sweeping, e.BossAttack >= 0 && e.Definition.Boss.Attacks[e.BossAttack].Travels ? SweepTicks(e.Definition.Boss.Attacks[e.BossAttack]) : 0);
        }

        /// <summary>
        /// Advances one tick: queued world operations (modifier grants, granted XP, taught skills...)
        /// apply first, then loadout changes and stat points (so a point spent this tick already counts),
        /// then players dodge, release or keep charging, move and attack or use a skill, then
        /// projectiles fly, then enemies act (a perfect dodge while charging fires the charge there), then a
        /// running gate keeps everyone on its floor and applies its rules (rooms, checkpoints, revives). Players with no
        /// entry in <paramref name="commands"/> act as if given <see cref="PlayerCommand.None"/>.
        /// Players act first, so a dodge pressed on the tick a hit lands still counts, and a dodge
        /// cancels an attack windup.
        /// </summary>
        /// <summary>Optional: told when each part of a step ends, for timing (ticket 148). Null in play.</summary>
        public IStepObserver StepObserver { get; set; }

        public void Step(IReadOnlyDictionary<PlayerId, PlayerCommand> commands)
        {
            var observer = StepObserver;
            observer?.StepStarted();
            if (commands == null) throw new ArgumentNullException(nameof(commands));
            foreach (var id in commands.Keys)
                if (!_playersById.ContainsKey(id)) throw new ArgumentException($"Command for {id}, who is not in the simulation.", nameof(commands));

            _events.Clear();
            var tick = Tick + 1;

            ApplyPendingOperations(tick);
            NoteWhereEveryoneSetsOff();
            observer?.PhaseDone("operations");

            foreach (var player in _players)
            {
                if (!commands.TryGetValue(player.Id, out var cmd)) continue;
                if (cmd.AssignSkill.HasValue) TryAssignSkill(player, cmd.AssignSkill.Value, tick);
                if (cmd.UnequipSlot.HasValue) TryUnequip(player, cmd.UnequipSlot.Value, tick);
                if (cmd.EquipGearId != null) TryEquip(player, cmd.EquipGearId, tick);
                if (cmd.ChangeLook.HasValue) TryChangeLook(player, cmd.ChangeLook.Value, tick);
                if (cmd.ChooseSpecialtyId != null) TryChooseSpecialty(player, cmd.ChooseSpecialtyId, tick);
                if (cmd.AllocateStat.HasValue) TryAllocateStat(player, cmd.AllocateStat.Value, tick);
                if (cmd.Respawn) TryRespawn(player, tick);
                if (cmd.SetReady.HasValue) TrySetReady(player, cmd.SetReady.Value, tick);
            }

            foreach (var player in _players)
            {
                if (!player.IsAlive) continue;
                commands.TryGetValue(player.Id, out var cmd);
                player.Aim = cmd.HasAim ? cmd.AimDirection : (Vec3?)null;
                player.AimRise = cmd.HasAim ? cmd.AimRise : 0f;
                if (cmd.SellItemId != null && !TryCampVote(player, cmd.SellItemId, tick) && !TryDrink(player, cmd.SellItemId, tick) && !TryBuy(player, cmd.SellItemId) && !TryRepair(player, cmd.SellItemId) && !TryMine(player, cmd.SellItemId, tick) && !TryGather(player, cmd.SellItemId, tick) && !TryStorageCommand(player, cmd.SellItemId) && !TryScrollCommand(player, cmd.SellItemId, tick) && !TryFuseCommand(player, cmd.SellItemId, tick) && !TryCookCommand(player, cmd.SellItemId) && !TryMealVote(player, cmd.SellItemId, tick) && !TryCraftCommand(player, cmd.SellItemId, tick) && !TryReadPage(player, cmd.SellItemId) && !TryOpenChest(player, cmd.SellItemId, tick)) TrySell(player, cmd.SellItemId, tick);
                player.Sprinting = false;

                // No fighting from the saddle (ticket 42): starting an attack, a skill or a dodge puts the rider on foot first.
                if (player.Mounted && (cmd.LightAttack || cmd.HeavyAttack || cmd.Dodge || cmd.UseSkillSlot.HasValue)) Dismount(player, tick);
                else if (cmd.ToggleMount) TryToggleMount(player, tick);

                if (cmd.Dodge && !player.IsAirborne) TryDodge(player, cmd, tick); // a dodge keeps any charge going

                // Letting go of the key fires the charge, even mid-dash.
                if (player.IsCharging && !cmd.IsSkillHeld(player.Charge.Slot)) ReleaseCharge(player, tick);

                if (player.IsDodging(tick))
                {
                    player.Position += player.DodgeDirection * (_config.Dodge.Distance / _dodgeTicks);
                    continue; // no steering or attacking mid-dash
                }

                if (player.IsWindingUp)
                {
                    if (tick >= player.PendingAttackLandsAtTick)
                    {
                        player.PendingAttackLandsAtTick = 0;
                        SwingAttack(player, player.PendingAttack, tick);
                    }
                    continue; // committed: no steering or new attacks until it swings
                }

                if (player.IsCharging)
                {
                    MovePlayer(player, cmd, _config.ChargeMoveSpeedPercent / 100f);
                    continue; // charging: slowed, no attacks or other skills
                }

                if (cmd.Jump && !IsFlying(player)) TryJump(player, tick); // a flyer's jump key climbs instead (ticket 90)
                // Sprint while held, except just after an attack or skill has started: fighting breaks the run.
                var sprinting = cmd.Sprint && tick >= player.SprintResumesAtTick && !player.Mounted;
                MovePlayer(player, cmd, sprinting ? _config.SprintSpeedPercent / 100f : 1f);
                player.Sprinting = sprinting && TryGetMoveDirection(cmd, out _, out _);
                if (IsFlying(player)) Fly(player, cmd.Climb); // ticket 90
                if (player.IsAirborne) continue; // no attacks or skills in the air (a jump keeps its run-up)
                var eventsBefore = _events.Count;
                if (cmd.UseSkillSlot.HasValue && TryUseSkill(player, cmd.UseSkillSlot.Value, cmd.IsSkillHeld(cmd.UseSkillSlot.Value), tick)) { }
                else if (cmd.HeavyAttack) TryStartAttack(player, AttackKind.Heavy, tick);
                else if (cmd.LightAttack) TryStartAttack(player, AttackKind.Light, tick);
                if (StartedFighting(player, eventsBefore))
                {
                    player.Sprinting = false;
                    player.SprintResumesAtTick = tick + SprintPauseTicks;
                }
            }

            observer?.PhaseDone("players");
            foreach (var player in _players)
            {
                UpdateJump(player, tick);
                UpdateRestfulHealing(player, tick); // the koala's perk (ticket 81)
            }
            UpdatePulls(tick); // a siren's song (ticket 98)
            UpdateHazards(tick); // sickness clouds and puddles (ticket 96)
            UpdateTraps(tick); // floor traps (ticket 76)
            UpdateProjectiles(tick);
            UpdateEnemyShots(tick); // ticket 64
            UpdateSummons(tick);
            observer?.PhaseDone("projectiles and hazards");

            foreach (var enemy in _enemies)
                if (enemy.Health > 0) UpdateEnemy(enemy, tick);
            ApplyEnrages(tick);
            observer?.PhaseDone("enemies");

            SettleOnGround();
            observer?.PhaseDone("ground");
            DismountWhereRidingEnds(tick);
            observer?.PhaseDone("dismount");
            FindGates(tick);
            observer?.PhaseDone("find gates");
            UpdateLeaks(tick);
            observer?.PhaseDone("leaks");
            UpdateGate(tick);
            observer?.PhaseDone("gate");
            UpdateRanks(tick);
            observer?.PhaseDone("ranks");
            UpdateRecovery();
            observer?.PhaseDone("recovery");
            UpdateMap(tick);
            observer?.PhaseDone("map");
            AdvanceDayClock();
            UpdateStory(tick);
            observer?.PhaseDone("story");

            Tick = tick;
        }

        private ResolvedAttack Resolve(AttackKind kind, AttackDefinition definition) => new ResolvedAttack
        {
            Kind = kind,
            Definition = definition,
            WindupTicks = SecondsToTicks(definition.WindupSeconds),
            CooldownTicks = SecondsToTicks(definition.CooldownSeconds),
            MinCos = HalfAngleCos(definition.ArcDegrees),
        };

        /// <summary>Cosine of half a cone's total width: a direction is inside if its cosine to the centre is at least this.</summary>
        private static float HalfAngleCos(float coneDegrees) => MathF.Cos(coneDegrees * 0.5f * MathF.PI / 180f);

        private int SecondsToTicks(float seconds) =>
            // Round up to whole ticks, but not when float error leaves a hair over a whole number (0.1 * 60 = 6.0000005).
            Math.Max(0, (int)MathF.Ceiling(seconds * _config.TickRate - Epsilon));

        private Player FindPlayer(PlayerId id) =>
            _playersById.TryGetValue(id, out var p) ? p : throw new ArgumentException($"{id} is not in the simulation.", nameof(id));


        private static Vec3 Flat(Vec3 v) => new Vec3(v.X, 0f, v.Z);
    }
}
