using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// The gate runtime (ticket 17): rooms that fill with enemies as the party reaches them,
    /// checkpoints, and the death rules.
    /// <list type="bullet">
    /// <item>Solo (one player present): a fallen player may revive at the latest checkpoint
    /// <see cref="GateDefinition.SoloRevives"/> times; after that the gate starts again from the
    /// entrance, every room refilled.</item>
    /// <item>Co-op: a fallen player comes back when a living teammate reaches a checkpoint (any
    /// activated one, new or earlier), and appears there. There is no respawning by yourself.</item>
    /// <item>Co-op wipe (everyone present down): after a short delay the party returns at the latest
    /// checkpoint and rooms that were not cleared start over.</item>
    /// </list>
    /// None of this ever touches a character's level, XP or skills. Players who are away (a
    /// disconnected friend's character waiting in the run) are not teammates for these rules and
    /// enemies leave them alone.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private const float StandingRingRadius = 1f;

        /// <summary>How long a cleared room's defeated enemies stay in the world before they are removed.</summary>
        private const float TidySeconds = 3f;
        private const float GoldenAngleRadians = 2.39996323f; // spreads players round a point so they never stack

        private sealed class GateRun
        {
            public GateDefinition Definition;
            public GateLayout Layout;
            public GateState View;
            public RoomState[] Rooms;
            public List<EnemyId>[] RoomEnemies;

            /// <summary>Per room: how many elites it brought out (ticket 68). Zeroed when the room starts over.</summary>
            public int[] RoomElites;

            /// <summary>Per room: the tick its defeated enemies are removed from the world (0: nothing to remove).</summary>
            public int[] RoomTidyAtTick;
            public bool[] CheckpointActivated;
            public int Attempt = 1;
            public readonly Dictionary<PlayerId, int> RevivesUsed = new Dictionary<PlayerId, int>();

            /// <summary>Who was inside which checkpoint's circle last tick, so reaching one is an arrival, not standing on it.</summary>
            public readonly HashSet<(int player, int checkpoint)> Inside = new HashSet<(int, int)>();

            /// <summary>0 when no wipe is pending.</summary>
            public int WipeAtTick;

            public bool ClearAnnounced;

            /// <summary>The party took the gate's rank-up quest (ticket 109).</summary>
            public bool TakingQuest;

            /// <summary>After the clear (in a game with a hub): when the party is brought home. 0 until then.</summary>
            public int ReturnAtTick;

            /// <summary>XP from this run's enemies, as a percentage: cut for a gate in a region that is not open (ADR 0015).</summary>
            public int XpPercent = 100;

            /// <summary>The raid's phases (ticket 29); null for a gate that is not a raid.</summary>
            public RaidRun Raid;

            /// <summary>Every floor's run, this one included (ticket 117): each keeps its own rooms and checkpoints while the party is elsewhere.</summary>
            public GateRun[] Floors;

            public int FloorIndex;

            /// <summary>Ticks the party has been awake in the gate since the entrance or the last camp (ticket 121).</summary>
            public int AwakeTicks;

            /// <summary>The seed this run's layout was rolled from (ticket 78); 0 for a fixed gate.</summary>
            public uint Seed;

            /// <summary>Chests opened on this floor of this run, by room, chest and hunter (ticket 76): each hunter opens each once.</summary>
            public readonly HashSet<(int room, int index, int player)> OpenedChests = new HashSet<(int, int, int)>();

            /// <summary>The open camp vote at this floor's stairs, or null (ticket 120).</summary>
            public CampVote Camp;

            /// <summary>The party's vote on a meal before the first floor, or null once settled or when there was none to eat (ticket 135).</summary>
            public CampVote EntranceMeal;

            /// <summary>After a move by stairs: nobody moves again until everyone has stepped off the stairs.</summary>
            public bool StairsLock;
        }

        private GateRun _gate;

        /// <summary>How many shuffled runs the host has started: part of what makes each run's seed new (ticket 78).</summary>
        private int _runsStarted;

        public bool HasGate => _gate != null;

        /// <summary>The running gate, or null outside one.</summary>
        public GateState Gate => _gate?.View;

        /// <summary>
        /// Opens a gate from the game's content and takes the whole party in: every enemy already
        /// in the world is removed, and every player appears at the entrance on their feet at full
        /// health. Immediate, like <see cref="SpawnEnemy"/>. Host only.
        /// </summary>
        public void StartGate(string gateId) => StartGate(gateId, false);

        /// <summary>
        /// As <see cref="StartGate(string)"/>, taking the gate's rank-up quest (ticket 109) when <paramref name="takeRankUpQuest"/>
        /// and it is on offer (<see cref="IsRankUpQuestOffered"/>): otherwise the flag is ignored.
        /// </summary>
        public void StartGate(string gateId, bool takeRankUpQuest)
        {
            if (_gate != null && !_gate.ClearAnnounced) throw new InvalidOperationException("A gate is still being run; leave it first.");
            var definition = _config.Gates.FirstOrDefault(g => g.Id == gateId)
                             ?? throw new ArgumentException($"There is no gate '{gateId}' in the game's content.", nameof(gateId));
            foreach (var id in _enemyIds.ToList()) DespawnEnemy(id);
            ClearSummons();
            ClearEnemyShots();
            // A shuffled gate (ticket 78) rolls a new layout every run: the host rolls the seed, and snapshots carry it so everyone builds the same one.
            var seed = 0u;
            var layout = definition;
            if (definition.Shuffle != null)
            {
                var gateHash = 0u;
                foreach (var c in definition.Id) gateHash = gateHash * 31u + c;
                seed = GateShuffler.Hash(GateShuffler.Hash((uint)Tick, (uint)_runsStarted++), gateHash) | 1u;
                layout = definition.Rolled(seed);
            }
            _gate = NewFloors(layout);
            _gate.Seed = seed;
            _gate.TakingQuest = takeRankUpQuest && IsRankUpQuestOffered(gateId);
            if (_config.Overworld != null) _gate.XpPercent = XpPercentFor(definition);
            var soloHost = IsSoloRun(gateId) ? _players.OrderBy(p => p.Id.Value).FirstOrDefault() : null; // a solo side quest (ticket 161): only the host goes in
            foreach (var player in _players)
            {
                if (soloHost != null && player != soloHost) { player.Away = true; player.SoloOut = true; continue; }
                StandUp(player, _gate.Layout.Entrance);
                player.Ready = false; // readiness is for the hub
                player.CampDamagePercent = 100; // no leftover penalty from a camp in another run (ticket 120)
                ClearMealBuff(player); // nor a meal's buff (ticket 135)
            }
            OpenEntranceMeal();
        }

        /// <summary>A run of a gate with all its floors made fresh, on the first.</summary>
        private GateRun NewFloors(GateDefinition definition)
        {
            var floors = new GateRun[definition.FloorCount];
            for (var i = 0; i < floors.Length; i++)
            {
                floors[i] = NewRun(definition.FloorAt(i));
                floors[i].Floors = floors;
                floors[i].FloorIndex = i;
            }
            return floors[0];
        }

        private GateRun NewRun(GateDefinition definition)
        {
            var layout = new GateLayout(definition);
            var run = new GateRun
            {
                Definition = definition,
                Layout = layout,
                Rooms = new RoomState[definition.Rooms.Count],
                RoomEnemies = definition.Rooms.Select(_ => new List<EnemyId>()).ToArray(),
                RoomElites = new int[definition.Rooms.Count],
                RoomTidyAtTick = new int[definition.Rooms.Count],
                CheckpointActivated = new bool[layout.Checkpoints.Count],
            };
            run.View = new GateState(this, definition, layout);
            run.Raid = NewRaid(definition);
            ResetRooms(run, onlyUnfinished: false);
            return run;
        }

        /// <summary>
        /// Marks a player as away (their connection dropped) or back. An away player stays in the
        /// run where they stood, but is no teammate for the death rules, reaches no rooms or
        /// checkpoints, and is ignored by enemies. Immediate; host only.
        /// </summary>
        public void SetAway(PlayerId id, bool away)
        {
            var player = FindPlayer(id);
            player.Away = away;
            player.Ready = false; // a ready mark is a choice made in the moment: coming back, they make it again
            if (!away) NoteWhereTheyStand(player); // coming back onto a checkpoint is not reaching it
        }

        /// <summary>
        /// A player has been put somewhere (revived, joined, back from away) without walking
        /// there. If that is on a checkpoint, they count as already on it: only walking onto a
        /// checkpoint reaches it and brings back the fallen.
        /// </summary>
        private void NoteWhereTheyStand(Player player)
        {
            if (_gate == null) return;
            var checkpoints = _gate.Layout.Checkpoints;
            for (var c = 0; c < checkpoints.Count; c++)
            {
                if (Flat(player.Position - checkpoints[c].Position).Length <= _gate.Definition.CheckpointRadius)
                    _gate.Inside.Add((player.Id.Value, c));
            }
            // Put on stairs (revived, joined, back from away), they arrived: it takes a step off and on to use them (ticket 117).
            var stairs = _gate.Definition.StairsRadius;
            var down = GateStairsDown();
            var up = GateStairsUp();
            if ((down.HasValue && Flat(player.Position - down.Value).Length <= stairs) || (up.HasValue && Flat(player.Position - up.Value).Length <= stairs))
                _gate.StairsLock = true;
        }

        // --- What GateState reads ---------------------------------------------------------------

        internal RoomState GateRoomState(int room) => _gate.Rooms[room];
        internal bool GateCheckpointActivated(int checkpoint) => _gate.CheckpointActivated[checkpoint];
        internal int GateLatestCheckpoint() => Array.LastIndexOf(_gate.CheckpointActivated, true);
        internal bool GateIsCleared() => _gate.ClearAnnounced;
        internal bool GateTakingQuest() => _gate.TakingQuest;
        internal int GateFloor() => _gate.FloorIndex;
        internal int GateAwakeTicks() => _gate.AwakeTicks;
        internal bool GateFatigued() => IsFatigued();
        internal bool GateCampOpen() => _gate.Camp != null;
        internal int GateCampDelta() => _gate.Camp?.Delta ?? 0;
        internal int GateFloorCount() => _gate.Floors.Length;

        internal Vec3? GateStairsDown()
        {
            var def = _gate.Definition;
            if (_gate.FloorIndex >= _gate.Floors.Length - 1) return null;
            var room = def.StairsRoom >= 0 && def.StairsRoom < def.Rooms.Count ? def.StairsRoom : def.Rooms.Count - 1;
            return _gate.Layout.InRoom(room, def.StairsOffset);
        }

        internal Vec3? GateStairsUp() => _gate.FloorIndex > 0 ? _gate.Layout.Entrance : (Vec3?)null;

        // --- Stairs (ticket 117) ------------------------------------------------------------------

        /// <summary>
        /// Taking stairs needs every living, present hunter in the stairs' area; then everyone moves to the matching stairs on the next
        /// floor. After a move nobody moves again until everyone has stepped off the stairs, so arriving does not send the party back.
        /// </summary>
        private void UpdateStairs(int tick)
        {
            if (_gate.Floors.Length < 2) return;
            var down = GateStairsDown();
            var up = GateStairsUp();
            var radius = _gate.Definition.StairsRadius;
            var standing = _players.Where(p => p.IsAlive && !p.Away).ToList();
            if (standing.Count == 0) return;
            bool At(Player p, Vec3? where) => where.HasValue && Flat(p.Position - where.Value).Length <= radius;

            if (_gate.StairsLock)
            {
                if (!standing.Any(p => At(p, down) || At(p, up))) _gate.StairsLock = false;
                return;
            }
            if (_gate.Camp != null)
            {
                // The party left the stairs: the vote is off. Otherwise it waits for the last vote.
                var site = _gate.Camp.Delta > 0 ? down : up;
                if (!standing.All(p => At(p, site))) _gate.Camp = null;
                return;
            }
            if (down.HasValue && standing.All(p => At(p, down))) _gate.Camp = new CampVote { Delta = +1 }; // camp or push on (ticket 120)
            else if (up.HasValue && standing.All(p => At(p, up))) _gate.Camp = new CampVote { Delta = -1 };
        }

        /// <summary>The whole party goes to the next (or previous) floor: the one they leave is put away, the one they reach is as they left it.</summary>
        private void MoveFloor(int delta, int tick)
        {
            var from = _gate;
            var to = from.Floors[from.FloorIndex + delta];

            // Put the floor away: rooms mid-fight start over, bodies are cleared, nothing of it stays in the world.
            ResetRooms(from, onlyUnfinished: true);
            for (var room = 0; room < from.Rooms.Length; room++)
            {
                foreach (var enemy in from.RoomEnemies[room]) if (HasEnemy(enemy)) DespawnEnemy(enemy);
                from.RoomEnemies[room].Clear();
                from.RoomTidyAtTick[room] = 0;
            }
            ClearSummons();
            ClearEnemyShots();
            _projectiles.Clear();

            // What belongs to the whole run goes with the party.
            to.Attempt = from.Attempt;
            to.AwakeTicks = from.AwakeTicks;
            to.WipeAtTick = 0;
            to.ClearAnnounced = from.ClearAnnounced;
            to.ReturnAtTick = from.ReturnAtTick;
            to.XpPercent = from.XpPercent;
            to.TakingQuest = from.TakingQuest;
            foreach (var pair in from.RevivesUsed) to.RevivesUsed[pair.Key] = pair.Value;
            to.Inside.Clear();
            to.StairsLock = true;
            from.EntranceMeal = null;
            _gate = to;

            var arrival = delta > 0 ? to.Layout.Entrance : GateStairsDown().Value;
            foreach (var player in _players)
            {
                player.Position = GateStandingPlace(arrival, player.Id);
                NoteWhereTheyStand(player);
            }
            _events.Add(new FloorChanged(tick, to.FloorIndex));
        }

        /// <summary>
        /// Whether the gate's goal is met now: its bosses defeated, or, when it has none, every room cleared but its side
        /// rooms (ticket 73: a dead end off the way need not be fought through).
        /// </summary>
        private bool GateGoalMet()
        {
            if (_gate.FloorIndex < _gate.Floors.Length - 1) return false; // the goal is on the last floor (ticket 117)
            if (!_gate.Definition.HasBoss)
            {
                for (var room = 0; room < _gate.Rooms.Length; room++)
                    if (_gate.Rooms[room] != RoomState.Cleared && !_gate.Definition.Rooms[room].IsSideRoom) return false;
                return true;
            }
            for (var room = 0; room < _gate.Rooms.Length; room++)
            {
                if (!RoomHasBoss(room)) continue;
                if (_gate.Rooms[room] == RoomState.NotEntered || !BossesDownIn(room)) return false;
            }
            return true;
        }

        /// <summary>
        /// The bosses are down: whatever still fights in their rooms (their adds) goes with them,
        /// and those rooms count as cleared, so nothing after the clear can bring a boss back.
        /// </summary>
        private void EndBossRooms(int tick)
        {
            for (var room = 0; room < _gate.Rooms.Length; room++)
            {
                if (!RoomHasBoss(room)) continue;
                foreach (var id in _gate.RoomEnemies[room])
                    if (_enemiesById.TryGetValue(id, out var enemy) && enemy.Health > 0) DespawnEnemy(id);
                _gate.RoomEnemies[room].RemoveAll(id => !_enemiesById.ContainsKey(id));
                if (_gate.Rooms[room] != RoomState.Cleared)
                {
                    _gate.Rooms[room] = RoomState.Cleared;
                    _gate.RoomTidyAtTick[room] = tick + SecondsToTicks(TidySeconds);
                    _events.Add(new RoomCleared(tick, room));
                }
            }
            EndRaid();
        }

        /// <summary>A boss's add joins the boss's room, so the room is not cleared without it and a wipe takes it away.</summary>
        private void JoinBossRoom(EnemyId boss, EnemyId add)
        {
            if (_gate == null) return;
            foreach (var list in _gate.RoomEnemies)
            {
                if (!list.Contains(boss)) continue;
                list.Add(add);
                return;
            }
        }

        /// <summary>
        /// The clear reward: every player present draws an item from the gate's pool that they do
        /// not have, kept on their character: a modifier for good, or gear for the bag (ticket 23). Once they own the whole pool, the draw is from the
        /// whole pool and is a duplicate, kept to sell (ticket 22). The draw is a fixed function of
        /// the tick, the player and the attempt, so every machine that steps this tick draws the same.
        /// Ticket 61: a weapon for another class is never drawn (unless the pool holds nothing else the
        /// player could use, when it is a duplicate to sell), and each item weighs by its rarity: a
        /// higher-rank gate and the player's Luck tip the draw toward rarer pieces.
        /// </summary>
        private void GrantClearRewards(int tick)
        {
            var pool = _gate.Definition.RewardPool.Where(item => !(item is ScrollDefinition)).ToList();
            var scrolls = _gate.Definition.RewardPool.OfType<ScrollDefinition>().ToList();
            GrantQuestScrolls(tick);
            GrantPetReward(tick); // ticket 157
            if (pool.Count == 0 && scrolls.Count == 0) return;
            var rankSteps = Math.Max(0, _config.Progression.RankIndexOf(_gate.Definition.Rank));
            foreach (var player in _players)
            {
                if (player.Away) continue;
                var roll = Mix((uint)tick, (uint)player.Id.Value, (uint)_gate.Attempt);
                if (pool.Count > 0) GrantDraw(player, pool, rankSteps, roll, tick, null);
                // Ticket 114: on top of that, a chance of one scroll from the gate's fixed list, whatever the party plays.
                if (scrolls.Count > 0 && Mix(roll, 0x5C201u, 1u) % 100u < (uint)Math.Clamp(_config.ScrollChancePercent, 0, 100))
                    GrantScrollDraw(player, scrolls, rankSteps, Mix(roll, 0x5C201u, 2u), tick);
            }
        }

        /// <summary>
        /// The quest reward (ticket 115): each hunter present who has not had this gate's reward yet gets the scroll its table names for their
        /// class, once per character. A hunter who cannot read it (they know the skill) gets it as a duplicate to sell. No entry, nothing.
        /// </summary>
        private void GrantQuestScrolls(int tick)
        {
            var table = _gate.Definition.ClassScrollIds;
            if (table.Count == 0) return;
            foreach (var player in _players)
            {
                if (player.Away || player.Class == null || player.QuestRewards.Contains(_gate.Definition.Id)) continue;
                if (!table.TryGetValue(player.Class.Id, out var scrollId) || string.IsNullOrEmpty(scrollId)) continue;
                var scroll = ScrollById(scrollId);
                if (scroll == null) continue;
                player.QuestRewards.Add(_gate.Definition.Id);
                var duplicate = Owns(player, scroll);
                if (duplicate) player.Duplicates.Add(scroll);
                else player.Scrolls.Add(scroll);
                _events.Add(new GateRewardGranted(tick, player.Id, scroll, duplicate, null));
            }
        }

        /// <summary>
        /// One scroll from <paramref name="scrolls"/>, weighted by rarity (a higher-rank gate and Luck tip it toward rarer ones). The list is
        /// the gate's own: it does not lean toward the party's classes. One the hunter cannot read, already holds or knows is a duplicate, to sell or hand on.
        /// </summary>
        private void GrantScrollDraw(Player player, IReadOnlyList<ScrollDefinition> scrolls, int rankSteps, uint roll, int tick)
        {
            var luck = DropLuck(player);
            var scroll = WeightedPick(scrolls, s => _config.RarityOdds.WeightOf(s.Rarity, rankSteps, luck), roll);
            var duplicate = Owns(player, scroll);
            if (duplicate) player.Duplicates.Add(scroll);
            else player.Scrolls.Add(scroll);
            _events.Add(new GateRewardGranted(tick, player.Id, scroll, duplicate, null));
        }

        /// <summary>
        /// One draw from <paramref name="pool"/> for <paramref name="player"/>, by the rules of the clear reward above, from the
        /// fixed number <paramref name="roll"/>. <paramref name="source"/> is the elite that dropped it (ticket 68), or null for the clear.
        /// </summary>
        private void GrantDraw(Player player, IReadOnlyList<LootDefinition> pool, int rankSteps, uint roll, int tick, EnemyId? source)
        {
            var usable = pool.Where(item => !(item is GearDefinition g) || g.UsableBy(player.Class?.Id)).ToList();
            var nothingForThem = usable.Count == 0; // only other classes' weapons: one of them, to sell
            if (nothingForThem) usable = pool.ToList();
            var candidates = nothingForThem ? new List<LootDefinition>() : usable.Where(item => !Owns(player, item)).ToList();
            var duplicate = candidates.Count == 0;
            if (duplicate) candidates = usable;
            var luck = DropLuck(player);
            var reward = WeightedPick(candidates, item => _config.RarityOdds.WeightOf(item is GearDefinition g ? g.Rarity : Rarity.Common, rankSteps, luck), roll);
            if (duplicate)
            {
                player.Duplicates.Add(reward);
            }
            else if (reward is GearDefinition gear)
            {
                GainGear(player, gear, tick);
            }
            else if (reward is ScrollDefinition scroll)
            {
                player.Scrolls.Add(scroll);
            }
            else if (reward is ModifierDefinition modifier)
            {
                player.Modifiers.Add(modifier);
                _events.Add(new ModifierGranted(tick, player.Id, modifier));
            }
            _events.Add(new GateRewardGranted(tick, player.Id, reward, duplicate, source));
        }

        /// <summary>
        /// One of <paramref name="items"/>, each as likely as its weight, from the fixed number
        /// <paramref name="roll"/>. When every item weighs the same, it is <c>roll % count</c>, the draw
        /// before rarities existed, so pools of one tier draw exactly as they always did.
        /// </summary>
        private static T WeightedPick<T>(IReadOnlyList<T> items, Func<T, int> weightOf, uint roll)
        {
            var weights = items.Select(i => Math.Max(0, weightOf(i))).ToArray();
            if (weights.All(w => w == weights[0])) return items[(int)(roll % (uint)items.Count)];
            var total = weights.Sum(w => (long)w);
            var at = (long)(roll % (ulong)total);
            for (var i = 0; i < items.Count; i++)
            {
                if (at < weights[i]) return items[i];
                at -= weights[i];
            }
            return items[items.Count - 1];
        }

        /// <summary>A small, fixed integer hash: the same inputs give the same number on every machine.</summary>
        private static uint Mix(uint a, uint b, uint c)
        {
            var h = 2166136261u;
            foreach (var v in new[] { a, b, c })
            {
                h ^= v;
                h *= 16777619u;
                h ^= h >> 15;
            }
            return h;
        }
        internal int GateAttempt() => _gate.Attempt;
        internal bool GateIsSolo() => PresentCount() == 1;

        internal PartyTierKind GatePartyTier() => PartyScalingDefinition.TierFor(PresentCount());

        /// <summary>The tier for the party present now.</summary>
        private PartyTier CurrentPartyTier()
        {
            var tier = (_config.PartyScaling ?? Unscaled)[PartyScalingDefinition.TierFor(PresentCount())];
            if (_gate == null) return tier;
            // Ticket 116: the gate's level sets its enemies' power; the party size scales on top, and nobody is scaled down for being over-levelled.
            var level = GateLevelOf(_gate.Definition);
            return new PartyTier
            {
                HealthPercent = (int)Math.Min(int.MaxValue, (long)tier.HealthPercent * ProgressionDefinition.PercentAt(_config.Progression.EnemyHealthPercentByLevel, level) / 100),
                DamagePercent = (int)Math.Min(int.MaxValue, (long)tier.DamagePercent * ProgressionDefinition.PercentAt(_config.Progression.EnemyDamagePercentByLevel, level) / 100),
                SpawnPercent = tier.SpawnPercent,
            };
        }

        /// <summary>The level a gate is tuned to: its own, or the first level of its rank (ticket 116).</summary>
        public int GateLevelOf(GateDefinition gate) => gate.Level > 0 ? gate.Level : _config.Progression.FirstLevelOf(gate.Rank);

        /// <summary>The level of the gate with this id (for the board), or 1 for an unknown one.</summary>
        public int GateLevel(string gateId)
        {
            var gate = _config.Gates.FirstOrDefault(g => g.Id == gateId);
            return gate == null ? 1 : GateLevelOf(gate);
        }

        private static readonly PartyScalingDefinition Unscaled = new PartyScalingDefinition();

        /// <summary>
        /// The spawns a tier asks for. The authored ones come first, in their authored order
        /// (bosses included, never copied), so solo is exactly the gate as authored. Then come any
        /// extra copies, spread evenly across the authored mix (so a room's Hobgoblin gets copies
        /// too), each a step to one side of the one it copies. A tier below 100% keeps the first
        /// authored ones. The same list on every machine.
        /// </summary>
        private static IEnumerable<(RoomSpawn spawn, Vec3 offset)> Scaled(IReadOnlyList<RoomSpawn> spawns, PartyTier tier)
        {
            var copyable = spawns.Where(s => s.Enemy.Boss == null).ToList();
            var wanted = tier == null ? copyable.Count : PartyScalingDefinition.Count(copyable.Count, tier.SpawnPercent);
            var kept = 0;
            foreach (var spawn in spawns)
            {
                if (spawn.Enemy.Boss == null && kept++ >= wanted) continue; // a tier asking for fewer keeps the first ones
                yield return (spawn, spawn.OffsetFromCentre);
            }

            var extras = wanted - copyable.Count;
            for (var j = 0; j < extras; j++)
            {
                var original = copyable[(int)((long)j * copyable.Count / extras)];
                var round = 1 + j / copyable.Count;
                var angle = (j + 1) * GoldenAngleRadians;
                var step = new Vec3((float)Math.Cos(angle) * 1.5f * round, 0f, (float)Math.Sin(angle) * 1.5f * round);
                yield return (original, original.OffsetFromCentre + step);
            }
        }

        internal int GateRevivesLeft(PlayerId player) =>
            Math.Max(0, _gate.Definition.SoloRevives - (_gate.RevivesUsed.TryGetValue(player, out var used) ? used : 0));

        internal float? GateSecondsUntilReturn()
        {
            if (_config.Hub == null || !_gate.ClearAnnounced) return null;
            var at = _gate.ReturnAtTick != 0 ? _gate.ReturnAtTick : ReturnTick(Tick);
            return Math.Max(0, at - Tick) * TickDelta;
        }

        internal float? GateSecondsUntilWipe() => _gate.WipeAtTick == 0 ? (float?)null : Math.Max(0, _gate.WipeAtTick - Tick) * TickDelta;

        /// <summary>A place to stand beside <paramref name="point"/>, different for each player and always on the gate's floor.</summary>
        internal Vec3 GateStandingPlace(Vec3 point, PlayerId player)
        {
            var angle = player.Value * GoldenAngleRadians;
            var place = point + new Vec3((float)Math.Cos(angle) * StandingRingRadius, 0f, (float)Math.Sin(angle) * StandingRingRadius);
            return _gate.Layout.Confine(place);
        }

        // --- Each tick ----------------------------------------------------------------------------

        /// <summary>A defeated player asking to come back. Only the solo rule lets a player bring themselves back.</summary>
        private void TryRespawn(Player player, int tick)
        {
            if (_gate == null || player.IsAlive || player.Away || PresentCount() != 1) return;

            if (_gate.ClearAnnounced)
            {
                // The gate is done: getting up costs nothing and never starts it again.
                StandUp(player, _gate.View.LatestCheckpointPosition);
                _events.Add(new PlayerRevived(tick, player.Id, GateLatestCheckpoint(), PlayerRevived.NoLimit));
                return;
            }

            _gate.RevivesUsed.TryGetValue(player.Id, out var used);
            if (used >= _gate.Definition.SoloRevives)
            {
                RestartGate(tick);
                return;
            }
            _gate.RevivesUsed[player.Id] = used + 1;
            var checkpoint = GateLatestCheckpoint();
            StandUp(player, _gate.View.LatestCheckpointPosition, revive: true);
            _events.Add(new PlayerRevived(tick, player.Id, checkpoint, _gate.Definition.SoloRevives - used - 1));
        }

        /// <summary>The gate starts again from the entrance: every room refilled, checkpoints lost, revives given back. Characters keep everything.</summary>
        private void RestartGate(int tick)
        {
            _gate.Attempt++;
            ClearSummons();
            ClearEnemyShots();
            ResetRooms(_gate, onlyUnfinished: false);
            Array.Clear(_gate.CheckpointActivated, 0, _gate.CheckpointActivated.Length);
            _gate.RevivesUsed.Clear();
            _gate.Inside.Clear();
            _gate.WipeAtTick = 0;
            _gate.ReturnAtTick = 0;
            _gate.ClearAnnounced = false;
            foreach (var player in _players)
                if (!player.Away) StandUp(player, _gate.Layout.Entrance); // away players stay where they stood
            _events.Add(new GateRestarted(tick, _gate.Attempt));
        }

        /// <summary>Takes rooms' enemies out of the world and marks the rooms as not yet reached. Rooms with no enemies count as cleared.</summary>
        private void ResetRooms(GateRun run, bool onlyUnfinished) =>
            ResetRooms(run, room => !onlyUnfinished || run.Rooms[room] != RoomState.Cleared);

        private void ResetRooms(GateRun run, Func<int, bool> which)
        {
            for (var room = 0; room < run.Rooms.Length; room++)
            {
                if (!which(room)) continue;
                foreach (var enemy in run.RoomEnemies[room])
                    if (HasEnemy(enemy)) DespawnEnemy(enemy);
                run.RoomEnemies[room].Clear();
                run.RoomElites[room] = 0; // its elites (ticket 68) may come again, or not
                run.RoomTidyAtTick[room] = 0;
                run.Rooms[room] = run.Definition.Rooms[room].Spawns.Count == 0 ? RoomState.Cleared : RoomState.NotEntered;
                if (run.Raid != null && run.Raid.Room == room) run.Raid.Reset(); // the raid starts over with its room
            }
        }

        /// <summary>
        /// Solo, a fall brings every boss not yet beaten back fresh (ADR 0013): its room
        /// empties, and the boss returns at full health, calm, without its goblins, when the player
        /// walks back in. Other rooms stay as they were. In co-op the wipe does the same for every
        /// unfinished room.
        /// </summary>
        private void ResetBossesIfASoloPlayerFell()
        {
            if (_gate.ClearAnnounced || PresentCount() != 1 || !_events.OfType<PlayerDefeated>().Any()) return;
            // A boss that went down this same tick stays down: the trade is the player's win.
            ResetRooms(_gate, room => RoomHasBoss(room) && _gate.Rooms[room] != RoomState.Cleared && !(_gate.Rooms[room] == RoomState.Entered && BossesDownIn(room)));
        }

        private bool RoomHasBoss(int room) => _gate.Definition.Rooms[room].Spawns.Any(s => s.Enemy.Boss != null);

        /// <summary>Every boss this room has called up is down (true for a room not entered: it has called none).</summary>
        private bool BossesDownIn(int room)
        {
            foreach (var id in _gate.RoomEnemies[room])
                if (_enemiesById.TryGetValue(id, out var enemy) && enemy.Definition.Boss != null && enemy.Health > 0) return false;
            return true;
        }

        /// <summary>Back on their feet at full health beside <paramref name="point"/>.</summary>
        private void StandUp(Player player, Vec3 point, bool revive = false)
        {
            GetUp(player, revive);
            player.Position = GateStandingPlace(point, player.Id);
            NoteWhereTheyStand(player);
        }

        private int PresentCount()
        {
            var count = 0;
            foreach (var player in _players) if (!player.Away) count++;
            return count;
        }

        /// <summary>After everyone has moved and fought: rooms reached and cleared, checkpoints reached, teammates brought back, wipes.</summary>
        private void UpdateGate(int tick)
        {
            if (_gate == null) return;
            var layout = _gate.Layout;
            if (!_gate.ClearAnnounced) _gate.AwakeTicks++; // the party's timer runs inside the gate (ticket 121)
            UpdateStairs(tick);
            if (_gate == null) return;
            layout = _gate.Layout; // the floor may have changed
            UpdateRaid(tick); // first: a blast that fells a solo player resets the boss like any other fall
            ResetBossesIfASoloPlayerFell();

            for (var room = 0; room < _gate.Rooms.Length; room++)
            {
                if (_gate.Rooms[room] == RoomState.NotEntered && AnyoneStandingIn(layout.Rooms[room]))
                {
                    // Scaled for the party present now (ticket 27); a later join changes only later rooms.
                    var tier = CurrentPartyTier();
                    var index = 0;
                    foreach (var (spawn, offset) in Scaled(_gate.Definition.Rooms[room].Spawns, tier))
                    {
                        var elite = RollElite(spawn.Enemy, room, index++, tick); // ticket 68: now and then, the named version
                        if (elite != null) _gate.RoomElites[room]++;
                        var spawnTier = QuestTierFor(spawn.Enemy, tier);
                        var spawned = SpawnEnemy(elite?.Enemy ?? spawn.Enemy, layout.InRoom(room, offset), spawnTier);
                        _gate.RoomEnemies[room].Add(spawned);
                        var questEnrage = _gate.TakingQuest ? _gate.Definition.RankUpQuest?.BossEnrageAtHealthPercent ?? 0 : 0;
                        if (questEnrage > 0 && spawn.Enemy.Boss != null) _enemiesById[spawned].EnrageAtOverride = questEnrage; // ticket 111 // in this room, not the next
                    }
                    _gate.Rooms[room] = RoomState.Entered;
                    _events.Add(new RoomEntered(tick, room));
                    if (_gate.Raid != null && _gate.Raid.Room == room) StartRaid(tick, tier);
                }
                else if (_gate.Rooms[room] == RoomState.Entered && _gate.RoomEnemies[room].All(IsGone))
                {
                    _gate.Rooms[room] = RoomState.Cleared;
                    _gate.RoomTidyAtTick[room] = tick + SecondsToTicks(TidySeconds);
                    _events.Add(new RoomCleared(tick, room));
                }
                else if (_gate.RoomTidyAtTick[room] != 0 && tick >= _gate.RoomTidyAtTick[room])
                {
                    // The bodies have been seen; take them out of the world so snapshots stay small.
                    foreach (var enemy in _gate.RoomEnemies[room])
                        if (HasEnemy(enemy)) DespawnEnemy(enemy);
                    _gate.RoomEnemies[room].Clear();
                    _gate.RoomTidyAtTick[room] = 0;
                }
            }

            if (!_gate.ClearAnnounced && GateGoalMet())
            {
                _gate.ClearAnnounced = true;
                EndBossRooms(tick);
                if (!_clearedGates.Contains(_gate.Definition.Id))
                {
                    _clearedGates.Add(_gate.Definition.Id);
                    DevelopRegion(_config.Overworld?.SiteOf(_gate.Definition.Id)?.Region, TownRules.PointsPerClear); // the towns of its region grow (ticket 91)
                }
                _clearCounts[_gate.Definition.Id] = ClearCountOf(_gate.Definition.Id) + 1;
                _events.Add(new GateCleared(tick, _gate.Definition.Id));
                GrantClearRewards(tick);
                NoteSideQuestsForClearedGate(_gate.Definition.Id, tick); // ticket 161
                PassTrials(tick);
                PromoteByQuest(tick);
            }

            if (UpdateReturn(tick)) return; // home: the gate is gone
            ReachCheckpoints(tick);
            CheckForWipe(tick);
        }

        /// <summary>A boss on a gate whose rank-up quest is taken is harder by the quest's percentages (ticket 109).</summary>
        private PartyTier QuestTierFor(EnemyDefinition enemy, PartyTier tier)
        {
            var quest = _gate.TakingQuest ? _gate.Definition.RankUpQuest : null;
            if (quest == null || enemy.Boss == null) return tier;
            return new PartyTier
            {
                HealthPercent = (int)((long)(tier?.HealthPercent ?? 100) * quest.BossHealthPercent / 100),
                DamagePercent = (int)((long)(tier?.DamagePercent ?? 100) * quest.BossDamagePercent / 100),
                SpawnPercent = tier?.SpawnPercent ?? 100,
            };
        }

        private bool IsGone(EnemyId id) => !_enemiesById.TryGetValue(id, out var enemy) || enemy.Health <= 0;

        private bool AnyoneStandingIn(RoomRect room)
        {
            foreach (var player in _players)
                if (player.IsAlive && !player.Away && room.Contains(player.Position)) return true;
            return false;
        }

        private void ReachCheckpoints(int tick)
        {
            var checkpoints = _gate.Layout.Checkpoints;
            var radius = _gate.Definition.CheckpointRadius;
            for (var c = 0; c < checkpoints.Count; c++)
            {
                foreach (var player in _players)
                {
                    var key = (player.Id.Value, c);
                    var inside = player.IsAlive && !player.Away && Flat(player.Position - checkpoints[c].Position).Length <= radius;
                    if (!inside)
                    {
                        _gate.Inside.Remove(key);
                        continue;
                    }
                    if (!_gate.Inside.Add(key)) continue; // already here: only arriving counts

                    if (!_gate.CheckpointActivated[c])
                    {
                        _gate.CheckpointActivated[c] = true;
                        _events.Add(new CheckpointActivated(tick, c, player.Id));
                    }
                    if (PresentCount() >= 2) BringBackTheFallen(c, tick);
                }
            }
        }

        /// <summary>Co-op: a living teammate has reached checkpoint <paramref name="checkpoint"/>; everyone down returns there.</summary>
        private void BringBackTheFallen(int checkpoint, int tick)
        {
            foreach (var fallen in _players)
            {
                if (fallen.IsAlive || fallen.Away) continue;
                StandUp(fallen, _gate.Layout.Checkpoints[checkpoint].Position, revive: true);
                _events.Add(new PlayerRevived(tick, fallen.Id, checkpoint, PlayerRevived.NoLimit));
            }
        }

        private void CheckForWipe(int tick)
        {
            var present = 0;
            var standing = 0;
            foreach (var player in _players)
            {
                if (player.Away) continue;
                present++;
                if (player.IsAlive) standing++;
            }
            if (standing > 0 || present == 0)
            {
                _gate.WipeAtTick = 0; // anyone standing means no wipe
                return;
            }
            if (_gate.WipeAtTick == 0)
            {
                if (present < 2) return; // a solo death is the player's to answer
                // Once a wipe is pending it happens, even if a teammate's connection drops meanwhile.
                _gate.WipeAtTick = tick + Math.Max(1, SecondsToTicks(_gate.Definition.WipeDelaySeconds));
                return;
            }
            if (tick < _gate.WipeAtTick) return;

            _gate.WipeAtTick = 0;
            ResetRooms(_gate, onlyUnfinished: true);
            var checkpoint = GateLatestCheckpoint();
            foreach (var player in _players)
                if (!player.Away) StandUp(player, _gate.View.LatestCheckpointPosition, revive: true);
            _events.Add(new GateWiped(tick, checkpoint));
        }

        // --- Snapshots ----------------------------------------------------------------------------

        private void WriteGate(BinaryWriter w)
        {
            w.Write(_gate != null);
            if (_gate == null) return;
            w.Write(_gate.Definition.Id);
            w.Write(_gate.Seed);
            w.Write(_gate.FloorIndex);
            w.Write(_gate.Attempt);
            w.Write(_gate.WipeAtTick);
            w.Write(_gate.ClearAnnounced);
            w.Write(_gate.ReturnAtTick);
            w.Write(_gate.XpPercent);
            w.Write(_gate.TakingQuest);
            w.Write(_gate.StairsLock);
            w.Write(_gate.AwakeTicks);
            w.Write(_gate.Camp != null);
            if (_gate.Camp != null)
            {
                w.Write(_gate.Camp.Delta);
                w.Write(_gate.Camp.Votes.Count);
                foreach (var vote in _gate.Camp.Votes.OrderBy(v => v.Key)) { w.Write(vote.Key); w.Write(vote.Value); }
                w.Write(_gate.Camp.Meals.Count);
                foreach (var meal in _gate.Camp.Meals.OrderBy(v => v.Key)) { w.Write(meal.Key); w.Write(meal.Value); }
            }
            w.Write(_gate.EntranceMeal != null);
            if (_gate.EntranceMeal != null)
            {
                w.Write(_gate.EntranceMeal.Meals.Count);
                foreach (var meal in _gate.EntranceMeal.Meals.OrderBy(v => v.Key)) { w.Write(meal.Key); w.Write(meal.Value); }
            }
            w.Write(_gate.RevivesUsed.Count);
            foreach (var pair in _gate.RevivesUsed.OrderBy(p => p.Key.Value))
            {
                w.Write(pair.Key.Value);
                w.Write(pair.Value);
            }
            w.Write(_gate.Inside.Count);
            foreach (var (player, checkpoint) in _gate.Inside.OrderBy(k => k.player).ThenBy(k => k.checkpoint))
            {
                w.Write(player);
                w.Write(checkpoint);
            }
            WriteRaid(w, _gate.Floors[0].Raid); // a raid is on the first floor
            w.Write(_gate.Floors.Length);
            foreach (var floor in _gate.Floors) WriteFloor(w, floor);
        }

        /// <summary>One floor's own state: its rooms and checkpoints.</summary>
        private static void WriteFloor(BinaryWriter w, GateRun floor)
        {
            w.Write(floor.Rooms.Length);
            for (var room = 0; room < floor.Rooms.Length; room++)
            {
                w.Write((byte)floor.Rooms[room]);
                w.Write(floor.RoomTidyAtTick[room]);
                w.Write(floor.RoomElites[room]);
                WriteIds(w, floor.RoomEnemies[room].Select(e => e.Value));
            }
            w.Write(floor.CheckpointActivated.Length);
            foreach (var activated in floor.CheckpointActivated) w.Write(activated);
            w.Write(floor.OpenedChests.Count);
            foreach (var chest in floor.OpenedChests.OrderBy(c => c.room).ThenBy(c => c.index).ThenBy(c => c.player)) { w.Write(chest.room); w.Write(chest.index); w.Write(chest.player); }
        }

        /// <summary>Reads a gate run without touching this world's state; the caller swaps it in once the whole snapshot has parsed.</summary>
        private GateRun ReadGate(BinaryReader r)
        {
            if (!r.ReadBoolean()) return null;
            var id = r.ReadString();
            var definition = _config.Gates.FirstOrDefault(g => g.Id == id)
                             ?? throw new FormatException($"The snapshot names gate '{id}', which this world does not have.");
            var seed = r.ReadUInt32();
            if (seed != 0u && definition.Shuffle != null) definition = definition.Rolled(seed); // the same layout the host rolled (ticket 78)
            var floorIndex = r.ReadInt32();
            var attempt = r.ReadInt32();
            var wipeAt = r.ReadInt32();
            var cleared = r.ReadBoolean();
            var returnAt = r.ReadInt32();
            var xpPercent = r.ReadInt32();
            var takingQuest = r.ReadBoolean();
            var stairsLock = r.ReadBoolean();
            var awakeTicks = r.ReadInt32();
            CampVote camp = null;
            if (r.ReadBoolean())
            {
                camp = new CampVote { Delta = r.ReadInt32() };
                for (int i = 0, n = ReadCount(r); i < n; i++) camp.Votes[r.ReadInt32()] = r.ReadBoolean();
                for (int i = 0, n = ReadCount(r); i < n; i++) camp.Meals[r.ReadInt32()] = r.ReadString();
            }
            CampVote entranceMeal = null;
            if (r.ReadBoolean())
            {
                entranceMeal = new CampVote();
                for (int i = 0, n = ReadCount(r); i < n; i++) entranceMeal.Meals[r.ReadInt32()] = r.ReadString();
            }
            var revives = new Dictionary<PlayerId, int>();
            for (int i = 0, n = ReadCount(r); i < n; i++) revives[new PlayerId(r.ReadInt32())] = r.ReadInt32();
            var inside = new List<(int, int)>();
            for (int i = 0, n = ReadCount(r); i < n; i++) inside.Add((r.ReadInt32(), r.ReadInt32()));

            var floorCount = definition.FloorCount;
            var raidProbe = new GateRun { Definition = definition };
            ReadRaid(r, raidProbe);
            var count = ReadCount(r);
            if (count != floorCount || floorIndex < 0 || floorIndex >= floorCount) throw new FormatException("The gate has a different number of floors here.");
            var floors = new GateRun[count];
            for (var f = 0; f < count; f++)
            {
                var floorDefinition = definition.FloorAt(f);
                var layout = new GateLayout(floorDefinition);
                var run = new GateRun { Definition = floorDefinition, Layout = layout, Floors = floors, FloorIndex = f };
                run.View = new GateState(this, floorDefinition, layout);
                ReadFloor(r, run);
                floors[f] = run;
            }
            var current = floors[floorIndex];
            current.Attempt = attempt;
            current.Seed = seed;
            current.WipeAtTick = wipeAt;
            current.ClearAnnounced = cleared;
            current.ReturnAtTick = returnAt;
            current.XpPercent = xpPercent;
            current.TakingQuest = takingQuest;
            current.StairsLock = stairsLock;
            current.AwakeTicks = awakeTicks;
            current.Camp = camp;
            current.EntranceMeal = entranceMeal;
            foreach (var pair in revives) current.RevivesUsed[pair.Key] = pair.Value;
            foreach (var key in inside) current.Inside.Add(key);
            floors[0].Raid = raidProbe.Raid;
            return current;
        }

        private void ReadFloor(BinaryReader r, GateRun run)
        {
            var layout = run.Layout;
            var rooms = ReadCount(r);
            if (rooms != run.Definition.Rooms.Count) throw new FormatException("The gate has a different number of rooms here.");
            run.Rooms = new RoomState[rooms];
            run.RoomEnemies = new List<EnemyId>[rooms];
            run.RoomTidyAtTick = new int[rooms];
            run.RoomElites = new int[rooms];
            for (var room = 0; room < rooms; room++)
            {
                var state = r.ReadByte();
                if (state > (byte)RoomState.Cleared) throw new FormatException("Unknown room state.");
                run.Rooms[room] = (RoomState)state;
                run.RoomTidyAtTick[room] = r.ReadInt32();
                run.RoomElites[room] = r.ReadInt32();
                run.RoomEnemies[room] = ReadIds(r).Select(e => new EnemyId(e)).ToList();
            }
            var checkpoints = ReadCount(r);
            if (checkpoints != layout.Checkpoints.Count) throw new FormatException("The gate has a different number of checkpoints here.");
            run.CheckpointActivated = new bool[checkpoints];
            for (var c = 0; c < checkpoints; c++) run.CheckpointActivated[c] = r.ReadBoolean();
            for (int i = 0, n = ReadCount(r); i < n; i++) run.OpenedChests.Add((r.ReadInt32(), r.ReadInt32(), r.ReadInt32()));
        }
    }
}
