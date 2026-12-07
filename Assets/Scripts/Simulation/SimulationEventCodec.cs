using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Events as bytes, so a host can send what happened on its ticks to clients for presentation.
    /// Skills and gear travel by id and resolve to the receiving side's own definitions (both run the
    /// same build); modifiers travel in full, as in snapshots. Bytes that cannot be read, or that name a
    /// skill the receiver does not have, are rejected with an <see cref="ArgumentException"/>.
    /// </summary>
    public static class SimulationEventCodec
    {
        // Wire codes. Never renumber: add new events at the end.
        private enum Code : byte
        {
            AttackPerformed = 1, AttackWindupStarted, DamageDealt, DodgePerformed, EnemyAttackStarted, PlayerDamaged,
            AttackDodged, PlayerDefeated, XpGained, PlayerLeveledUp, StatPointAllocated, SkillUsed, SkillChargeStarted,
            SkillChargeUnlocked, SkillSlotChanged, ModifierGranted, ModifierRevoked, SkillUnlocked, Explosion,
            ProjectileEnded, EnemyDefeated,
            RoomEntered, RoomCleared, CheckpointActivated, PlayerRevived, GateWiped, GateRestarted, GateCleared,
            BossAttackStarted, BossEnraged, GateRewardGranted,
            ReadyChanged, ReturnedToHub, StorySceneStarted,
            PlayerJumped, AttackJumped,
            ItemSold,
            GearEquipped, GearUnequipped,
            GateFound,
            LookChanged,
            MountChanged, MountGranted,
            RankPromoted,
            SpecialtyUnlocked, SpecialtyChosen,
            PlayerHealed,
            SummonAppeared, SummonDamaged, SummonEnded,
            RaidShieldRaised, RaidCrystalsRegrew, RaidShieldBroken, RaidFinalPhase, RaidShelterMarked, RaidBlastLanded,
            EnemyCastStarted, EnemyHealed, EnemyBuffed,
            FloorChanged, CampMade,
            FusionAttempted, ItemCrafted,
            PetJoined, PetLeveledUp, SideQuestChanged, FerryCrossed,
            AnimalProduceTaken, WareBought, PurchaseRefused,
        }

        // What a reward is, in GateRewardGranted.
        private const byte NoReward = 0, ModifierReward = 1, GearReward = 2, ScrollReward = 3;

        public static byte[] Encode(IEnumerable<SimulationEvent> events)
        {
            var list = events as IReadOnlyCollection<SimulationEvent> ?? events.ToList();
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write(list.Count);
            foreach (var e in list) Write(w, e);
            w.Flush();
            return stream.ToArray();
        }

        public static List<SimulationEvent> Decode(byte[] bytes, SimulationConfig config)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            try
            {
                using var r = new BinaryReader(new MemoryStream(bytes));
                var count = r.ReadInt32();
                if (count < 0 || count > bytes.Length) throw new FormatException("Impossible event count.");
                var events = new List<SimulationEvent>(count);
                for (var i = 0; i < count; i++) events.Add(Read(r, config));
                return events;
            }
            catch (Exception e) when (e is EndOfStreamException || e is IOException || e is FormatException)
            {
                throw new ArgumentException("Not a valid event list.", nameof(bytes), e);
            }
        }

        private static void Write(BinaryWriter w, SimulationEvent e)
        {
            switch (e)
            {
                case AttackPerformed a:
                    Head(w, Code.AttackPerformed, e); w.Write(a.Player.Value); w.Write((byte)a.Kind);
                    SimulationWorld.WriteNullable(w, a.Weapon?.Id); w.Write(a.Range); w.Write(a.Radius);
                    break;
                case AttackWindupStarted a:
                    Head(w, Code.AttackWindupStarted, e); w.Write(a.Player.Value); w.Write((byte)a.Kind); w.Write(a.LandsAtTick);
                    break;
                case DamageDealt d:
                    Head(w, Code.DamageDealt, e); w.Write(d.Attacker.Value); w.Write(d.Target.Value); w.Write(d.Amount);
                    w.Write(d.RemainingHealth); SimulationWorld.WriteNullable(w, d.Skill?.Id); w.Write(d.IsSecondary); w.Write(d.RacePercent); w.Write(d.Blocked); w.Write(d.BrokeGuard); w.Write(d.InterruptedCast);
                    break;
                case DodgePerformed d:
                    Head(w, Code.DodgePerformed, e); w.Write(d.Player.Value);
                    break;
                case EnemyAttackStarted a:
                    Head(w, Code.EnemyAttackStarted, e); w.Write(a.Enemy.Value); w.Write(a.Target.Value); w.Write(a.LandsAtTick);
                    break;
                case PlayerDamaged d:
                    Head(w, Code.PlayerDamaged, e); w.Write(d.Attacker.Value); w.Write(d.Target.Value); w.Write(d.Amount); w.Write(d.RemainingHealth);
                    break;
                case AttackDodged a:
                    Head(w, Code.AttackDodged, e); w.Write(a.Attacker.Value); w.Write(a.Player.Value);
                    break;
                case PlayerDefeated d:
                    Head(w, Code.PlayerDefeated, e); w.Write(d.Player.Value); w.Write(d.DefeatedBy.Value);
                    break;
                case XpGained x:
                    Head(w, Code.XpGained, e); w.Write(x.Player.Value); w.Write(x.Amount); w.Write(x.Source.HasValue);
                    if (x.Source.HasValue) w.Write(x.Source.Value.Value);
                    break;
                case PlayerLeveledUp l:
                    Head(w, Code.PlayerLeveledUp, e); w.Write(l.Player.Value); w.Write(l.NewLevel); w.Write(l.StatPointsGranted);
                    break;
                case StatPointAllocated s:
                    Head(w, Code.StatPointAllocated, e); w.Write(s.Player.Value); w.Write((byte)s.Stat); w.Write(s.NewValue);
                    break;
                case SkillUsed s:
                    Head(w, Code.SkillUsed, e); w.Write(s.Player.Value); w.Write(s.Skill.Id); w.Write(s.Slot); w.Write(s.Range);
                    w.Write(s.Radius); w.Write(s.ChargeFraction); w.Write(s.IsCounter);
                    break;
                case SkillChargeStarted s:
                    Head(w, Code.SkillChargeStarted, e); w.Write(s.Player.Value); w.Write(s.Skill.Id); w.Write(s.Slot);
                    break;
                case SkillChargeUnlocked s:
                    Head(w, Code.SkillChargeUnlocked, e); w.Write(s.Player.Value); w.Write(s.Skill.Id);
                    break;
                case SkillSlotChanged s:
                    Head(w, Code.SkillSlotChanged, e); w.Write(s.Player.Value); w.Write(s.Slot); SimulationWorld.WriteNullable(w, s.Skill?.Id);
                    break;
                case ModifierGranted m:
                    Head(w, Code.ModifierGranted, e); w.Write(m.Player.Value); SimulationWorld.WriteModifier(w, m.Modifier);
                    break;
                case ModifierRevoked m:
                    Head(w, Code.ModifierRevoked, e); w.Write(m.Player.Value); SimulationWorld.WriteNullable(w, m.ModifierId);
                    break;
                case SkillUnlocked s:
                    Head(w, Code.SkillUnlocked, e); w.Write(s.Player.Value); w.Write(s.Skill.Id); w.Write(s.Slot ?? -1);
                    break;
                case Explosion x:
                    Head(w, Code.Explosion, e); w.Write(x.Player.Value); SimulationWorld.WriteNullable(w, x.Skill?.Id);
                    SimulationWorld.WriteVec(w, x.Position); w.Write(x.Radius);
                    break;
                case ProjectileEnded p:
                    Head(w, Code.ProjectileEnded, e); w.Write(p.Projectile); w.Write(p.HitEnemy); SimulationWorld.WriteVec(w, p.Position);
                    break;
                case EnemyDefeated d:
                    Head(w, Code.EnemyDefeated, e); w.Write(d.Enemy.Value); w.Write(d.DefeatedBy.Value);
                    break;
                case RoomEntered x:
                    Head(w, Code.RoomEntered, e); w.Write(x.Room);
                    break;
                case RoomCleared x:
                    Head(w, Code.RoomCleared, e); w.Write(x.Room);
                    break;
                case CheckpointActivated c:
                    Head(w, Code.CheckpointActivated, e); w.Write(c.Checkpoint); w.Write(c.Player.Value);
                    break;
                case PlayerRevived p:
                    Head(w, Code.PlayerRevived, e); w.Write(p.Player.Value); w.Write(p.Checkpoint); w.Write(p.RevivesLeft);
                    break;
                case GateWiped g:
                    Head(w, Code.GateWiped, e); w.Write(g.Checkpoint);
                    break;
                case CampMade c:
                    Head(w, Code.CampMade, e); w.Write(c.RationsUsed); w.Write(c.RationsNeeded); w.Write(c.KitCondition); w.Write(c.RestorePercent); w.Write(c.DamagePercent);
                    break;
                case FerryCrossed x:
                    Head(w, Code.FerryCrossed, e); w.Write(x.FerryId ?? ""); w.Write(x.ToHarbour);
                    break;
                case WareBought x:
                    Head(w, Code.WareBought, e); w.Write(x.Player.Value); w.Write(x.ShopId ?? ""); w.Write(x.ItemId ?? ""); w.Write(x.Gold);
                    break;
                case PurchaseRefused x:
                    Head(w, Code.PurchaseRefused, e); w.Write(x.Player.Value); w.Write(x.ShopId ?? ""); w.Write(x.ItemId ?? ""); w.Write((byte)x.Reason);
                    break;
                case AnimalProduceTaken x:
                    Head(w, Code.AnimalProduceTaken, e); w.Write(x.Player.Value); w.Write(x.Animal.Value); w.Write(x.MaterialId ?? ""); w.Write(x.Count);
                    break;
                case SideQuestChanged x:
                    Head(w, Code.SideQuestChanged, e); w.Write(x.QuestId ?? ""); w.Write(x.State);
                    break;
                case PetJoined x:
                    Head(w, Code.PetJoined, e); w.Write(x.Player.Value); w.Write(x.PetId ?? "");
                    break;
                case PetLeveledUp x:
                    Head(w, Code.PetLeveledUp, e); w.Write(x.Player.Value); w.Write(x.PetId ?? ""); w.Write(x.Level);
                    break;
                case ItemCrafted x:
                    Head(w, Code.ItemCrafted, e); w.Write(x.Player.Value); w.Write(x.RecipeId ?? ""); SimulationWorld.WriteNullable(w, x.GearId);
                    break;
                case FusionAttempted x:
                    Head(w, Code.FusionAttempted, e); w.Write(x.Player.Value); SimulationWorld.WriteNullable(w, x.ResultScrollId);
                    break;
                case FloorChanged f:
                    Head(w, Code.FloorChanged, e); w.Write(f.Floor);
                    break;
                case GateRestarted g:
                    Head(w, Code.GateRestarted, e); w.Write(g.Attempt);
                    break;
                case GateCleared g:
                    Head(w, Code.GateCleared, e); SimulationWorld.WriteNullable(w, g.GateId);
                    break;
                case BossAttackStarted b:
                    Head(w, Code.BossAttackStarted, e); w.Write(b.Enemy.Value); w.Write((byte)b.Kind); SimulationWorld.WriteVec(w, b.Origin);
                    SimulationWorld.WriteVec(w, b.Direction); w.Write(b.LandsAtTick);
                    break;
                case BossEnraged b:
                    Head(w, Code.BossEnraged, e); w.Write(b.Enemy.Value);
                    break;
                case ReadyChanged x:
                    Head(w, Code.ReadyChanged, e); w.Write(x.Player.Value); w.Write(x.Ready);
                    break;
                case PlayerJumped x:
                    Head(w, Code.PlayerJumped, e); w.Write(x.Player.Value);
                    break;
                case AttackJumped x:
                    Head(w, Code.AttackJumped, e); w.Write(x.Attacker.Value); w.Write(x.Player.Value);
                    break;
                case StorySceneStarted x:
                    Head(w, Code.StorySceneStarted, e); SimulationWorld.WriteNullable(w, x.SceneId);
                    break;
                case ReturnedToHub x:
                    Head(w, Code.ReturnedToHub, e); SimulationWorld.WriteNullable(w, x.GateId); w.Write(x.Cleared);
                    break;
                case GateRewardGranted g:
                    Head(w, Code.GateRewardGranted, e); w.Write(g.Player.Value);
                    switch (g.Reward)
                    {
                        case null: w.Write(NoReward); break;
                        case ModifierDefinition m: w.Write(ModifierReward); SimulationWorld.WriteModifier(w, m); break;
                        case GearDefinition gear: w.Write(GearReward); w.Write(gear.Id); break;
                        case ScrollDefinition scroll: w.Write(ScrollReward); w.Write(scroll.Id); break;
                        default: throw new NotSupportedException($"No encoding for a {g.Reward.GetType().Name} reward.");
                    }
                    w.Write(g.IsDuplicate);
                    w.Write(g.Source.HasValue);
                    if (g.Source.HasValue) w.Write(g.Source.Value.Value);
                    break;
                case ItemSold x:
                    Head(w, Code.ItemSold, e); w.Write(x.Player.Value); SimulationWorld.WriteNullable(w, x.ItemId);
                    SimulationWorld.WriteNullable(w, x.ShopId); w.Write(x.Gold);
                    break;
                case LookChanged x:
                    Head(w, Code.LookChanged, e); w.Write(x.Player.Value); w.Write(x.Look.Colour); w.Write((byte)x.Look.Build);
                    break;
                case GearEquipped x:
                    Head(w, Code.GearEquipped, e); w.Write(x.Player.Value); w.Write((byte)x.Slot); w.Write(x.GearId);
                    break;
                case GearUnequipped x:
                    Head(w, Code.GearUnequipped, e); w.Write(x.Player.Value); w.Write((byte)x.Slot); w.Write(x.GearId);
                    break;
                case GateFound x:
                    Head(w, Code.GateFound, e); SimulationWorld.WriteNullable(w, x.GateId); w.Write(x.Player.Value);
                    break;
                case MountChanged x:
                    Head(w, Code.MountChanged, e); w.Write(x.Player.Value); w.Write(x.Mounted);
                    break;
                case MountGranted x:
                    Head(w, Code.MountGranted, e); w.Write(x.Player.Value);
                    break;
                case RankPromoted x:
                    Head(w, Code.RankPromoted, e); SimulationWorld.WriteNullable(w, x.Rank); w.Write(x.Player.Value);
                    break;
                case SpecialtyUnlocked x:
                    Head(w, Code.SpecialtyUnlocked, e); w.Write(x.Player.Value); SimulationWorld.WriteNullable(w, x.ClassId); SimulationWorld.WriteNullable(w, x.Rank);
                    break;
                case SummonAppeared x:
                    Head(w, Code.SummonAppeared, e); w.Write(x.Summon); w.Write(x.Owner.Value); w.Write(x.Skill.Id); SimulationWorld.WriteVec(w, x.Position);
                    break;
                case SummonDamaged x:
                    Head(w, Code.SummonDamaged, e); w.Write(x.Summon); w.Write(x.Attacker.Value); w.Write(x.Amount); w.Write(x.RemainingHealth);
                    break;
                case SummonEnded x:
                    Head(w, Code.SummonEnded, e); w.Write(x.Summon); w.Write(x.Fell);
                    break;
                case PlayerHealed x:
                    Head(w, Code.PlayerHealed, e); w.Write(x.Player.Value); w.Write(x.Amount); w.Write(x.Health); w.Write(x.Healer.Value);
                    SimulationWorld.WriteNullable(w, x.Skill?.Id);
                    break;
                case SpecialtyChosen x:
                    Head(w, Code.SpecialtyChosen, e); w.Write(x.Player.Value); SimulationWorld.WriteNullable(w, x.SpecialtyId);
                    break;
                case RaidShieldRaised x:
                    Head(w, Code.RaidShieldRaised, e); w.Write(x.Boss.Value); w.Write(x.Crystals);
                    break;
                case RaidCrystalsRegrew x:
                    Head(w, Code.RaidCrystalsRegrew, e); w.Write(x.Count);
                    break;
                case RaidShieldBroken x:
                    Head(w, Code.RaidShieldBroken, e); w.Write(x.Boss.Value);
                    break;
                case RaidFinalPhase x:
                    Head(w, Code.RaidFinalPhase, e); w.Write(x.Boss.Value);
                    break;
                case RaidShelterMarked x:
                    Head(w, Code.RaidShelterMarked, e); w.Write(x.Boss.Value); SimulationWorld.WriteVec(w, x.Position); w.Write(x.Radius); w.Write(x.LandsAtTick);
                    break;
                case RaidBlastLanded x:
                    Head(w, Code.RaidBlastLanded, e); w.Write(x.Boss.Value); w.Write(x.Caught);
                    break;
                case EnemyCastStarted x:
                    Head(w, Code.EnemyCastStarted, e); w.Write(x.Caster.Value); w.Write(x.Target.Value); w.Write(x.LandsAtTick);
                    break;
                case EnemyHealed x:
                    Head(w, Code.EnemyHealed, e); w.Write(x.Caster.Value); w.Write(x.Target.Value); w.Write(x.Amount); w.Write(x.Health);
                    break;
                case EnemyBuffed x:
                    Head(w, Code.EnemyBuffed, e); w.Write(x.Caster.Value); w.Write(x.Target.Value); w.Write(x.UntilTick);
                    break;
                default:
                    throw new NotSupportedException($"No encoding for {e.GetType().Name}.");
            }
        }

        private static void Head(BinaryWriter w, Code code, SimulationEvent e)
        {
            w.Write((byte)code);
            w.Write(e.Tick);
        }

        private static SimulationEvent Read(BinaryReader r, SimulationConfig config)
        {
            var code = (Code)r.ReadByte();
            var tick = r.ReadInt32();
            PlayerId Player() => new PlayerId(r.ReadInt32());
            EnemyId Enemy() => new EnemyId(r.ReadInt32());
            SkillDefinition Skill() => SkillById(config, r.ReadString());
            SkillDefinition NullableSkill() => SimulationWorld.ReadNullable(r) is { } id ? SkillById(config, id) : null;
            AttackKind Kind() => (AttackKind)r.ReadByte();
            GearSlot Slot()
            {
                var slot = r.ReadByte();
                if (slot >= GearDefinition.SlotCount) throw new FormatException("Impossible gear slot.");
                return (GearSlot)slot;
            }

            switch (code)
            {
                case Code.AttackPerformed:
                {
                    var player = Player();
                    var kind = Kind();
                    return new AttackPerformed(tick, player, kind, NullableSkill(), r.ReadSingle(), r.ReadSingle());
                }
                case Code.AttackWindupStarted: return new AttackWindupStarted(tick, Player(), Kind(), r.ReadInt32());
                case Code.DamageDealt:
                {
                    var attacker = Player();
                    var target = Enemy();
                    var amount = r.ReadInt32();
                    var remaining = r.ReadInt32();
                    var skill = NullableSkill();
                    var secondary = r.ReadBoolean();
                    var racePercent = r.ReadInt32();
                    var blocked = r.ReadBoolean();
                    var brokeGuard = r.ReadBoolean();
                    return new DamageDealt(tick, attacker, target, amount, remaining, skill, secondary, racePercent, blocked, brokeGuard, r.ReadBoolean());
                }
                case Code.DodgePerformed: return new DodgePerformed(tick, Player());
                case Code.EnemyAttackStarted: return new EnemyAttackStarted(tick, Enemy(), Player(), r.ReadInt32());
                case Code.PlayerDamaged: return new PlayerDamaged(tick, Enemy(), Player(), r.ReadInt32(), r.ReadInt32());
                case Code.AttackDodged: return new AttackDodged(tick, Enemy(), Player());
                case Code.PlayerDefeated: return new PlayerDefeated(tick, Player(), Enemy());
                case Code.XpGained:
                {
                    var player = Player();
                    var amount = r.ReadInt32();
                    return new XpGained(tick, player, amount, r.ReadBoolean() ? Enemy() : (EnemyId?)null);
                }
                case Code.PlayerLeveledUp: return new PlayerLeveledUp(tick, Player(), r.ReadInt32(), r.ReadInt32());
                case Code.StatPointAllocated:
                {
                    var player = Player();
                    var stat = r.ReadByte();
                    if (stat >= PlayerStats.Count) throw new FormatException("Impossible stat.");
                    return new StatPointAllocated(tick, player, (Stat)stat, r.ReadInt32());
                }
                case Code.SkillUsed:
                    return new SkillUsed(tick, Player(), Skill(), r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadBoolean());
                case Code.SkillChargeStarted: return new SkillChargeStarted(tick, Player(), Skill(), r.ReadInt32());
                case Code.SkillChargeUnlocked: return new SkillChargeUnlocked(tick, Player(), Skill());
                case Code.SkillSlotChanged: return new SkillSlotChanged(tick, Player(), r.ReadInt32(), NullableSkill());
                case Code.ModifierGranted: return new ModifierGranted(tick, Player(), SimulationWorld.ReadModifier(r));
                case Code.ModifierRevoked: return new ModifierRevoked(tick, Player(), SimulationWorld.ReadNullable(r));
                case Code.SkillUnlocked:
                {
                    var player = Player();
                    var skill = Skill();
                    var slot = r.ReadInt32();
                    return new SkillUnlocked(tick, player, skill, slot >= 0 ? slot : (int?)null);
                }
                case Code.Explosion: return new Explosion(tick, Player(), NullableSkill(), SimulationWorld.ReadVec(r), r.ReadSingle());
                case Code.ProjectileEnded: return new ProjectileEnded(tick, r.ReadInt32(), r.ReadBoolean(), SimulationWorld.ReadVec(r));
                case Code.EnemyDefeated: return new EnemyDefeated(tick, Enemy(), Player());
                case Code.RoomEntered: return new RoomEntered(tick, r.ReadInt32());
                case Code.RoomCleared: return new RoomCleared(tick, r.ReadInt32());
                case Code.CheckpointActivated: return new CheckpointActivated(tick, r.ReadInt32(), Player());
                case Code.PlayerRevived: return new PlayerRevived(tick, Player(), r.ReadInt32(), r.ReadInt32());
                case Code.GateWiped: return new GateWiped(tick, r.ReadInt32());
                case Code.CampMade: return new CampMade(tick, r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
                case Code.FerryCrossed: return new FerryCrossed(tick, r.ReadString(), r.ReadBoolean());
                case Code.WareBought:
                {
                    var player = Player();
                    var shop = r.ReadString();
                    var item = r.ReadString();
                    return new WareBought(tick, player, shop, item, r.ReadInt32());
                }
                case Code.PurchaseRefused:
                {
                    var player = Player();
                    var shop = r.ReadString();
                    var item = r.ReadString();
                    return new PurchaseRefused(tick, player, shop, item, (PurchaseRefusal)r.ReadByte());
                }
                case Code.AnimalProduceTaken:
                {
                    var player = Player();
                    var animal = Enemy();
                    var material = r.ReadString();
                    return new AnimalProduceTaken(tick, player, animal, material, r.ReadInt32());
                }
                case Code.SideQuestChanged: return new SideQuestChanged(tick, r.ReadString(), r.ReadInt32());
                case Code.PetJoined: return new PetJoined(tick, Player(), r.ReadString());
                case Code.PetLeveledUp: return new PetLeveledUp(tick, Player(), r.ReadString(), r.ReadInt32());
                case Code.ItemCrafted: return new ItemCrafted(tick, Player(), r.ReadString(), SimulationWorld.ReadNullable(r));
                case Code.FusionAttempted: return new FusionAttempted(tick, Player(), SimulationWorld.ReadNullable(r));
                case Code.FloorChanged: return new FloorChanged(tick, r.ReadInt32());
                case Code.GateRestarted: return new GateRestarted(tick, r.ReadInt32());
                case Code.GateCleared: return new GateCleared(tick, SimulationWorld.ReadNullable(r));
                case Code.BossAttackStarted:
                {
                    var enemy = Enemy();
                    var kind = r.ReadByte();
                    if (kind > (byte)BossAttackKind.Charge) throw new FormatException("Unknown boss attack.");
                    return new BossAttackStarted(tick, enemy, (BossAttackKind)kind, SimulationWorld.ReadVec(r), SimulationWorld.ReadVec(r), r.ReadInt32());
                }
                case Code.BossEnraged: return new BossEnraged(tick, Enemy());
                case Code.ReadyChanged: return new ReadyChanged(tick, Player(), r.ReadBoolean());
                case Code.StorySceneStarted: return new StorySceneStarted(tick, SimulationWorld.ReadNullable(r));
                case Code.PlayerJumped: return new PlayerJumped(tick, Player());
                case Code.AttackJumped: return new AttackJumped(tick, Enemy(), Player());
                case Code.ReturnedToHub: return new ReturnedToHub(tick, SimulationWorld.ReadNullable(r), r.ReadBoolean());
                case Code.GateRewardGranted:
                {
                    var player = Player();
                    LootDefinition reward = r.ReadByte() switch
                    {
                        NoReward => null,
                        ModifierReward => SimulationWorld.ReadModifier(r),
                        GearReward => GearById(config, r.ReadString()),
                        ScrollReward => ScrollById(config, r.ReadString()),
                        _ => throw new FormatException("Unknown kind of reward."),
                    };
                    var duplicate = r.ReadBoolean();
                    return new GateRewardGranted(tick, player, reward, duplicate, r.ReadBoolean() ? Enemy() : (EnemyId?)null);
                }
                case Code.ItemSold:
                {
                    var player = Player();
                    return new ItemSold(tick, player, SimulationWorld.ReadNullable(r), SimulationWorld.ReadNullable(r), r.ReadInt32());
                }
                case Code.LookChanged:
                {
                    var player = Player();
                    return new LookChanged(tick, player, new CharacterLook(r.ReadByte(), (Build)r.ReadByte()));
                }
                case Code.GearEquipped:
                {
                    var player = Player();
                    var slot = Slot();
                    return new GearEquipped(tick, player, slot, GearById(config, r.ReadString()).Id);
                }
                case Code.GearUnequipped:
                {
                    var player = Player();
                    var slot = Slot();
                    return new GearUnequipped(tick, player, slot, GearById(config, r.ReadString()).Id);
                }
                case Code.GateFound:
                {
                    var gateId = SimulationWorld.ReadNullable(r);
                    return new GateFound(tick, gateId, Player());
                }
                case Code.MountChanged: return new MountChanged(tick, Player(), r.ReadBoolean());
                case Code.MountGranted: return new MountGranted(tick, Player());
                case Code.RankPromoted:
                {
                    var rank = SimulationWorld.ReadNullable(r);
                    return new RankPromoted(tick, rank, Player());
                }
                case Code.SpecialtyUnlocked:
                {
                    var player = Player();
                    var classId = SimulationWorld.ReadNullable(r);
                    return new SpecialtyUnlocked(tick, player, classId, SimulationWorld.ReadNullable(r));
                }
                case Code.SummonAppeared:
                {
                    var summon = r.ReadInt32();
                    var owner = Player();
                    var skill = Skill();
                    return new SummonAppeared(tick, summon, owner, skill, SimulationWorld.ReadVec(r));
                }
                case Code.SummonDamaged:
                {
                    var summon = r.ReadInt32();
                    var attacker = Enemy();
                    var amount = r.ReadInt32();
                    return new SummonDamaged(tick, summon, attacker, amount, r.ReadInt32());
                }
                case Code.SummonEnded:
                {
                    var summon = r.ReadInt32();
                    return new SummonEnded(tick, summon, r.ReadBoolean());
                }
                case Code.PlayerHealed:
                {
                    var player = Player();
                    var amount = r.ReadInt32();
                    var health = r.ReadInt32();
                    var healer = Player();
                    return new PlayerHealed(tick, player, amount, health, healer, NullableSkill());
                }
                case Code.SpecialtyChosen:
                {
                    var player = Player();
                    return new SpecialtyChosen(tick, player, SimulationWorld.ReadNullable(r));
                }
                case Code.RaidShieldRaised:
                {
                    var boss = Enemy();
                    return new RaidShieldRaised(tick, boss, r.ReadInt32());
                }
                case Code.RaidCrystalsRegrew: return new RaidCrystalsRegrew(tick, r.ReadInt32());
                case Code.RaidShieldBroken: return new RaidShieldBroken(tick, Enemy());
                case Code.RaidFinalPhase: return new RaidFinalPhase(tick, Enemy());
                case Code.RaidShelterMarked:
                {
                    var boss = Enemy();
                    var position = SimulationWorld.ReadVec(r);
                    var radius = r.ReadSingle();
                    return new RaidShelterMarked(tick, boss, position, radius, r.ReadInt32());
                }
                case Code.RaidBlastLanded:
                {
                    var boss = Enemy();
                    return new RaidBlastLanded(tick, boss, r.ReadInt32());
                }
                case Code.EnemyCastStarted:
                {
                    var caster = Enemy();
                    var target = Enemy();
                    return new EnemyCastStarted(tick, caster, target, r.ReadInt32());
                }
                case Code.EnemyHealed:
                {
                    var caster = Enemy();
                    var target = Enemy();
                    var amount = r.ReadInt32();
                    return new EnemyHealed(tick, caster, target, amount, r.ReadInt32());
                }
                case Code.EnemyBuffed:
                {
                    var caster = Enemy();
                    var target = Enemy();
                    return new EnemyBuffed(tick, caster, target, r.ReadInt32());
                }
                default: throw new FormatException($"Unknown event code {(byte)code}.");
            }
        }

        private static ScrollDefinition ScrollById(SimulationConfig config, string id) =>
            (config.Scrolls ?? Array.Empty<ScrollDefinition>()).FirstOrDefault(s => s != null && s.Id == id) ?? throw new FormatException($"Unknown scroll '{id}'.");

        private static GearDefinition GearById(SimulationConfig config, string id) =>
            (config.Gear ?? Array.Empty<GearDefinition>()).FirstOrDefault(g => g != null && g.Id == id) ?? throw new FormatException($"Unknown gear '{id}'.");

        private static SkillDefinition SkillById(SimulationConfig config, string id) =>
            config.FindSkill(id) ?? throw new FormatException($"Unknown skill '{id}'.");
    }
}
