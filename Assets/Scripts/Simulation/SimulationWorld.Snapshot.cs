using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Snapshots: the whole simulation state at a tick boundary, as bytes. The host sends one to a
    /// player joining or rejoining a gate, and to clients correcting their prediction. A world
    /// restored from a snapshot continues exactly as the original would, given the same commands.
    /// <para>
    /// Skills and gear are written by id and must exist in the restoring world's config (both sides
    /// run the same build). Enemy and modifier definitions are written in full. Queued operations are not
    /// included: they belong to the host, which applies them and sends the result in a later snapshot.
    /// </para>
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private static readonly byte[] SnapshotMagic = Encoding.ASCII.GetBytes("HSWB");

        public static SimulationWorld FromSnapshot(SimulationConfig config, byte[] snapshot)
        {
            var world = new SimulationWorld(config);
            world.RestoreSnapshot(snapshot);
            return world;
        }

        public byte[] CaptureSnapshot() => CaptureSnapshot(SnapshotInterest.Everything);

        /// <summary>
        /// A snapshot holding only what <paramref name="interest"/> includes (ticket 41). Everything else in the world
        /// is the same, so it restores as a whole world without the left-out players, enemies and projectiles.
        /// </summary>
        public byte[] CaptureSnapshot(SnapshotInterest interest)
        {
            interest ??= SnapshotInterest.Everything;
            var players = _players.Where(p => interest.Includes(p.Id)).ToList();
            var enemies = _enemies.Where(e => interest.Includes(e.Id)).ToList();
            var projectiles = _projectiles.Where(p => interest.IncludesProjectile(p.Id)).ToList();

            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write(SnapshotMagic);
            w.Write(Tick);
            w.Write(_nextEnemyId);
            w.Write(_nextProjectileId);

            // Definitions shared by several enemies, and per-use skill records shared by several
            // bolts, are written once and referred to by index, so the sharing survives a restore.
            // A boss's adds are in the table too (and referred to by index), so they stay shared after a restore.
            var enemyDefinitions = enemies.Select(e => e.Definition)
                .SelectMany(d => d.Boss == null ? new[] { d } : new[] { d }.Concat(d.Boss.EnrageAdds.Select(a => a.Enemy)))
                .Distinct().ToList();
            var resolvedSkills = projectiles.Select(p => p.Resolved).Distinct().ToList();

            w.Write(players.Count);
            foreach (var p in players) WritePlayer(w, p);

            w.Write(enemyDefinitions.Count);
            foreach (var d in enemyDefinitions) WriteEnemyDefinition(w, d, enemyDefinitions);
            w.Write(enemies.Count);
            foreach (var e in enemies)
            {
                w.Write(e.Id.Value);
                w.Write(enemyDefinitions.IndexOf(e.Definition));
                w.Write(e.WindupTicks);
                w.Write(e.AttackCooldownTicks);
                WriteVec(w, e.Position);
                w.Write(e.Health);
                w.Write(e.MaxHealth);
                w.Write(e.DamagePercent);
                w.Write(e.AttackReadyAtTick);
                w.Write(e.AttackLandsAtTick);
                w.Write(e.AttackTarget != null);
                if (e.AttackTarget != null) w.Write(e.AttackTarget.Id.Value);
                WriteVec(w, e.Facing);
                WriteNullable(w, e.LeakedFrom);
                w.Write(e.Home.HasValue);
                if (e.Home.HasValue) WriteVec(w, e.Home.Value);
                w.Write(e.Leash);
                w.Write(e.BossAttack);
                WriteVec(w, e.AttackOrigin);
                WriteVec(w, e.AttackDirection);
                w.Write(e.Charging);
                w.Write(e.ChargeTravelled);
                w.Write(e.ChargeReach);
                WriteIds(w, e.ChargeHit);
                w.Write(e.Sweeping);
                w.Write(e.BackingOff);
                w.Write(e.GuardWear);
                w.Write(e.GuardBrokenUntilTick);
                w.Write(e.CastTargetId);
                w.Write(e.BuffedUntilTick);
                w.Write(e.BuffDamagePercent);
                w.Write(e.BuffSpeedPercent);
                WriteIds(w, e.SweepHitSummons);
                w.Write(e.Enraged);
                w.Write(e.EnragePending);
                w.Write(e.AttackSummonId);
                w.Write(e.Breathing);
                w.Write(e.EnrageAtOverride);
                w.Write(e.BreathReadyAtTick);
                WriteVec(w, e.WanderGoal); // ticket 171
                w.Write(e.WanderAtTick);
            }

            w.Write(resolvedSkills.Count);
            foreach (var r in resolvedSkills)
            {
                w.Write(r.Definition.Id);
                w.Write(r.BaseDamage);
                w.Write(r.CooldownTicks);
                w.Write(r.Range);
                w.Write(r.Radius);
                w.Write(r.ProjectileCount);
                w.Write(r.SpreadDegrees);
                w.Write(r.ExplosionRadius);
                w.Write(r.ExplosionDamagePercent);
                WriteIds(w, r.DirectlyHit.Where(e => interest.Includes(e.Id)).Select(e => e.Id.Value));
                WriteIds(w, r.Burned.Where(e => interest.Includes(e.Id)).Select(e => e.Id.Value));
            }
            w.Write(projectiles.Count);
            foreach (var p in projectiles)
            {
                w.Write(p.Id);
                w.Write(p.Owner.Id.Value);
                w.Write(p.Skill.Id);
                w.Write(p.Damage);
                w.Write(p.Speed);
                w.Write(resolvedSkills.IndexOf(p.Resolved));
                WriteVec(w, p.Position);
                WriteVec(w, p.Direction);
                w.Write(p.Travelled);
                w.Write(p.LaunchTick);
            }

            WriteGate(w);
            w.Write(_clearedGates.Count);
            foreach (var id in _clearedGates) w.Write(id);
            w.Write(_clearCounts.Count);
            foreach (var pair in _clearCounts.OrderBy(p => p.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(_seenStoryScenes.Count);
            foreach (var id in _seenStoryScenes) w.Write(id);
            w.Write(_townPoints.Count);
            foreach (var pair in _townPoints) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(_ferryWaiting.Count);
            foreach (var pair in _ferryWaiting) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(_sideQuests.Count);
            foreach (var pair in _sideQuests.OrderBy(p => p.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(_foundGates.Count);
            foreach (var id in _foundGates) w.Write(id);
            w.Write(_openRegions.Count);
            foreach (var id in _openRegions) w.Write(id);
            w.Write(_worldRank);
            w.Write(_day);
            w.Write(TickOfDay);
            w.Write(_worldOwner.HasValue);
            if (_worldOwner.HasValue) w.Write(_worldOwner.Value.Value);
            WriteLeaks(w);
            WriteMap(w, interest.IncludesMapFog);
            WriteSummons(w);
            WriteEnemyShots(w); // ticket 64
            WriteHazards(w); // ticket 96
            WritePacks(w); // ticket 171
            WriteTownsfolk(w, interest); // ticket 171

            w.Flush();
            return stream.ToArray();
        }

        /// <summary>
        /// Replaces this world's whole state with the snapshot's. The snapshot is parsed completely
        /// before anything changes, so a malformed one throws and leaves the world as it was.
        /// </summary>
        public void RestoreSnapshot(byte[] snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            ParsedSnapshot parsed;
            try
            {
                parsed = Parse(snapshot);
            }
            catch (Exception e) when (e is EndOfStreamException || e is IOException || e is FormatException ||
                                      e is ArgumentException || e is KeyNotFoundException)
            {
                throw new ArgumentException("Not a valid world snapshot.", nameof(snapshot), e);
            }

            Tick = parsed.Tick;
            _nextEnemyId = parsed.NextEnemyId;
            _nextProjectileId = parsed.NextProjectileId;
            _players.Clear();
            _playersById.Clear();
            _playerIds.Clear();
            foreach (var p in parsed.Players)
            {
                _players.Add(p);
                _playersById.Add(p.Id, p);
                _playerIds.Add(p.Id);
            }
            _enemies.Clear();
            _enemiesById.Clear();
            _enemyIds.Clear();
            foreach (var e in parsed.Enemies)
            {
                _enemies.Add(e);
                _enemiesById.Add(e.Id, e);
                _enemyIds.Add(e.Id);
            }
            _projectiles.Clear();
            _projectiles.AddRange(parsed.Projectiles);
            _gate = parsed.Gate;
            _clearedGates.Clear();
            _clearedGates.AddRange(parsed.ClearedGates);
            _clearCounts.Clear();
            foreach (var pair in parsed.ClearCounts) _clearCounts[pair.Key] = pair.Value;
            _seenStoryScenes.Clear();
            _seenStoryScenes.AddRange(parsed.SeenStoryScenes);
            SetTownDevelopment(parsed.TownPoints);
            SetSideQuests(parsed.SideQuests);
            _ferryWaiting.Clear();
            foreach (var pair in parsed.FerryWaiting) _ferryWaiting[pair.Key] = pair.Value;
            _foundGates.Clear();
            _foundGates.AddRange(parsed.FoundGates);
            _openRegions.Clear();
            _openRegions.AddRange(parsed.OpenRegions);
            _worldRank = parsed.WorldRank;
            _day = parsed.Day;
            _tickOfDay = parsed.TickOfDay;
            _worldOwner = parsed.WorldOwner;
            RestoreLeaks(parsed.Leaks);
            ApplyMap(parsed.Map);
            _summons.Clear();
            _summons.AddRange(parsed.Summons);
            _nextSummonId = parsed.NextSummonId;
            _enemyShots.Clear();
            _enemyShots.AddRange(parsed.EnemyShots);
            _hazards.Clear();
            _hazards.AddRange(parsed.Hazards);
            _nextHazardId = parsed.NextHazardId;
            _nextEnemyShotId = parsed.NextEnemyShotId;
            RestorePacks(parsed.Packs);
            RestoreTownsfolk(parsed.NextTownspersonId, parsed.Townsfolk);
            _events.Clear();
            _pendingOperations.Clear();
        }

        // --- Writing ---------------------------------------------------------------------

        private void WritePlayer(BinaryWriter w, Player p)
        {
            w.Write(p.Id.Value);
            WriteVec(w, p.Position);
            WriteVec(w, p.Facing);
            w.Write(p.Health);
            w.Write(p.MaxHealth);
            w.Write(ManaOf(p));
            w.Write((int)p.LifeState);
            w.Write(p.Level);
            w.Write(p.Xp);
            w.Write(p.UnspentStatPoints);
            WriteInts(w, p.Stats);

            foreach (var skill in p.SkillSlots) WriteNullable(w, skill?.Id);
            w.Write(p.KnownSkills.Count);
            foreach (var skill in p.KnownSkills) w.Write(skill.Id);
            WriteTickTable(w, p.SkillReadyAtTick);
            WriteTickTable(w, p.SkillCooldownTicks);
            w.Write(p.Modifiers.Count);
            foreach (var m in p.Modifiers) WriteModifier(w, m);

            w.Write(p.Charge != null);
            if (p.Charge != null)
            {
                w.Write(p.Charge.Skill.Id);
                w.Write(p.Charge.Slot);
                w.Write(p.Charge.StartTick);
            }

            WriteInts(w, p.AttackReadyAtTick);
            w.Write((int)p.PendingAttack);
            w.Write(p.PendingAttackLandsAtTick);
            w.Write(p.DodgeReadyAtTick);
            w.Write(p.DodgeEndsAtTick);
            w.Write(p.InvulnerableUntilTick);
            WriteVec(w, p.DodgeDirection);
            w.Write(p.Away);
            w.Write(p.Ready);
            w.Write(p.JumpStartTick);
            w.Write(p.JumpHeightPercent);
            w.Write(p.Sprinting);
            w.Write(p.SprintResumesAtTick);
            WriteNullable(w, p.Class?.Id);
            w.Write(p.LastFightTick);
            w.Write(p.Gold);
            w.Write(p.Duplicates.Count);
            foreach (var d in p.Duplicates) w.Write(d.Id);
            w.Write(p.Scrolls.Count);
            foreach (var s in p.Scrolls) w.Write(s.Id);
            w.Write(p.Materials.Count);
            foreach (var pair in p.Materials.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(p.CampDamagePercent);
            foreach (var bonus in p.MealStats) w.Write(bonus);
            WriteNullable(w, p.MealName);
            w.Write(p.MealPercent);
            w.Write(p.PulledBy);
            w.Write(p.PulledUntilTick);
            w.Write(p.FoodStacks.Count);
            foreach (var pair in p.FoodStacks.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(p.CampKits.Count);
            foreach (var kit in p.CampKits) { w.Write(kit.Id); w.Write(kit.Condition); }
            w.Write(p.PotionReadyAtTick);
            w.Write(p.PotionStacks.Count);
            foreach (var pair in p.PotionStacks.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(p.GatheredAt.Count);
            foreach (var pair in p.GatheredAt.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(p.StoredMaterials.Count);
            foreach (var pair in p.StoredMaterials.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            w.Write(p.StoredGear.Count);
            foreach (var g in p.StoredGear) w.Write(g.Id);
            w.Write(p.Bag.Count);
            foreach (var g in p.Bag) w.Write(g.Id);
            foreach (var g in p.Worn) WriteNullable(w, g?.Id);
            WriteNullable(w, p.Name);
            w.Write(p.Look.Colour);
            w.Write((byte)p.Look.Build);
            w.Write(p.HasMount);
            w.Write(p.Mounted);
            w.Write((byte)p.HorseCoat);
            w.Write(p.Specialties.Count);
            foreach (var s in p.Specialties) w.Write(s.Id);
            w.Write(p.PassedTrials.Count);
            foreach (var rank in p.PassedTrials) w.Write(rank);
            w.Write(p.KnownGearRecipes.Count);
            foreach (var recipeId in p.KnownGearRecipes) w.Write(recipeId);
            w.Write(p.CraftCount);
            w.Write(p.KnownRecipes.Count);
            foreach (var recipeId in p.KnownRecipes) w.Write(recipeId);
            w.Write(p.MealsCooked);
            w.Write(p.FoundFusions.Count);
            foreach (var fusionId in p.FoundFusions) w.Write(fusionId);
            w.Write(p.QuestRewards.Count);
            foreach (var gateId in p.QuestRewards) w.Write(gateId);
            w.Write(p.Pets.Count);
            foreach (var pet in p.Pets) { w.Write(pet.Definition.Id); w.Write(pet.Xp); }
            WriteNullable(w, p.PetOutId);
        }

        private static void WriteEnemyDefinition(BinaryWriter w, EnemyDefinition d, List<EnemyDefinition> table)
        {
            WriteNullable(w, d.Name);
            w.Write(d.MaxHealth);
            w.Write(d.MoveSpeed);
            w.Write(d.StopDistance);
            w.Write(d.AttackDamage);
            w.Write(d.AttackRange);
            w.Write(d.AttackWindupSeconds);
            w.Write(d.AttackCooldownSeconds);
            w.Write(d.XpReward);
            w.Write(d.Height);
            WriteRace(w, d.Race);
            WriteNullable(w, d.Elite?.Id); // ticket 68: which elite, by id; its numbers are the ones above
            WriteNullable(w, d.Animal?.Id); // ticket 171: which wild animal, by id
            w.Write(d.Ranged != null);
            if (d.Ranged != null)
            {
                w.Write(d.Ranged.PreferredDistance);
                w.Write(d.Ranged.RetreatDistance);
                w.Write(d.Ranged.ShotSpeed);
                w.Write(d.Ranged.ShotRange);
                w.Write(d.Ranged.ShotRadius);
                w.Write(d.Ranged.JumpClearance);
                w.Write(d.Ranged.PuddleSeconds);
                w.Write(d.Ranged.PuddleRadius);
                w.Write(d.Ranged.PuddleDamagePerSecond);
            }
            w.Write(d.Skirmisher != null);
            if (d.Skirmisher != null)
            {
                w.Write(d.Skirmisher.CircleDistance);
                w.Write(d.Skirmisher.LungeDistance);
                w.Write(d.Skirmisher.LungeSpeed);
                w.Write(d.Skirmisher.BackOffDistance);
                w.Write(d.Skirmisher.CircleSeconds);
                w.Write(d.Skirmisher.DiveHeight);
            }
            w.Write(d.Breath != null);
            if (d.Breath != null)
            {
                w.Write(d.Breath.Range);
                w.Write(d.Breath.ArcDegrees);
                w.Write(d.Breath.Damage);
                w.Write(d.Breath.WindupSeconds);
                w.Write(d.Breath.CooldownSeconds);
            }
            w.Write(d.Burst != null);
            if (d.Burst != null)
            {
                w.Write(d.Burst.Radius);
                w.Write(d.Burst.WarnSeconds);
                w.Write(d.Burst.CloudSeconds);
                w.Write(d.Burst.DamagePerSecond);
            }
            w.Write(d.Siren != null);
            if (d.Siren != null)
            {
                w.Write(d.Siren.Range);
                w.Write(d.Siren.ArcDegrees);
                w.Write(d.Siren.PullSeconds);
                w.Write(d.Siren.PullSpeed);
                w.Write(d.Siren.KeepDistance);
            }
            w.Write(d.Guard != null);
            if (d.Guard != null)
            {
                w.Write(d.Guard.ArcDegrees);
                w.Write(d.Guard.BlockPercent);
                w.Write(d.Guard.BreakDamage);
                w.Write(d.Guard.BrokenSeconds);
                w.Write(d.Guard.TurnDegreesPerSecond);
            }
            w.Write(d.Support != null);
            if (d.Support != null)
            {
                w.Write(d.Support.KeepDistance);
                w.Write(d.Support.CastRange);
                w.Write(d.Support.CastSeconds);
                w.Write(d.Support.CooldownSeconds);
                w.Write(d.Support.HealPercent);
                w.Write(d.Support.BuffDamagePercent);
                w.Write(d.Support.BuffSpeedPercent);
                w.Write(d.Support.BuffSeconds);
            }
            w.Write(d.Boss != null);
            if (d.Boss == null) return;
            w.Write(d.Boss.TurnDegreesPerSecond);
            w.Write(d.Boss.EnrageAtHealthPercent);
            w.Write(d.Boss.EnragedTimePercent);
            w.Write(d.Boss.Attacks.Count);
            foreach (var a in d.Boss.Attacks)
            {
                w.Write((byte)a.Kind);
                w.Write(a.Damage);
                w.Write(a.WindupSeconds);
                w.Write(a.CooldownSeconds);
                w.Write(a.Range);
                w.Write(a.ArcDegrees);
                w.Write(a.Radius);
                w.Write(a.Speed);
                w.Write(a.SweepSeconds);
                w.Write(a.SweepClockwise);
            }
            w.Write(d.Boss.EnrageAdds.Count);
            foreach (var add in d.Boss.EnrageAdds)
            {
                if (add.Enemy.Boss != null) throw new InvalidOperationException("A boss's adds cannot be bosses.");
                w.Write(table.IndexOf(add.Enemy));
                WriteVec(w, add.OffsetFromCentre);
            }
        }

        /// <param name="withWornTag">False only to write a character as a game from before gear would (save format 3 and older).</param>
        internal static void WriteModifier(BinaryWriter w, ModifierDefinition m, bool withWornTag = true)
        {
            WriteNullable(w, m.Id);
            WriteNullable(w, m.Name);
            WriteNullable(w, m.Description);
            WriteNullable(w, m.AppliesToTag);
            WriteNullable(w, m.AppliesToSkillId);
            w.Write(m.DamagePercent);
            w.Write(m.CooldownPercent);
            w.Write(m.ManaCostPercent);
            w.Write(m.RangeAdd);
            w.Write(m.RadiusAdd);
            w.Write(m.ExtraProjectiles);
            w.Write(m.ProjectileSpreadDegrees);
            w.Write(m.ExplosionRadius);
            w.Write(m.ExplosionDamagePercent);
            if (withWornTag) WriteNullable(w, m.PerWornTag);
        }

        internal static void WriteVec(BinaryWriter w, Vec3 v)
        {
            w.Write(v.X);
            w.Write(v.Y);
            w.Write(v.Z);
        }

        private static void WriteInts(BinaryWriter w, int[] values)
        {
            w.Write(values.Length);
            foreach (var v in values) w.Write(v);
        }

        /// <summary>Sorted, so equal state always gives equal bytes.</summary>
        private static void WriteIds(BinaryWriter w, IEnumerable<int> ids)
        {
            var sorted = ids.OrderBy(i => i).ToArray();
            w.Write(sorted.Length);
            foreach (var id in sorted) w.Write(id);
        }

        /// <summary>Sorted by key, so equal state always gives equal bytes.</summary>
        private static void WriteTickTable(BinaryWriter w, Dictionary<string, int> table)
        {
            w.Write(table.Count);
            foreach (var pair in table.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                w.Write(pair.Key);
                w.Write(pair.Value);
            }
        }

        internal static void WriteNullable(BinaryWriter w, string value)
        {
            w.Write(value != null);
            if (value != null) w.Write(value);
        }

        // --- Reading ---------------------------------------------------------------------

        private sealed class ParsedSnapshot
        {
            public int Tick, NextEnemyId, NextProjectileId;
            public readonly List<Player> Players = new List<Player>();
            public readonly List<Enemy> Enemies = new List<Enemy>();
            public readonly List<Projectile> Projectiles = new List<Projectile>();
            public GateRun Gate;
            public readonly List<string> ClearedGates = new List<string>();
            public readonly Dictionary<string, int> ClearCounts = new Dictionary<string, int>();
            public readonly List<string> SeenStoryScenes = new List<string>();
            public readonly Dictionary<string, int> TownPoints = new Dictionary<string, int>();
            public readonly Dictionary<string, int> SideQuests = new Dictionary<string, int>();
            public readonly Dictionary<int, string> FerryWaiting = new Dictionary<int, string>();
            public readonly List<string> FoundGates = new List<string>();
            public readonly List<string> OpenRegions = new List<string>();
            public ParsedMap Map;
            public int NextHazardId;
            public List<Hazard> Hazards;
            public int WorldRank;
            public int Day;
            public int TickOfDay;
            public PlayerId? WorldOwner;
            public readonly List<(string gate, bool filled, int nextTick)> Leaks = new List<(string, bool, int)>();
            public int NextSummonId = 1;
            public List<Summon> Summons = new List<Summon>();
            public int NextEnemyShotId = 1;
            public List<EnemyShot> EnemyShots = new List<EnemyShot>();
            public List<(string key, int generation, int site, bool filled, int nextTick)> Packs;
            public int NextTownspersonId = 1;
            public List<Townsperson> Townsfolk;
        }

        private ParsedSnapshot Parse(byte[] snapshot)
        {
            using var r = new BinaryReader(new MemoryStream(snapshot));
            if (!r.ReadBytes(SnapshotMagic.Length).SequenceEqual(SnapshotMagic)) throw new FormatException("Missing snapshot header.");

            var parsed = new ParsedSnapshot { Tick = r.ReadInt32(), NextEnemyId = r.ReadInt32(), NextProjectileId = r.ReadInt32() };
            var playersById = new Dictionary<int, Player>();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var p = ReadPlayer(r);
                parsed.Players.Add(p);
                playersById.Add(p.Id.Value, p);
            }

            var definitions = new List<EnemyDefinition>();
            var addsToResolve = new List<(BossDefinition boss, int index, Vec3 offset)>();
            for (int i = 0, n = ReadCount(r); i < n; i++) definitions.Add(ReadEnemyDefinition(r, addsToResolve));
            foreach (var (boss, index, offset) in addsToResolve)
            {
                if (index < 0 || index >= definitions.Count || definitions[index].Boss != null) throw new FormatException("A boss's add is not in the table.");
                boss.EnrageAdds.Add(new RoomSpawn(definitions[index], offset));
            }
            var enemiesById = new Dictionary<int, Enemy>();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var e = new Enemy
                {
                    Id = new EnemyId(r.ReadInt32()),
                    Definition = definitions[r.ReadInt32()],
                    WindupTicks = r.ReadInt32(),
                    AttackCooldownTicks = r.ReadInt32(),
                    Position = ReadVec(r),
                    Health = r.ReadInt32(),
                    MaxHealth = r.ReadInt32(),
                    DamagePercent = r.ReadInt32(),
                    AttackReadyAtTick = r.ReadInt32(),
                    AttackLandsAtTick = r.ReadInt32(),
                };
                if (r.ReadBoolean()) e.AttackTarget = playersById[r.ReadInt32()];
                e.Facing = ReadVec(r);
                e.LeakedFrom = ReadNullable(r);
                e.Home = r.ReadBoolean() ? ReadVec(r) : (Vec3?)null;
                e.Leash = r.ReadSingle();
                e.BossAttack = r.ReadInt32();
                if (e.BossAttack >= 0 && (e.Definition.Boss == null || e.BossAttack >= e.Definition.Boss.Attacks.Count)) throw new FormatException("A boss attack that does not exist.");
                e.AttackOrigin = ReadVec(r);
                e.AttackDirection = ReadVec(r);
                e.Charging = r.ReadBoolean();
                e.ChargeTravelled = r.ReadSingle();
                e.ChargeReach = r.ReadSingle();
                e.ChargeHit.AddRange(ReadIds(r));
                e.Sweeping = r.ReadBoolean();
                e.BackingOff = r.ReadBoolean();
                e.GuardWear = r.ReadInt32();
                e.GuardBrokenUntilTick = r.ReadInt32();
                e.CastTargetId = r.ReadInt32();
                e.BuffedUntilTick = r.ReadInt32();
                e.BuffDamagePercent = r.ReadInt32();
                e.BuffSpeedPercent = r.ReadInt32();
                e.SweepHitSummons.AddRange(ReadIds(r));
                e.Enraged = r.ReadBoolean();
                e.EnragePending = r.ReadBoolean();
                e.AttackSummonId = r.ReadInt32();
                e.Breathing = r.ReadBoolean();
                e.EnrageAtOverride = r.ReadInt32();
                e.BreathReadyAtTick = r.ReadInt32();
                e.WanderGoal = ReadVec(r);
                e.WanderAtTick = r.ReadInt32();
                parsed.Enemies.Add(e);
                enemiesById.Add(e.Id.Value, e);
            }

            var resolvedSkills = new List<ResolvedSkill>();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var resolved = new ResolvedSkill
                {
                    Definition = SkillById(r.ReadString()),
                    BaseDamage = r.ReadInt32(),
                    CooldownTicks = r.ReadInt32(),
                    Range = r.ReadSingle(),
                    Radius = r.ReadSingle(),
                    ProjectileCount = r.ReadInt32(),
                    SpreadDegrees = r.ReadSingle(),
                    ExplosionRadius = r.ReadSingle(),
                    ExplosionDamagePercent = r.ReadInt32(),
                };
                // Enemies despawned since the hit are simply gone from these sets.
                foreach (var id in ReadIds(r)) if (enemiesById.TryGetValue(id, out var e)) resolved.DirectlyHit.Add(e);
                foreach (var id in ReadIds(r)) if (enemiesById.TryGetValue(id, out var e)) resolved.Burned.Add(e);
                resolvedSkills.Add(resolved);
            }
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                parsed.Projectiles.Add(new Projectile
                {
                    Id = r.ReadInt32(),
                    Owner = playersById[r.ReadInt32()],
                    Skill = SkillById(r.ReadString()),
                    Damage = r.ReadInt32(),
                    Speed = r.ReadSingle(),
                    Resolved = resolvedSkills[r.ReadInt32()],
                    Position = ReadVec(r),
                    Direction = ReadVec(r),
                    Travelled = r.ReadSingle(),
                    LaunchTick = r.ReadInt32(),
                });
            }

            parsed.Gate = ReadGate(r);
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.ClearedGates.Add(r.ReadString());
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.ClearCounts[r.ReadString()] = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.SeenStoryScenes.Add(r.ReadString());
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.TownPoints[r.ReadString()] = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.FerryWaiting[r.ReadInt32()] = r.ReadString();
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.SideQuests[r.ReadString()] = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.FoundGates.Add(r.ReadString());
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.OpenRegions.Add(r.ReadString());
            parsed.WorldRank = r.ReadInt32();
            if (parsed.WorldRank < 0) throw new FormatException("Impossible world rank.");
            parsed.Day = r.ReadInt32();
            parsed.TickOfDay = r.ReadInt32();
            if (parsed.Day < 1 || parsed.TickOfDay < 0) throw new FormatException("Impossible time of day.");
            parsed.WorldOwner = r.ReadBoolean() ? new PlayerId(r.ReadInt32()) : (PlayerId?)null;
            for (int i = 0, n = ReadCount(r); i < n; i++) parsed.Leaks.Add((r.ReadString(), r.ReadBoolean(), r.ReadInt32()));
            parsed.Map = ReadMap(r);
            (parsed.NextSummonId, parsed.Summons) = ReadSummons(r, playersById);
            (parsed.NextEnemyShotId, parsed.EnemyShots) = ReadEnemyShots(r);
            (parsed.NextHazardId, parsed.Hazards) = ReadHazards(r, () => ReadCount(r));

            parsed.Packs = ReadPacks(r); // ticket 171
            (parsed.NextTownspersonId, parsed.Townsfolk) = ReadTownsfolk(r);
            if (r.BaseStream.Position != r.BaseStream.Length) throw new FormatException("Unexpected bytes after the snapshot.");
            return parsed;
        }

        private Player ReadPlayer(BinaryReader r)
        {
            var p = new Player
            {
                Id = new PlayerId(r.ReadInt32()),
                Position = ReadVec(r),
                Facing = ReadVec(r),
                Health = r.ReadInt32(),
                MaxHealth = r.ReadInt32(),
                Mana = r.ReadInt32(),
                LifeState = (PlayerLifeState)r.ReadInt32(),
                Level = r.ReadInt32(),
                Xp = r.ReadInt32(),
                UnspentStatPoints = r.ReadInt32(),
                Stats = ReadInts(r),
            };
            if (p.Stats.Length != PlayerStats.Count) throw new FormatException("Stat table has the wrong size.");

            for (var slot = 0; slot < SkillSlotCount; slot++)
            {
                var id = ReadNullable(r);
                p.SkillSlots[slot] = id == null ? null : SkillById(id);
            }
            for (int i = 0, n = ReadCount(r); i < n; i++) p.KnownSkills.Add(SkillById(r.ReadString()));
            ReadTickTable(r, p.SkillReadyAtTick);
            ReadTickTable(r, p.SkillCooldownTicks);
            for (int i = 0, n = ReadCount(r); i < n; i++) p.Modifiers.Add(ReadModifier(r));

            if (r.ReadBoolean())
                p.Charge = new ActiveCharge { Skill = SkillById(r.ReadString()), Slot = r.ReadInt32(), StartTick = r.ReadInt32() };

            var attackReady = ReadInts(r);
            if (attackReady.Length != p.AttackReadyAtTick.Length) throw new FormatException("Attack cooldown table has the wrong size.");
            Array.Copy(attackReady, p.AttackReadyAtTick, attackReady.Length);
            p.PendingAttack = (AttackKind)r.ReadInt32();
            p.PendingAttackLandsAtTick = r.ReadInt32();
            p.DodgeReadyAtTick = r.ReadInt32();
            p.DodgeEndsAtTick = r.ReadInt32();
            p.InvulnerableUntilTick = r.ReadInt32();
            p.DodgeDirection = ReadVec(r);
            p.Away = r.ReadBoolean();
            p.Ready = r.ReadBoolean();
            p.JumpStartTick = r.ReadInt32();
            p.JumpHeightPercent = r.ReadInt32();
            p.Sprinting = r.ReadBoolean();
            p.SprintResumesAtTick = r.ReadInt32();
            var classId = ReadNullable(r);
            if (classId != null)
                p.Class = _config.ClassById(classId) ?? throw new FormatException($"The snapshot names class '{classId}', which this world does not have.");
            p.LastFightTick = r.ReadInt32();
            p.Gold = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var id = r.ReadString();
                p.Duplicates.Add(LootById(id) ?? throw new FormatException($"The snapshot names item '{id}', which no gate in this world drops."));
            }
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var scrollId = r.ReadString();
                p.Scrolls.Add(ScrollById(scrollId) ?? throw new FormatException($"The snapshot names scroll '{scrollId}', which this world does not have."));
            }
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var materialId = r.ReadString();
                var count = r.ReadInt32();
                if (MaterialById(materialId) == null || count <= 0) throw new FormatException($"The snapshot names material '{materialId}', which this world does not have.");
                p.Materials[materialId] = count;
            }
            p.CampDamagePercent = r.ReadInt32();
            for (var i = 0; i < p.MealStats.Length; i++) p.MealStats[i] = r.ReadInt32();
            p.MealName = ReadNullable(r);
            p.MealPercent = r.ReadInt32();
            p.PulledBy = r.ReadInt32();
            p.PulledUntilTick = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var foodId = r.ReadString();
                var count = r.ReadInt32();
                if (FoodById(foodId) == null || count <= 0) throw new FormatException($"The snapshot names food '{foodId}', which this world does not have.");
                p.FoodStacks[foodId] = count;
            }
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var kitId = r.ReadString();
                var condition = r.ReadInt32();
                if (CampingGearById(kitId) == null || condition < 0 || condition > NewKitCondition) throw new FormatException($"The snapshot names camping gear '{kitId}' it cannot use.");
                p.CampKits.Add(new CampKit { Id = kitId, Condition = condition });
            }
            p.PotionReadyAtTick = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var potionId = r.ReadString();
                var count = r.ReadInt32();
                if (PotionById(potionId) == null || count <= 0) throw new FormatException($"The snapshot names potion '{potionId}', which this world does not have.");
                p.PotionStacks[potionId] = count;
            }
            for (int i = 0, n = ReadCount(r); i < n; i++) p.GatheredAt[r.ReadString()] = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var materialId = r.ReadString();
                var count = r.ReadInt32();
                if (MaterialById(materialId) == null || count <= 0) throw new FormatException($"The snapshot names stored material '{materialId}', which this world does not have.");
                p.StoredMaterials[materialId] = count;
            }
            for (int i = 0, n = ReadCount(r); i < n; i++) p.StoredGear.Add(SnapshotGear(r.ReadString()));
            for (int i = 0, n = ReadCount(r); i < n; i++) p.Bag.Add(SnapshotGear(r.ReadString()));
            for (var slot = 0; slot < GearDefinition.SlotCount; slot++)
            {
                var id = ReadNullable(r);
                if (id == null) continue;
                var gear = SnapshotGear(id);
                if ((int)gear.Slot != slot || !p.Bag.Contains(gear)) throw new FormatException($"The snapshot wears '{id}' where it cannot be worn.");
                p.Worn[slot] = gear;
            }
            p.Name = HunterNames.Clean(ReadNullable(r));
            p.Look = new CharacterLook(r.ReadByte(), (Build)r.ReadByte());
            p.HasMount = r.ReadBoolean();
            p.Mounted = r.ReadBoolean();
            p.HorseCoat = r.ReadByte();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var specialtyId = r.ReadString();
                p.Specialties.Add(_config.SpecialtyById(specialtyId) ?? throw new FormatException($"The snapshot names specialty '{specialtyId}', which this game does not have."));
            }
            for (int i = 0, n = ReadCount(r); i < n; i++) p.PassedTrials.Add(r.ReadString());
            for (int i = 0, n = ReadCount(r); i < n; i++) p.KnownGearRecipes.Add(r.ReadString());
            p.CraftCount = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++) p.KnownRecipes.Add(r.ReadString());
            p.MealsCooked = r.ReadInt32();
            for (int i = 0, n = ReadCount(r); i < n; i++) p.FoundFusions.Add(r.ReadString());
            for (int i = 0, n = ReadCount(r); i < n; i++) p.QuestRewards.Add(r.ReadString());
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var petId = r.ReadString();
                var xp = r.ReadInt32();
                GivePet(p, _config.PetById(petId) ?? throw new FormatException($"The snapshot names pet '{petId}', which this world does not have."), xp);
            }
            p.PetOutId = ReadNullable(r);
            return p;
        }

        /// <summary>An enemy's race (ticket 63), written in full with each enemy type that has one.</summary>
        private static void WriteRace(BinaryWriter w, RaceDefinition race)
        {
            w.Write(race != null);
            if (race == null) return;
            WriteNullable(w, race.Id);
            WriteNullable(w, race.Name);
            w.Write(race.TagDamage.Count);
            foreach (var entry in race.TagDamage)
            {
                w.Write(entry.Tag ?? "");
                w.Write(entry.Percent);
            }
            w.Write(race.ColorR);
            w.Write(race.ColorG);
            w.Write(race.ColorB);
            w.Write(race.BodyWidth);
            w.Write(race.BodyHeight);
            w.Write(race.BodyLength);
        }

        private static RaceDefinition ReadRace(BinaryReader r)
        {
            if (!r.ReadBoolean()) return null;
            var race = new RaceDefinition { Id = ReadNullable(r), Name = ReadNullable(r) };
            for (int i = 0, n = ReadCount(r); i < n; i++) race.TagDamage.Add(new RaceTagDamage(r.ReadString(), r.ReadInt32()));
            race.ColorR = r.ReadSingle();
            race.ColorG = r.ReadSingle();
            race.ColorB = r.ReadSingle();
            race.BodyWidth = r.ReadSingle();
            race.BodyHeight = r.ReadSingle();
            race.BodyLength = r.ReadSingle();
            return race;
        }

        /// <param name="addsToResolve">A boss's adds name entries of the definitions table, which may come later; they are filled in once the table is read.</param>
        private EnemyDefinition ReadEnemyDefinition(BinaryReader r, List<(BossDefinition, int, Vec3)> addsToResolve)
        {
            var d = new EnemyDefinition
            {
                Name = ReadNullable(r),
                MaxHealth = r.ReadInt32(),
                MoveSpeed = r.ReadSingle(),
                StopDistance = r.ReadSingle(),
                AttackDamage = r.ReadInt32(),
                AttackRange = r.ReadSingle(),
                AttackWindupSeconds = r.ReadSingle(),
                AttackCooldownSeconds = r.ReadSingle(),
                XpReward = r.ReadInt32(),
                Height = r.ReadSingle(),
                Race = ReadRace(r),
            };
            var eliteId = ReadNullable(r);
            if (eliteId != null)
                d.Elite = EliteById(eliteId) ?? throw new FormatException($"The snapshot names elite '{eliteId}', which this world does not have.");
            var animalId = ReadNullable(r);
            if (animalId != null)
                d.Animal = (_config.Animals ?? Array.Empty<AnimalDefinition>()).FirstOrDefault(a => a != null && a.Id == animalId)
                           ?? throw new FormatException($"The snapshot names animal '{animalId}', which this world does not have.");
            if (r.ReadBoolean())
            {
                d.Ranged = new RangedAttackDefinition
                {
                    PreferredDistance = r.ReadSingle(), RetreatDistance = r.ReadSingle(), ShotSpeed = r.ReadSingle(),
                    ShotRange = r.ReadSingle(), ShotRadius = r.ReadSingle(), JumpClearance = r.ReadSingle(),
                    PuddleSeconds = r.ReadSingle(), PuddleRadius = r.ReadSingle(), PuddleDamagePerSecond = r.ReadInt32(),
                };
            }
            if (r.ReadBoolean())
            {
                d.Skirmisher = new SkirmisherDefinition
                {
                    CircleDistance = r.ReadSingle(), LungeDistance = r.ReadSingle(), LungeSpeed = r.ReadSingle(),
                    BackOffDistance = r.ReadSingle(), CircleSeconds = r.ReadSingle(), DiveHeight = r.ReadSingle(),
                };
            }
            if (r.ReadBoolean())
            {
                d.Breath = new BreathDefinition { Range = r.ReadSingle(), ArcDegrees = r.ReadSingle(), Damage = r.ReadInt32(), WindupSeconds = r.ReadSingle(), CooldownSeconds = r.ReadSingle() };
            }
            if (r.ReadBoolean())
            {
                d.Burst = new BurstDefinition { Radius = r.ReadSingle(), WarnSeconds = r.ReadSingle(), CloudSeconds = r.ReadSingle(), DamagePerSecond = r.ReadInt32() };
            }
            if (r.ReadBoolean())
            {
                d.Siren = new SirenDefinition
                {
                    Range = r.ReadSingle(), ArcDegrees = r.ReadSingle(), PullSeconds = r.ReadSingle(), PullSpeed = r.ReadSingle(), KeepDistance = r.ReadSingle(),
                };
            }
            if (r.ReadBoolean())
            {
                d.Guard = new GuardDefinition
                {
                    ArcDegrees = r.ReadSingle(), BlockPercent = r.ReadInt32(), BreakDamage = r.ReadInt32(),
                    BrokenSeconds = r.ReadSingle(), TurnDegreesPerSecond = r.ReadSingle(),
                };
            }
            if (r.ReadBoolean())
            {
                d.Support = new SupportDefinition
                {
                    KeepDistance = r.ReadSingle(), CastRange = r.ReadSingle(), CastSeconds = r.ReadSingle(), CooldownSeconds = r.ReadSingle(),
                    HealPercent = r.ReadInt32(), BuffDamagePercent = r.ReadInt32(), BuffSpeedPercent = r.ReadInt32(), BuffSeconds = r.ReadSingle(),
                };
            }
            if (!r.ReadBoolean()) return d;
            d.Boss = new BossDefinition
            {
                TurnDegreesPerSecond = r.ReadSingle(),
                EnrageAtHealthPercent = r.ReadInt32(),
                EnragedTimePercent = r.ReadInt32(),
            };
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var kind = r.ReadByte();
                if (kind > (byte)BossAttackKind.Charge) throw new FormatException("Unknown boss attack.");
                d.Boss.Attacks.Add(new BossAttackDefinition
                {
                    Kind = (BossAttackKind)kind, Damage = r.ReadInt32(), WindupSeconds = r.ReadSingle(), CooldownSeconds = r.ReadSingle(),
                    Range = r.ReadSingle(), ArcDegrees = r.ReadSingle(), Radius = r.ReadSingle(), Speed = r.ReadSingle(),
                    SweepSeconds = r.ReadSingle(), SweepClockwise = r.ReadBoolean(),
                });
            }
            for (int i = 0, n = ReadCount(r); i < n; i++) addsToResolve.Add((d.Boss, r.ReadInt32(), ReadVec(r)));
            return d;
        }

        private GearDefinition SnapshotGear(string id) =>
            GearById(id) ?? throw new FormatException($"The snapshot names gear '{id}', which this world does not have.");

        /// <param name="withWornTag">False only to read a character saved before gear (save format 3 and older).</param>
        internal static ModifierDefinition ReadModifier(BinaryReader r, bool withWornTag = true)
        {
            var m = ReadModifierNumbers(r);
            if (withWornTag) m.PerWornTag = ReadNullable(r);
            return m;
        }

        private static ModifierDefinition ReadModifierNumbers(BinaryReader r) => new ModifierDefinition
        {
            Id = ReadNullable(r),
            Name = ReadNullable(r),
            Description = ReadNullable(r),
            AppliesToTag = ReadNullable(r),
            AppliesToSkillId = ReadNullable(r),
            DamagePercent = r.ReadInt32(),
            CooldownPercent = r.ReadInt32(),
            ManaCostPercent = r.ReadInt32(),
            RangeAdd = r.ReadSingle(),
            RadiusAdd = r.ReadSingle(),
            ExtraProjectiles = r.ReadInt32(),
            ProjectileSpreadDegrees = r.ReadSingle(),
            ExplosionRadius = r.ReadSingle(),
            ExplosionDamagePercent = r.ReadInt32(),
        };

        private SkillDefinition SkillById(string id) =>
            _config.FindSkill(id) ?? throw new FormatException($"The snapshot names skill '{id}', which this world does not have.");

        internal static Vec3 ReadVec(BinaryReader r) => new Vec3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        /// <summary>A collection size, checked so a corrupt snapshot cannot ask for a huge allocation.</summary>
        private static int ReadCount(BinaryReader r)
        {
            var n = r.ReadInt32();
            if (n < 0 || n > r.BaseStream.Length) throw new FormatException("Impossible collection size.");
            return n;
        }

        private static int[] ReadInts(BinaryReader r)
        {
            var values = new int[ReadCount(r)];
            for (var i = 0; i < values.Length; i++) values[i] = r.ReadInt32();
            return values;
        }

        private static IEnumerable<int> ReadIds(BinaryReader r) => ReadInts(r);

        private static void ReadTickTable(BinaryReader r, Dictionary<string, int> table)
        {
            for (int i = 0, n = ReadCount(r); i < n; i++) table[r.ReadString()] = r.ReadInt32();
        }

        internal static string ReadNullable(BinaryReader r) => r.ReadBoolean() ? r.ReadString() : null;
    }
}
