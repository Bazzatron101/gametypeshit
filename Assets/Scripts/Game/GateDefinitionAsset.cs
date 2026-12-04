using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// A gate: the way into a dungeon, as room pieces from the kit, entrance first, each paired with
    /// the encounter that waits in it (ticket 72). With no doorways the rooms run in a straight line in
    /// list order; with doorways they turn, branch and loop (ticket 73). The simulation only ever sees
    /// the plain <see cref="GateDefinition"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Gate Definition", fileName = "NewGate")]
    public sealed class GateDefinitionAsset : ScriptableObject
    {
        /// <summary>One room of a gate (ticket 72): a room piece and who waits in it, and how it joins the others (ticket 73).</summary>
        [Serializable]
        public struct RoomEntry
        {
            [Tooltip("The room's shape and checkpoint")] public RoomPieceAsset room;
            [Tooltip("Who waits in it. Empty for an empty room.")] public EncounterAsset encounter;
            [Tooltip("This room's name in the gate, for doorways to lead to (for example \"den\"). Unique in the gate.")] public string label;
            [Tooltip("Ways out of this room. List each way once, on either room. A gate with no doorways at all is a straight line, in list order.")]
            public DoorwayEntry[] doorways;
            [Tooltip("A quarter turn clockwise seen from above: its length runs east-west, and its enemies and checkpoint turn with it")] public bool turned;
            [Tooltip("A side room: a gate without a boss is cleared without it")] public bool sideRoom;

            public RoomEntry(RoomPieceAsset room, EncounterAsset encounter = null, string label = null, bool turned = false, bool sideRoom = false, params DoorwayEntry[] doorways)
            {
                this.room = room;
                this.encounter = encounter;
                this.label = label;
                this.turned = turned;
                this.sideRoom = sideRoom;
                this.doorways = doorways ?? new DoorwayEntry[0];
            }
        }

        /// <summary>A way out of a room into another (ticket 73).</summary>
        [Serializable]
        public struct DoorwayEntry
        {
            [Tooltip("Which side of this room it is in: north is away from the entrance, east is to the right going in")] public RoomSide side;
            [Tooltip("The label of the room it leads to")] public string to;
            [Tooltip("How far the other room's centre sits from this one's along that side, in metres (+ is east, or north). 0 lines them up.")] public float shift;
            [Min(0f), Tooltip("How wide the way through is, in metres. 0 for the usual 3 m.")] public float width;

            public DoorwayEntry(RoomSide side, string to, float shift = 0f, float width = 0f)
            {
                this.side = side;
                this.to = to;
                this.shift = shift;
                this.width = width;
            }
        }

        /// <summary>A raid's boss fight (ticket 29, ADR 0023): crystals that shield the boss, then a final phase of blasts only a shelter is safe from.</summary>
        [Serializable]
        public struct RaidSettings
        {
            [Tooltip("Makes this gate a raid: its boss room runs the phases below")] public bool isRaid;
            [Tooltip("What a crystal is (its health; it never moves or attacks). Must also be in the game content's enemies.")] public EnemyDefinitionAsset crystal;
            [Tooltip("Where crystals stand, from the boss room's centre, in the order they are used")] public Vector3[] crystalPlaces;
            [Min(1), Tooltip("One crystal for every this many players present (rounded up)")] public int playersPerCrystal;
            [Min(0.5f), Tooltip("Once the first crystal breaks, how long the rest have before the broken ones grow back")] public float crystalRegrowSeconds;
            [Range(1, 99), Tooltip("The final phase starts at this percentage of the boss's health")] public int shelterAtHealthPercent;
            [Min(0f), Tooltip("The first blast starts this long after the final phase begins")] public float firstShelterAfterSeconds;
            [Min(1f), Tooltip("From one blast landing to the next one starting")] public float shelterEverySeconds;
            [Min(0.5f), Tooltip("From the shelter being marked to the blast")] public float shelterWindupSeconds;
            [Min(1f), Tooltip("The shelter's radius: it must hold the whole party")] public float shelterRadius;
            [Range(1, 100), Tooltip("Outside the shelter, a player loses this percentage of their maximum health")] public int shelterDamagePercent;
            [Tooltip("Where the shelter is marked, from the boss room's centre, in turn")] public Vector3[] shelterPlaces;
        }

        [SerializeField, Tooltip("Stable id used in saves and over the network. Never change it once players have it.")] private string id = "new-gate";
        [SerializeField] private string displayName = "New Gate";
        [SerializeField, Tooltip("The guild rank this gate is licensed at (\"E\" to \"S\"): the board offers it once the host's world has that rank (ticket 25). Empty for any rank.")]
        private string rank = "";
        [SerializeField, Min(0), Tooltip("The level this gate is tuned to (ticket 116), inside its rank's band. 0 means the first level of its rank")] private int level;
        [SerializeField, TextArea(2, 6), Tooltip("What the gate board says about this gate, written as the guild's notice (ticket 20)")]
        private string intel = "[Guild notice for this gate: " + TextSceneAsset.Unwritten + "]";
        [SerializeField, Tooltip("In order from the entrance. The same piece or encounter may appear more than once.")] private RoomEntry[] roomEntries = new RoomEntry[0];

        /// <summary>A floor below the first (ticket 117): its own rooms, and where its stairs down are if it is not the last.</summary>
        [Serializable]
        public struct FloorEntry
        {
            [Tooltip("This floor's rooms, entrance first, like the gate's own")] public RoomEntry[] rooms;
            [Tooltip("The room (from 0) the stairs down are in. -1 for the last room. Unused on the last floor")] public int stairsRoom;
            [Tooltip("From that room's centre, in metres")] public Vector3 stairsOffset;
        }

        [Header("Shuffled gate (ticket 78)")]
        [SerializeField, Tooltip("A farming gate builds a new layout from the pieces below every run. Leave off for a story gate, whose rooms above stay fixed. A shuffled gate's own room list is not used.")] private bool shuffled;
        [SerializeField, Tooltip("The room the party arrives in")] private RoomEntry shuffleEntrance;
        [SerializeField, Tooltip("The last room, with the boss")] private RoomEntry shuffleBoss;
        [SerializeField, Tooltip("The rooms the middle and the side rooms are drawn from. The same one may come up twice.")] private RoomEntry[] shufflePool = new RoomEntry[0];
        [SerializeField, Min(3), Tooltip("How many rooms in all, entrance, boss and side rooms included")] private int shuffleMinRooms = 4;
        [SerializeField, Min(3)] private int shuffleMaxRooms = 6;
        [SerializeField, Min(0), Tooltip("Side rooms (dead ends) at most")] private int shuffleMaxBranches = 1;
        [SerializeField, Min(0), Tooltip("A checkpoint every this many rooms along the way through; 0 for none beyond the entrance's")] private int shuffleCheckpointEvery = 3;

        public bool Shuffled => shuffled;

        /// <summary>For editor tooling and tests (ticket 78): makes this a shuffled gate.</summary>
        public void SetShuffle(RoomEntry entrance, RoomEntry boss, RoomEntry[] pool, int minRooms, int maxRooms, int maxBranches, int checkpointEvery)
        {
            shuffled = true;
            shuffleEntrance = entrance;
            shuffleBoss = boss;
            shufflePool = pool ?? new RoomEntry[0];
            shuffleMinRooms = minRooms;
            shuffleMaxRooms = maxRooms;
            shuffleMaxBranches = maxBranches;
            shuffleCheckpointEvery = checkpointEvery;
        }

        [Header("Floors (ticket 117)")]
        [SerializeField, Tooltip("The first floor's stairs down: the room it is in (-1 for the last room), when the gate has floors below")] private int stairsRoom = -1;
        [SerializeField, Tooltip("From that room's centre, in metres")] private Vector3 stairsOffset;
        [SerializeField, Tooltip("The floors below the first, in order. Empty for a one-floor gate. The boss belongs on the last.")] private FloorEntry[] lowerFloors = new FloorEntry[0];

        // Before ticket 72 a gate was a list of room pieces that held their own enemies. Only "Hunter System/Split
        // Rooms Into Encounters" reads this, to turn it into room entries; the content check fails while any are left.
        [SerializeField, HideInInspector] private RoomPieceAsset[] rooms = new RoomPieceAsset[0];
        [SerializeField, Min(0), Tooltip("Solo: revives at the latest checkpoint before the gate starts again")] private int soloRevives = 3;
        [SerializeField, Min(0.5f), Tooltip("How close a player must come to a checkpoint to reach it, in metres")] private float checkpointRadius = 2f;
        [SerializeField, Min(0f), Tooltip("Co-op: seconds after the whole party is down before everyone returns at the latest checkpoint")] private float wipeDelaySeconds = 3f;
        [SerializeField, Tooltip("The clear reward: each player draws one they do not have yet")] private ModifierDefinitionAsset[] rewardPool = new ModifierDefinitionAsset[0];
        [SerializeField, Tooltip("Gear in the same reward pool (ticket 23). Each piece must also be in the game content's gear list.")] private GearDefinitionAsset[] gearPool = new GearDefinitionAsset[0];
        [SerializeField, Tooltip("The lighting mood of this gate (ticket 80): sun, ambient light, fog and a few post-processing nudges. Empty takes the overworld's")] private LightingMoodAsset lightingMood;
        [SerializeField, Tooltip("The theme kit that dresses this gate (ticket 77): floors, walls, doorways, features and props. Empty is the plain look")] private GateThemeKitAsset themeKit;
        [SerializeField, Tooltip("Scrolls this gate can drop (ticket 114), a fixed list. Each must also be in the game content's scrolls")] private ScrollDefinitionAsset[] scrollPool = new ScrollDefinitionAsset[0];
        [SerializeField, Tooltip("A pet (its id) every hunter who clears this gate gets, if they do not have it yet (ticket 157). Empty for none")] private string rewardPetId = "";
        [SerializeField, Tooltip("Quest reward (ticket 115): the scroll each class gets the first time a hunter clears this gate. A class with no scroll gets nothing. The developer picks these.")]
        private ClassScroll[] classScrolls = new ClassScroll[0];
        [SerializeField, Tooltip("Leave off for a normal gate")] private RaidSettings raid;

        [Header("Rank-up quest (ticket 109)")]
        [SerializeField, Tooltip("This gate carries the quest that promotes the host's world from this gate's rank to the next. Needs a rank that is not the last, and a boss.")]
        private bool carriesRankUpQuest;
        [SerializeField, Range(100, 500), Tooltip("While the quest is taken, the boss's health as a percentage of normal")] private int questBossHealthPercent = 100;
        [SerializeField, Range(100, 500), Tooltip("While the quest is taken, the boss's damage as a percentage of normal")] private int questBossDamagePercent = 100;
        [SerializeField, Range(0, 99), Tooltip("While the quest is taken, the boss enrages at this percentage of its health instead of its usual one. 0 leaves it (ticket 111)")] private int questBossEnrageAtPercent;

        [Header("Elites (ticket 68)")]
        [SerializeField, Tooltip("Elites that may turn up here, each in place of a spawn of the enemy it is based on. Each must be in the game content's elites")]
        private EliteDefinitionAsset[] elites = new EliteDefinitionAsset[0];
        [SerializeField, Range(0, 100), Tooltip("The chance that a spawn with an elite version here is the elite")] private int eliteChancePercent;
        [SerializeField, Min(0), Tooltip("How many elites can appear in one attempt")] private int maxElites = 1;

        public string Id => id;
        public string DisplayName => displayName;
        public string Rank => rank;
        public GateThemeKitAsset ThemeKit => themeKit;
        public LightingMoodAsset LightingMood => lightingMood;

        /// <summary>For editor tooling (ticket 80).</summary>
        public void SetLightingMood(LightingMoodAsset mood) => lightingMood = mood;

        /// <summary>For editor tooling (ticket 124): the name the gate board shows. The id never changes.</summary>
        public void SetDisplayName(string name) => displayName = name;

        /// <summary>For editor tooling (ticket 77): names the gate's theme kit.</summary>
        public void SetThemeKit(GateThemeKitAsset kit) => themeKit = kit;
        [System.Serializable]
        public struct ClassScroll
        {
            public ClassDefinitionAsset characterClass;
            public ScrollDefinitionAsset scroll;
        }

        /// <summary>The quest reward table, one entry per class (the scroll may be empty until the developer picks it).</summary>
        public IReadOnlyList<ClassScroll> ClassScrolls => classScrolls;

        /// <summary>The pet a clear gives (ticket 157), or empty.</summary>
        public string RewardPetId => rewardPetId;

        /// <summary>For editor tooling (ticket 157).</summary>
        public void SetRewardPet(string petId) => rewardPetId = petId ?? "";

        /// <summary>For editor tooling (ticket 115): gives the gate a quest reward table with every class and no scrolls, if it has none.</summary>
        public void SetEmptyQuestTable(IEnumerable<ClassDefinitionAsset> classes)
        {
            if (classScrolls != null && classScrolls.Length > 0) return;
            classScrolls = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(classes, c => new ClassScroll { characterClass = c }));
        }
        public IReadOnlyList<ScrollDefinitionAsset> ScrollPool => scrollPool;

        /// <summary>For editor tooling (ticket 114): sets the gate's scroll list.</summary>
        public void SetScrollPool(ScrollDefinitionAsset[] assets) => scrollPool = assets ?? new ScrollDefinitionAsset[0];
        public int Level => level;

        /// <summary>For editor tooling (ticket 116).</summary>
        public void SetLevel(int gateLevel) => level = gateLevel;
        public string Intel => intel;
        public IReadOnlyList<RoomEntry> Rooms => roomEntries ?? new RoomEntry[0];
        public IReadOnlyList<FloorEntry> LowerFloors => lowerFloors ?? new FloorEntry[0];

        /// <summary>How many floors the gate has.</summary>
        public int FloorCount => 1 + LowerFloors.Count;

        /// <summary>The room entries of floor <paramref name="floor"/> (0 is the gate's own).</summary>
        public IReadOnlyList<RoomEntry> RoomsOf(int floor) => floor <= 0 ? Rooms : (LowerFloors[floor - 1].rooms ?? new RoomEntry[0]);

        /// <summary>Rooms still listed the pre-ticket-72 way, waiting to be split.</summary>
        public IReadOnlyList<RoomPieceAsset> LegacyRooms => rooms ?? new RoomPieceAsset[0];
        public IReadOnlyList<ModifierDefinitionAsset> RewardPool => rewardPool;
        public IReadOnlyList<GearDefinitionAsset> GearPool => gearPool;
        public bool CarriesRankUpQuest => carriesRankUpQuest;
        public int QuestBossHealthPercent => questBossHealthPercent;
        public int QuestBossDamagePercent => questBossDamagePercent;
        public int QuestBossEnrageAtPercent => questBossEnrageAtPercent;

        /// <summary>For editor tooling (ticket 111): turns this gate into another (the board-only raid becomes the Battlefield) and gives it a rank-up quest.</summary>
        public void Rework(string gateId, string gateName, string gateRank, int enrageAtPercent)
        {
            id = gateId;
            displayName = gateName;
            rank = gateRank;
            carriesRankUpQuest = true;
            questBossEnrageAtPercent = enrageAtPercent;
        }
        public bool IsRaid => raid.isRaid;
        public RaidSettings Raid => raid;
        public IReadOnlyList<EliteDefinitionAsset> Elites => elites ?? new EliteDefinitionAsset[0];
        public int EliteChancePercent => eliteChancePercent;
        public int MaxElites => maxElites;

        /// <param name="gear">Gear already made for this config, so the pool and the gear list share definitions.</param>
        /// <param name="eliteDefinitions">The content's elites (ticket 68), so the gate names the same ones as the elite list.</param>
        public GateDefinition ToDefinition(Dictionary<ScriptableObject, EnemyDefinition> enemies, Dictionary<GearDefinitionAsset, GearDefinition> gear = null,
            Dictionary<EliteDefinitionAsset, EliteDefinition> eliteDefinitions = null, Dictionary<ScrollDefinitionAsset, ScrollDefinition> scrolls = null)
        {
            var gate = new GateDefinition
            {
                Id = id, Name = displayName, Rank = string.IsNullOrEmpty(rank) ? null : rank, ThemeId = themeKit != null ? themeKit.Id : null, MoodId = lightingMood != null ? lightingMood.Id : null, Level = level, RewardPetId = string.IsNullOrEmpty(rewardPetId) ? null : rewardPetId, SoloRevives = soloRevives, CheckpointRadius = checkpointRadius, WipeDelaySeconds = wipeDelaySeconds,
                EliteChancePercent = eliteChancePercent, MaxElites = maxElites,
            };
            if (carriesRankUpQuest)
                gate.RankUpQuest = new RankUpQuestDefinition { BossHealthPercent = questBossHealthPercent, BossDamagePercent = questBossDamagePercent, BossEnrageAtHealthPercent = questBossEnrageAtPercent };
            foreach (var elite in elites ?? new EliteDefinitionAsset[0])
            {
                if (elite == null) { Debug.LogWarning($"{name}: an empty entry in the elites list was skipped.", this); continue; }
                if (eliteDefinitions == null || !eliteDefinitions.TryGetValue(elite, out var made))
                    made = elite.ToDefinition(enemies, gear); // not in the content's list: the simulation will refuse it, by name
                gate.Elites.Add(made);
            }
            FillFloor(gate, Rooms, enemies);
            gate.StairsRoom = stairsRoom;
            gate.StairsOffset = new Vec3(stairsOffset.x, 0f, stairsOffset.z);
            foreach (var floor in LowerFloors)
            {
                var lower = new GateDefinition { StairsRoom = floor.stairsRoom, StairsOffset = new Vec3(floor.stairsOffset.x, 0f, floor.stairsOffset.z) };
                FillFloor(lower, floor.rooms ?? new RoomEntry[0], enemies);
                gate.Floors.Add(lower);
            }
            foreach (var modifier in rewardPool)
            {
                if (modifier == null) { Debug.LogWarning($"{name}: an empty entry in the reward pool was skipped.", this); continue; }
                gate.RewardPool.Add(modifier.ToDefinition());
            }
            foreach (var piece in gearPool ?? new GearDefinitionAsset[0])
            {
                if (piece == null) { Debug.LogWarning($"{name}: an empty entry in the gear pool was skipped.", this); continue; }
                gate.RewardPool.Add(piece.ToDefinition(gear));
            }
            foreach (var entry in classScrolls ?? new ClassScroll[0])
                if (entry.characterClass != null && entry.scroll != null) gate.ClassScrollIds[entry.characterClass.Id] = entry.scroll.Id;
            foreach (var scroll in scrollPool ?? new ScrollDefinitionAsset[0])
            {
                if (scroll == null) { Debug.LogWarning($"{name}: an empty entry in the scroll pool was skipped.", this); continue; }
                gate.RewardPool.Add(scroll.ToDefinition(scrolls));
            }
            if (raid.isRaid) gate.Raid = RaidDefinition(enemies);
            if (shuffled) // a shuffled gate keeps a sample layout (seed 0) for the board and the checks; each run rolls its own (ticket 78)
            {
                gate.Rooms.Clear();
                gate.Doorways.Clear();
                gate.Shuffle = new ShuffleDefinition
                {
                    Entrance = ShuffleRoom(shuffleEntrance, enemies), Boss = ShuffleRoom(shuffleBoss, enemies),
                    MinRooms = shuffleMinRooms, MaxRooms = Mathf.Max(shuffleMinRooms, shuffleMaxRooms), MaxBranches = shuffleMaxBranches, CheckpointEvery = shuffleCheckpointEvery,
                };
                foreach (var entry in shufflePool ?? new RoomEntry[0]) if (entry.room != null) gate.Shuffle.Pool.Add(ShuffleRoom(entry, enemies));
                var sample = gate.Rolled(0u);
                gate.Rooms.AddRange(sample.Rooms);
                gate.Doorways.AddRange(sample.Doorways);
            }
            return gate;
        }

        /// <summary>Fills <paramref name="target"/> with the rooms and doorways of <paramref name="entries"/>, numbering rooms as the simulation does.</summary>
        private static RoomDefinition ShuffleRoom(RoomEntry entry, Dictionary<ScriptableObject, EnemyDefinition> enemies)
        {
            if (entry.room == null) return null;
            var room = entry.room.ToDefinition(entry.encounter, enemies);
            room.Turned = entry.turned;
            room.IsSideRoom = entry.sideRoom;
            return room;
        }

        private void FillFloor(GateDefinition target, IReadOnlyList<RoomEntry> entries, Dictionary<ScriptableObject, EnemyDefinition> enemies)
        {
            var indexOf = new Dictionary<string, int>();
            var kept = new List<RoomEntry>(); // the entries with a piece, numbered as the simulation numbers its rooms
            foreach (var entry in entries)
            {
                if (entry.room == null) { Debug.LogWarning($"{name}: a room entry with no room piece was skipped.", this); continue; }
                var room = entry.room.ToDefinition(entry.encounter, enemies);
                room.Label = LabelOf(entry, target.Rooms.Count);
                room.Turned = entry.turned;
                room.IsSideRoom = entry.sideRoom;
                if (!string.IsNullOrEmpty(entry.label) && !indexOf.ContainsKey(entry.label)) indexOf[entry.label] = target.Rooms.Count;
                target.Rooms.Add(room);
                kept.Add(entry);
            }
            for (var from = 0; from < kept.Count; from++)
            foreach (var door in kept[from].doorways ?? new DoorwayEntry[0])
            {
                target.Doorways.Add(new DoorwayDefinition
                {
                    From = from, Side = door.side, To = door.to != null && indexOf.TryGetValue(door.to, out var to) ? to : -1, // -1: the content check names it
                    Shift = door.shift, Width = door.width > 0f ? door.width : GateLayout.DefaultDoorwayWidth,
                });
            }
        }

        private RaidDefinition RaidDefinition(Dictionary<ScriptableObject, EnemyDefinition> enemies)
        {
            var definition = new RaidDefinition
            {
                Crystal = raid.crystal != null ? EncounterAsset.Shared(enemies, raid.crystal) : null,
                PlayersPerCrystal = raid.playersPerCrystal, CrystalRegrowSeconds = raid.crystalRegrowSeconds,
                ShelterAtHealthPercent = raid.shelterAtHealthPercent, FirstShelterAfterSeconds = raid.firstShelterAfterSeconds,
                ShelterEverySeconds = raid.shelterEverySeconds, ShelterWindupSeconds = raid.shelterWindupSeconds,
                ShelterRadius = raid.shelterRadius, ShelterDamagePercent = raid.shelterDamagePercent,
            };
            foreach (var p in raid.crystalPlaces ?? new Vector3[0]) definition.CrystalPlaces.Add(new Vec3(p.x, 0f, p.z));
            foreach (var p in raid.shelterPlaces ?? new Vector3[0]) definition.ShelterPlaces.Add(new Vec3(p.x, 0f, p.z));
            return definition;
        }

        /// <summary>Each encounter place that falls outside the room it is paired with, described for a warning (ticket 72).</summary>
        public IEnumerable<string> EncounterProblems()
        {
            var rooms = Rooms;
            for (var i = 0; i < rooms.Count; i++)
            {
                var entry = rooms[i];
                if (entry.room == null || entry.encounter == null) continue;
                foreach (var place in entry.encounter.PlacesOutside(entry.room.Width, entry.room.Length))
                    yield return $"room {i + 1} ({entry.room.name}): {entry.encounter.name}'s {place} is outside the room ({entry.room.Width:0.#} by {entry.room.Length:0.#} m)";
            }
        }

        /// <summary>What the content check calls a room: its label, or its piece and number.</summary>
        private static string LabelOf(RoomEntry entry, int index) =>
            !string.IsNullOrEmpty(entry.label) ? entry.label : $"{(entry.room != null ? entry.room.name : "no piece")}, room {index + 1}";

        /// <summary>
        /// Labels that are not unique, and doorways to a label the gate does not have (ticket 73). The rest of a gate's
        /// shape is checked on its simulation definition (<see cref="GateCheck"/>).
        /// </summary>
        public IEnumerable<string> LabelProblems()
        {
            var rooms = Rooms;
            var labels = new HashSet<string>();
            for (var i = 0; i < rooms.Count; i++)
                if (!string.IsNullOrEmpty(rooms[i].label) && !labels.Add(rooms[i].label)) yield return $"two rooms are labelled '{rooms[i].label}'";
            for (var i = 0; i < rooms.Count; i++)
            foreach (var door in rooms[i].doorways ?? new DoorwayEntry[0])
                if (string.IsNullOrEmpty(door.to) || !labels.Contains(door.to))
                    yield return $"a doorway on '{LabelOf(rooms[i], i)}' leads to '{door.to}', which this gate does not have";
        }

        /// <summary>Everything wrong with this gate's rooms: labels, encounters that do not fit, and its shape (<see cref="GateCheck"/>).</summary>
        public IEnumerable<string> RoomProblems()
        {
            foreach (var problem in LabelProblems()) yield return problem;
            foreach (var problem in EncounterProblems()) yield return problem;
            if (Rooms.Count == 0 || Rooms.Any(r => r.room == null)) yield break; // nothing to lay out yet
            foreach (var problem in GateCheck.Problems(ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>()))) yield return problem;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (var problem in RoomProblems()) Debug.LogWarning($"{name}: {problem}", this);
        }
#endif

        /// <summary>For the split step (ticket 72): the gate's rooms as entries, in place of the old list of pieces.</summary>
        public void ReplaceLegacyRooms(RoomEntry[] entries)
        {
            roomEntries = entries ?? new RoomEntry[0];
            rooms = new RoomPieceAsset[0];
        }

        /// <summary>For editor tooling: adds pieces to the gate's drop list (ticket 61), skipping any already in it.</summary>
        public void AddToGearPool(IEnumerable<GearDefinitionAsset> pieces)
        {
            var list = new List<GearDefinitionAsset>(gearPool ?? new GearDefinitionAsset[0]);
            foreach (var piece in pieces)
                if (piece != null && !list.Contains(piece)) list.Add(piece);
            gearPool = list.ToArray();
        }

        /// <summary>For editor tooling: the elites that may turn up here (ticket 68).</summary>
        public void SetElites(EliteDefinitionAsset[] gateElites, int chancePercent, int max)
        {
            elites = gateElites ?? new EliteDefinitionAsset[0];
            eliteChancePercent = chancePercent;
            maxElites = max;
        }

        /// <summary>For editor tooling: makes this gate a raid.</summary>
        public void SetRaid(RaidSettings settings) => raid = settings;

        /// <summary>For editor tooling: the gate's licence rank (ticket 25) and its board notice.</summary>
        public void SetRankAndIntel(string gateRank, string notice)
        {
            rank = gateRank ?? "";
            intel = notice ?? "";
        }

        /// <summary>For editor tooling that creates gates in code.</summary>
        /// <summary>For editor tooling (ticket 117): the floors below the first, and where the first floor's stairs down are.</summary>
        public void SetLowerFloors(int firstStairsRoom, Vector3 firstStairsOffset, FloorEntry[] floors)
        {
            stairsRoom = firstStairsRoom;
            stairsOffset = firstStairsOffset;
            lowerFloors = floors ?? new FloorEntry[0];
        }

        /// <summary>For editor tooling (ticket 79): replaces the first floor's rooms, with their doorways.</summary>
        public void SetRoomEntries(RoomEntry[] entries) => roomEntries = entries ?? new RoomEntry[0];

        public void Set(string gateId, string gateName, RoomEntry[] gateRooms, ModifierDefinitionAsset[] reward = null)
        {
            rewardPool = reward ?? new ModifierDefinitionAsset[0];
            id = gateId;
            displayName = gateName;
            roomEntries = gateRooms ?? new RoomEntry[0];
            rooms = new RoomPieceAsset[0];
        }
    }
}
