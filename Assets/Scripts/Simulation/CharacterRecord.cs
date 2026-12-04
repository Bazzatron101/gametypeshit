using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// What a player keeps between sessions: level, XP, stats, known skills, the skill bar and
    /// modifiers. It lives in the player's own save and goes with them into a host's session
    /// (spec: "Characters live in each player's own save"). Position, health and cooldowns are
    /// not part of it: a character arrives fresh wherever it is brought in.
    /// <para>
    /// Skills are named by id and looked up in the game's content when the character is brought in.
    /// Modifiers are kept in full, as in snapshots. Gear is named by id, like skills (ticket 23).
    /// </para>
    /// </summary>
    public sealed partial class CharacterRecord
    {
        /// <summary>The hunter's name, chosen once when the character is made (ticket 28); null for a character made before names.</summary>
        public string Name;

        /// <summary>How the hunter looks (ticket 28): changeable later in the hub.</summary>
        public CharacterLook Look;

        /// <summary>The class chosen when the character was made, or null (a character from before classes).</summary>
        public string ClassId;


        /// <summary>The specialties picked (ticket 26), one per tier, lowest first. Permanent.</summary>
        public List<string> Specialties = new List<string>();

        /// <summary>The ranks whose class trial the character has passed (ticket 26), lowest first.</summary>
        public List<string> PassedTrials = new List<string>();

        public int Level = 1;
        public int Xp;
        public int UnspentStatPoints;

        /// <summary>One value per <see cref="Stat"/>, or null for the game's starting values.</summary>
        public int[] Stats;

        public List<string> KnownSkills = new List<string>();

        /// <summary>Skill id in each bar slot; null for an empty slot.</summary>
        public string[] SkillBar = new string[SimulationWorld.SkillSlotCount];

        public List<ModifierDefinition> Modifiers = new List<ModifierDefinition>();

        /// <summary>Gold from selling duplicates.</summary>
        public int Gold;

        /// <summary>Duplicates to sell, by item id, one entry per copy.</summary>
        public List<string> Duplicates = new List<string>();

        /// <summary>The gear recipes the character has found (ticket 145) and the crafts they have made (ticket 130).</summary>
        public List<string> KnownGearRecipes = new List<string>();
        public int CraftCount;

        /// <summary>The meal recipes the character has learned (ticket 134), and the servings they have cooked.</summary>
        public List<string> KnownRecipes = new List<string>();
        public int MealsCooked;

        /// <summary>The fusions the character has found (ticket 132), by id.</summary>
        public List<string> FoundFusions = new List<string>();

        /// <summary>The ids of the quest gates whose class scroll the character has had (ticket 115).</summary>
        public List<string> QuestRewards = new List<string>();

        /// <summary>Scrolls held, by id, one entry per scroll (ticket 113).</summary>
        public List<string> Scrolls = new List<string>();

        /// <summary>Crafting materials by id with how many (ticket 127).</summary>
        public Dictionary<string, int> Materials = new Dictionary<string, int>();

        /// <summary>Kept in a town chest (ticket 144): gear by id, and materials by id with how many.</summary>
        public List<string> StoredGear = new List<string>();

        /// <summary>When each gathering spot was last gathered, in ticks into the world (ticket 128).</summary>
        public Dictionary<string, int> GatheredAt = new Dictionary<string, int>();

        /// <summary>Potions held by id with how many (ticket 142).</summary>
        public Dictionary<string, int> Potions = new Dictionary<string, int>();

        /// <summary>Food held by id with how many, and the camping kits carried: their ids and conditions side by side (ticket 119).</summary>
        public Dictionary<string, int> Food = new Dictionary<string, int>();
        public List<string> CampKitIds = new List<string>();
        public List<int> CampKitConditions = new List<int>();
        public Dictionary<string, int> StoredMaterials = new Dictionary<string, int>();

        /// <summary>Every piece of gear the character has, by id, worn or not (ticket 23).</summary>
        public List<string> Gear = new List<string>();

        /// <summary>The id of the piece worn in each <see cref="GearSlot"/>; null for an empty slot.</summary>
        public string[] Worn = new string[GearDefinition.SlotCount];

        /// <summary>The character owns a mount (ticket 42): given at the D-rank promotion (ticket 25).</summary>
        public bool HasMount;

        /// <summary>The coat of the character's horse (ticket 156): 1 up, or 0 when they have not chosen one yet. Saved in format 20.</summary>
        public int HorseCoat;

        /// <summary>The pets the character has (ticket 157), by id, and the experience each has earned (the same order). Saved in format 21.</summary>
        public List<string> PetIds = new List<string>();
        public List<int> PetXp = new List<int>();

        /// <summary>The pet that is out, or null.</summary>
        public string PetOutId;

        /// <summary>
        /// True for a character that has never been played. Bringing one in gives exactly what a
        /// player with no save gets: level 1, starting stats, the starter skills on the bar.
        /// </summary>
        public bool IsNew;

        public static CharacterRecord New() => new CharacterRecord { IsNew = true };

        /// <summary>
        /// True when this character has more progress than <paramref name="other"/>: a higher level,
        /// or the same level with more XP. Used when two copies of one character meet (a returning
        /// guest's own save and the one the session kept) to keep the one that is ahead.
        /// </summary>
        public bool IsFurtherAlongThan(CharacterRecord other)
        {
            if (other == null || other.IsNew) return !IsNew;
            if (IsNew) return false;
            return Level != other.Level ? Level > other.Level : Xp > other.Xp;
        }
    }

    /// <summary>
    /// Characters as bytes, for save files and for sending a guest's character to a host. The
    /// format carries a version; bytes from a newer version of the game, or bytes that cannot be
    /// read, are rejected with an <see cref="ArgumentException"/> that says which.
    /// </summary>
    public static class CharacterCodec
    {
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("HSCH");

        /// <summary>Version 1: level, XP, unspent points, stats, known skills, bar, modifiers. Version 2: and the class. Version 3: and gold and duplicates. Version 4: and gear, and modifiers that count worn gear. Version 5: and the name and look. Version 6: and the mount. Version 7: and the specialty. Version 8: and the species. Version 9: and crafting materials. Version 10: and the town chest. Version 11: and when each gathering spot was last gathered. Version 12: and potions. Version 13: and food and camping kits. Version 14: and held scrolls. Version 15: and the quest rewards had. Version 16: and the fusions found. Version 17: and the recipes known and meals cooked. Version 18: and the gear recipes found and crafts made. Version 19: and no species (ticket 155: hunters are human; an older save's species is read and dropped). Version 20: and the horse's coat (ticket 156). Version 21: and the pets (ticket 157).</summary>
        public const byte Version = 21;

        public static byte[] Encode(CharacterRecord c) => Encode(c, Version);

        /// <summary>Writes a character as an older game would have (for tests of loading old saves).</summary>
        public static byte[] EncodeVersion1ForTests(CharacterRecord c) => Encode(c, 1);

        /// <summary>Writes a character as the game before gold did (for tests of loading old saves).</summary>
        public static byte[] EncodeVersion2ForTests(CharacterRecord c) => Encode(c, 2);

        /// <summary>Writes a character as the game before gear did (for tests of loading old saves).</summary>
        public static byte[] EncodeVersion3ForTests(CharacterRecord c) => Encode(c, 3);

        /// <summary>Writes a character as the game before names and looks did (for tests of loading old saves).</summary>
        public static byte[] EncodeVersion4ForTests(CharacterRecord c) => Encode(c, 4);

        /// <summary>Writes a character as the game before mounts did (for tests of loading old saves).</summary>
        public static byte[] EncodeVersion5ForTests(CharacterRecord c) => Encode(c, 5);

        /// <summary>Writes a character as the game before specialties did (for tests of loading old saves).</summary>
        public static byte[] EncodeVersion6ForTests(CharacterRecord c) => Encode(c, 6);

        /// <summary>Writes a character as the game before species did (for tests of loading old saves).</summary>
        public static byte[] EncodeVersion7ForTests(CharacterRecord c) => Encode(c, 7);

        /// <summary>Encodes as version 8 did, without materials, so tests can read an old save.</summary>
        public static byte[] EncodeVersion8ForTests(CharacterRecord c) => Encode(c, 8);

        /// <summary>Encodes as version 9 did, without the chest.</summary>
        public static byte[] EncodeVersion9ForTests(CharacterRecord c) => Encode(c, 9);

        /// <summary>Encodes as version 10 did, without gathering times.</summary>
        public static byte[] EncodeVersion10ForTests(CharacterRecord c) => Encode(c, 10);

        /// <summary>Encodes as version 11 did, without potions.</summary>
        public static byte[] EncodeVersion11ForTests(CharacterRecord c) => Encode(c, 11);

        /// <summary>Encodes as version 12 did, without food and camping kits.</summary>
        public static byte[] EncodeVersion12ForTests(CharacterRecord c) => Encode(c, 12);

        public static byte[] Encode(CharacterRecord c, byte version)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write(Magic);
            w.Write(version);
            if (version >= 2) SimulationWorld.WriteNullable(w, c.ClassId);
            w.Write(c.IsNew);
            w.Write(c.Level);
            w.Write(c.Xp);
            w.Write(c.UnspentStatPoints);
            var stats = c.Stats ?? Array.Empty<int>();
            w.Write(stats.Length);
            foreach (var value in stats) w.Write(value);
            w.Write(c.KnownSkills.Count);
            foreach (var id in c.KnownSkills) w.Write(id);
            w.Write(c.SkillBar.Length);
            foreach (var id in c.SkillBar) SimulationWorld.WriteNullable(w, id);
            w.Write(c.Modifiers.Count);
            foreach (var m in c.Modifiers) SimulationWorld.WriteModifier(w, m, withWornTag: version >= 4);
            if (version >= 3)
            {
                w.Write(c.Gold);
                w.Write(c.Duplicates.Count);
                foreach (var id in c.Duplicates) w.Write(id ?? "");
            }
            if (version >= 4)
            {
                w.Write(c.Gear.Count);
                foreach (var id in c.Gear) w.Write(id ?? "");
                var worn = c.Worn ?? new string[GearDefinition.SlotCount];
                w.Write(worn.Length);
                foreach (var id in worn) SimulationWorld.WriteNullable(w, id);
            }
            if (version >= 5)
            {
                SimulationWorld.WriteNullable(w, c.Name);
                w.Write(c.Look.Colour);
                w.Write((byte)c.Look.Build);
            }
            if (version >= 6) w.Write(c.HasMount);
            if (version >= 7)
            {
                w.Write(c.Specialties.Count);
                foreach (var id in c.Specialties) w.Write(id ?? "");
                w.Write(c.PassedTrials.Count);
                foreach (var rank in c.PassedTrials) w.Write(rank ?? "");
            }
            if (version >= 8 && version < 19) SimulationWorld.WriteNullable(w, null); // the species went in version 19 (ticket 155)
            if (version >= 9)
            {
                w.Write(c.Materials.Count);
                foreach (var pair in c.Materials.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            }
            if (version >= 13)
            {
                w.Write(c.Food.Count);
                foreach (var pair in c.Food.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
                w.Write(c.CampKitIds.Count);
                for (var i = 0; i < c.CampKitIds.Count; i++) { w.Write(c.CampKitIds[i]); w.Write(i < c.CampKitConditions.Count ? c.CampKitConditions[i] : 100); }
            }
            if (version >= 12)
            {
                w.Write(c.Potions.Count);
                foreach (var pair in c.Potions.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            }
            if (version >= 11)
            {
                w.Write(c.GatheredAt.Count);
                foreach (var pair in c.GatheredAt.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            }
            if (version >= 10)
            {
                w.Write(c.StoredGear.Count);
                foreach (var id in c.StoredGear) w.Write(id ?? "");
                w.Write(c.StoredMaterials.Count);
                foreach (var pair in c.StoredMaterials.OrderBy(m => m.Key, StringComparer.Ordinal)) { w.Write(pair.Key); w.Write(pair.Value); }
            }
            if (version >= 14)
            {
                w.Write(c.Scrolls.Count);
                foreach (var id in c.Scrolls) w.Write(id ?? "");
            }
            if (version >= 15)
            {
                w.Write(c.QuestRewards.Count);
                foreach (var id in c.QuestRewards) w.Write(id ?? "");
            }
            if (version >= 16)
            {
                w.Write(c.FoundFusions.Count);
                foreach (var id in c.FoundFusions) w.Write(id ?? "");
            }
            if (version >= 17)
            {
                w.Write(c.KnownRecipes.Count);
                foreach (var id in c.KnownRecipes) w.Write(id ?? "");
                w.Write(c.MealsCooked);
            }
            if (version >= 18)
            {
                w.Write(c.KnownGearRecipes.Count);
                foreach (var id in c.KnownGearRecipes) w.Write(id ?? "");
                w.Write(c.CraftCount);
            }
            if (version >= 20) w.Write((byte)c.HorseCoat);
            if (version >= 21)
            {
                w.Write(c.PetIds.Count);
                for (var i = 0; i < c.PetIds.Count; i++) { w.Write(c.PetIds[i] ?? ""); w.Write(i < c.PetXp.Count ? c.PetXp[i] : 0); }
                SimulationWorld.WriteNullable(w, c.PetOutId);
            }
            w.Flush();
            return stream.ToArray();
        }

        public static CharacterRecord Decode(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            try
            {
                using var r = new BinaryReader(new MemoryStream(bytes));
                var magic = r.ReadBytes(Magic.Length);
                for (var i = 0; i < Magic.Length; i++)
                    if (magic.Length != Magic.Length || magic[i] != Magic[i]) throw new FormatException("Not a character.");
                var version = r.ReadByte();
                if (version > Version)
                    throw new ArgumentException($"This character was saved by a newer version of the game (format {version}; this game reads up to {Version}).", nameof(bytes));
                if (version < 1) throw new FormatException("Unknown character format.");

                var classId = version >= 2 ? SimulationWorld.ReadNullable(r) : null;
                var c = new CharacterRecord
                {
                    ClassId = classId,
                    IsNew = r.ReadBoolean(),
                    Level = r.ReadInt32(),
                    Xp = r.ReadInt32(),
                    UnspentStatPoints = r.ReadInt32(),
                };
                var stats = new int[Count(r, bytes)];
                for (var i = 0; i < stats.Length; i++) stats[i] = r.ReadInt32();
                c.Stats = stats.Length > 0 ? stats : null;
                for (int i = 0, n = Count(r, bytes); i < n; i++) c.KnownSkills.Add(r.ReadString());
                c.SkillBar = new string[Count(r, bytes)];
                for (var i = 0; i < c.SkillBar.Length; i++) c.SkillBar[i] = SimulationWorld.ReadNullable(r);
                for (int i = 0, n = Count(r, bytes); i < n; i++) c.Modifiers.Add(SimulationWorld.ReadModifier(r, withWornTag: version >= 4));
                if (version >= 3)
                {
                    c.Gold = r.ReadInt32();
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.Duplicates.Add(r.ReadString());
                }
                if (version >= 4)
                {
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.Gear.Add(r.ReadString());
                    c.Worn = new string[Count(r, bytes)];
                    for (var i = 0; i < c.Worn.Length; i++) c.Worn[i] = SimulationWorld.ReadNullable(r);
                }
                if (version >= 5)
                {
                    c.Name = HunterNames.Clean(SimulationWorld.ReadNullable(r));
                    c.Look = new CharacterLook(r.ReadByte(), (Build)r.ReadByte());
                }
                if (version >= 6) c.HasMount = r.ReadBoolean();
                if (version >= 7)
                {
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.Specialties.Add(r.ReadString());
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.PassedTrials.Add(r.ReadString());
                }
                if (version >= 8 && version < 19) SimulationWorld.ReadNullable(r); // an older hunter loses its species (ticket 155)
                if (version >= 9)
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.Materials[r.ReadString()] = r.ReadInt32();
                if (version >= 13)
                {
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.Food[r.ReadString()] = r.ReadInt32();
                    for (int i = 0, n = Count(r, bytes); i < n; i++) { c.CampKitIds.Add(r.ReadString()); c.CampKitConditions.Add(r.ReadInt32()); }
                }
                if (version >= 12)
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.Potions[r.ReadString()] = r.ReadInt32();
                if (version >= 11)
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.GatheredAt[r.ReadString()] = r.ReadInt32();
                if (version >= 10)
                {
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.StoredGear.Add(r.ReadString());
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.StoredMaterials[r.ReadString()] = r.ReadInt32();
                }
                if (version >= 14)
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.Scrolls.Add(r.ReadString());
                if (version >= 15)
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.QuestRewards.Add(r.ReadString());
                if (version >= 16)
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.FoundFusions.Add(r.ReadString());
                if (version >= 17)
                {
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.KnownRecipes.Add(r.ReadString());
                    c.MealsCooked = r.ReadInt32();
                }
                if (version >= 18)
                {
                    for (int i = 0, n = Count(r, bytes); i < n; i++) c.KnownGearRecipes.Add(r.ReadString());
                    c.CraftCount = r.ReadInt32();
                }
                if (version >= 20) c.HorseCoat = r.ReadByte();
                if (version >= 21)
                {
                    for (int i = 0, n = Count(r, bytes); i < n; i++) { c.PetIds.Add(r.ReadString()); c.PetXp.Add(r.ReadInt32()); }
                    c.PetOutId = SimulationWorld.ReadNullable(r);
                }
                return c;
            }
            catch (Exception e) when (e is EndOfStreamException || e is IOException || e is FormatException)
            {
                throw new ArgumentException("Not a readable character.", nameof(bytes), e);
            }
        }

        /// <summary>A collection size, checked so damaged bytes cannot ask for a huge allocation.</summary>
        private static int Count(BinaryReader r, byte[] bytes)
        {
            var n = r.ReadInt32();
            if (n < 0 || n > bytes.Length) throw new FormatException("Impossible collection size.");
            return n;
        }
    }
}
