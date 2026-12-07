using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Townsfolk (ticket 171): animal-folk going about every settlement. Each place has people in proportion to what it is (the guild town
    /// most, then castle towns, then villages) and how it has grown or been damaged (ticket 91). By day they walk between the market's
    /// stalls, benches, the square and doors, workers work the town's trade, shopkeepers keep their counters (ticket 172) and quest givers
    /// stand where their quest is asked (ticket 161); at night they go home and indoors. They step aside for hunters and never stand in a
    /// doorway. Everything is picked by a hash of known values, so the same world gives the same people.
    /// <para>They are the host's, like leaks: a guest's world (<see cref="RunsLeaks"/> false) only shows the ones snapshots bring, and only
    /// while their place's ground is loaded.</para>
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private const int TownsfolkCheckEveryTicks = 30;

        private sealed class Townsperson
        {
            public int Id;
            public string PlaceId;
            public int Species;
            public string Role;
            public Vec3 Position;
            public Vec3 SetOffFrom;
            public Vec3 Facing = new Vec3(0f, 0f, 1f);
            public TownsfolkActivity Activity;

            /// <summary>The spot they are heading for or at (an index into their town's spots), and a door they go through first; -1 for none.</summary>
            public int Spot = -1;
            public int Via = -1;

            /// <summary>Their home (an inside or door spot), and where a quest giver or shopkeeper stands at their post.</summary>
            public int Home = -1;
            public int Post = -1;
            public Vec3 PostAt;

            public int WaitUntilTick;
            public string QuestId;
            public string ShopId;

            /// <summary>Steering's last answer, as an enemy's (not in snapshots).</summary>
            public Vec3 Waypoint;
            public Vec3 WaypointGoal;
            public int WaypointTick = int.MinValue;
        }

        private readonly List<Townsperson> _townsfolk = new List<Townsperson>();
        private int _nextTownspersonId = 1;
        private Dictionary<string, TownLayout> _townLayouts;

        /// <summary>How many townsfolk there are now (all places with their ground loaded).</summary>
        public int TownsfolkCount => _townsfolk.Count;

        /// <summary>Copies every townsperson into <paramref name="into"/> (cleared first): for views, which read them each frame.</summary>
        public void CopyTownsfolk(List<TownspersonState> into)
        {
            into.Clear();
            foreach (var p in _townsfolk) into.Add(StateOf(p));
        }

        private static TownspersonState StateOf(Townsperson p) =>
            new TownspersonState(p.Id, p.PlaceId, p.Species, p.Role, p.Position, p.Facing, p.Activity, p.QuestId, p.ShopId);

        public TownspersonState GetTownsperson(int id)
        {
            foreach (var p in _townsfolk) if (p.Id == id) return StateOf(p);
            throw new KeyNotFoundException($"No townsperson {id}.");
        }

        /// <summary>The townsperson nearest the player within talking reach, or null (ticket 171: press E to talk).</summary>
        public TownspersonState? TownspersonInReach(PlayerId id)
        {
            if (!InOverworld || !_playersById.TryGetValue(id, out var player)) return null;
            var reach = (_config.Townsfolk ?? new TownsfolkDefinition()).TalkReach;
            Townsperson best = null;
            var bestDistance = reach;
            foreach (var p in _townsfolk)
            {
                if (p.Activity == TownsfolkActivity.Indoors) continue;
                var d = Flat(p.Position - player.Position).Length;
                if (d <= bestDistance) { bestDistance = d; best = p; }
            }
            return best == null ? (TownspersonState?)null : StateOf(best);
        }

        /// <summary>The short line a townsperson says today: from their role's list, the same all day (ticket 171). Null with none.</summary>
        public string TownsfolkLine(int townspersonId)
        {
            var p = _townsfolk.FirstOrDefault(t => t.Id == townspersonId);
            if (p == null) return null;
            var role = p.Role == TownsfolkRoles.QuestGiver ? TownsfolkRoles.Townsperson : p.Role;
            return (_config.Townsfolk ?? new TownsfolkDefinition()).LineFor(role, Mix((uint)p.Id, (uint)_day, 171u));
        }

        /// <summary>The townsfolk's species ids (ticket 171), for their looks: a townsperson's <see cref="TownspersonState.Species"/> indexes it.</summary>
        public IReadOnlyList<string> TownsfolkSpecies => (_config.Townsfolk ?? new TownsfolkDefinition()).Species;

        /// <summary>Whether a townsperson stands at a side quest's giver spot to ask it (ticket 171).</summary>
        public bool HasTownspersonFor(string questId)
        {
            foreach (var p in _townsfolk) if (p.QuestId == questId) return true;
            return false;
        }

        /// <summary>The town layout of a place, or null.</summary>
        public TownLayout TownLayoutOf(string placeId)
        {
            if (_townLayouts == null)
            {
                _townLayouts = new Dictionary<string, TownLayout>(StringComparer.Ordinal);
                foreach (var t in _config.Overworld?.Towns ?? new List<TownLayout>())
                    if (t != null && !string.IsNullOrEmpty(t.PlaceId)) _townLayouts[t.PlaceId] = t;
            }
            return placeId != null && _townLayouts.TryGetValue(placeId, out var layout) ? layout : null;
        }

        /// <summary>
        /// How many people a place has now (ticket 171): its kind's number, more for each development level (ticket 91), fewer for war
        /// damage still showing, and never fewer than its quest givers and shopkeepers.
        /// </summary>
        public int TownsfolkWanted(PlaceSite place)
        {
            var rules = _config.Townsfolk ?? new TownsfolkDefinition();
            var count = place.Kind == PlaceKind.Town ? rules.GuildTownCount : place.Kind == PlaceKind.Castle ? rules.CastleCount : rules.VillageCount;
            var percent = 100 + rules.PercentPerLevel * TownLevel(place.Id) - rules.WarDamageCutPercent * TownWarDamagePercent(place.Id) / 100;
            var wanted = (int)Math.Round(count * Math.Max(10, percent) / 100.0, MidpointRounding.AwayFromZero);
            return Math.Max(wanted, Posts(place).Count);
        }

        /// <summary>The fixed posts of a place: one per side quest asked there, then one per business counter (ticket 172).</summary>
        private List<(string role, string quest, string shop, int spot, Vec3 at)> Posts(PlaceSite place)
        {
            var posts = new List<(string, string, string, int, Vec3)>();
            foreach (var quest in _config.SideQuests ?? Array.Empty<SideQuestDefinition>())
            {
                if (quest == null) continue;
                var at = SideQuestGiverPosition(quest);
                if (at.HasValue && Flat(at.Value - place.Position).Length <= place.Radius) posts.Add((TownsfolkRoles.QuestGiver, quest.Id, null, -1, at.Value));
            }
            var layout = TownLayoutOf(place.Id);
            if (layout != null)
                for (var i = 0; i < layout.Spots.Count; i++)
                    if (layout.Spots[i].Kind == TownSpotKind.Counter) posts.Add((TownsfolkRoles.Shopkeeper, null, layout.Spots[i].Work, i, layout.Spots[i].Position));
            return posts;
        }

        private void UpdateTownsfolk(int tick)
        {
            if (!RunsLeaks || !InOverworld) return;
            if ((tick - 1) % TownsfolkCheckEveryTicks == 0) PopulateTowns(tick); // from the first tick on
            if (_townsfolk.Count == 0) return;
            foreach (var p in _townsfolk) p.SetOffFrom = p.Position;
            foreach (var p in _townsfolk) StepTownsperson(p, tick);
        }

        /// <summary>Fills each place whose ground is loaded up to its number, and empties each place whose ground is not.</summary>
        private void PopulateTowns(int tick)
        {
            foreach (var place in _config.Overworld.Places)
            {
                if (place == null) continue;
                var layout = TownLayoutOf(place.Id);
                if (layout == null || layout.Spots.Count == 0) continue;
                if (!IsGroundLoaded(place.Position))
                {
                    _townsfolk.RemoveAll(p => p.PlaceId == place.Id);
                    continue;
                }
                var have = 0;
                foreach (var p in _townsfolk) if (p.PlaceId == place.Id) have++;
                var wanted = TownsfolkWanted(place);
                for (var n = have; n < wanted; n++) SpawnTownsperson(place, layout, n, tick);
            }
        }

        private void SpawnTownsperson(PlaceSite place, TownLayout layout, int index, int tick)
        {
            var rules = _config.Townsfolk ?? new TownsfolkDefinition();
            var seed = Mix(StableHash(place.Id ?? ""), (uint)index, 0x171u);
            var p = new Townsperson
            {
                Id = _nextTownspersonId++, PlaceId = place.Id, Species = rules.Species.Count == 0 ? 0 : (int)(seed % (uint)rules.Species.Count),
                Role = TownsfolkRoles.Townsperson,
            };
            var posts = Posts(place);
            if (index < posts.Count)
            {
                var post = posts[index];
                p.Role = post.role;
                p.QuestId = post.quest;
                p.ShopId = post.shop;
                p.Post = post.spot;
                p.PostAt = post.at;
            }
            else if (layout.Work != null && layout.Spots.Any(s => s.Kind == TownSpotKind.Work) && Mix(seed, 7u, 0u) % 100u < (uint)rules.WorkerPercent)
                p.Role = TownsfolkRoles.ForWork(layout.Work);

            var homes = SpotsOf(layout, TownSpotKind.Inside);
            if (homes.Count == 0) homes = SpotsOf(layout, TownSpotKind.Door);
            p.Home = homes.Count == 0 ? -1 : homes[(int)(Mix(seed, 3u, 0u) % (uint)homes.Count)];

            if (IsNight(rules) && p.Home >= 0 && p.Post < 0 && p.QuestId == null)
            {
                p.Position = OnGround(layout.Spots[p.Home].Position);
                p.Activity = TownsfolkActivity.Indoors;
                p.Spot = p.Home;
            }
            else if (p.QuestId != null || p.Post >= 0)
            {
                p.Position = OnGround(p.PostAt);
                p.Activity = TownsfolkActivity.Standing;
                p.Spot = p.Post;
            }
            else
            {
                var open = OpenSpots(layout);
                var start = open.Count > 0 ? layout.Spots[open[(int)(Mix(seed, 5u, 0u) % (uint)open.Count)]].Position : place.Position;
                p.Position = OnGround(start);
                p.Activity = TownsfolkActivity.Standing;
            }
            p.SetOffFrom = p.Position;
            p.WaitUntilTick = tick + PauseTicks(p, tick, rules);
            _townsfolk.Add(p);
        }

        private bool IsNight(TownsfolkDefinition rules)
        {
            var hour = HourOfDay;
            return hour >= rules.NightHour || hour < rules.MorningHour;
        }

        private bool IsWorkTime(TownsfolkDefinition rules)
        {
            var hour = HourOfDay;
            return hour >= rules.WorkStartHour && hour < rules.WorkEndHour;
        }

        private static List<int> SpotsOf(TownLayout layout, TownSpotKind kind)
        {
            var list = new List<int>();
            for (var i = 0; i < layout.Spots.Count; i++) if (layout.Spots[i].Kind == kind) list.Add(i);
            return list;
        }

        /// <summary>Where someone with nothing to do goes: the stalls, the benches and the square. Never a doorway.</summary>
        private static List<int> OpenSpots(TownLayout layout)
        {
            var list = new List<int>();
            for (var i = 0; i < layout.Spots.Count; i++)
            {
                var kind = layout.Spots[i].Kind;
                if (kind == TownSpotKind.Stall || kind == TownSpotKind.Bench || kind == TownSpotKind.Square) list.Add(i);
            }
            return list;
        }

        private int PauseTicks(Townsperson p, int tick, TownsfolkDefinition rules)
        {
            var share = (Mix((uint)p.Id, (uint)tick, 11u) % 1000u) / 1000f;
            return Math.Max(1, SecondsToTicks(rules.PauseSecondsMin + share * Math.Max(0f, rules.PauseSecondsMax - rules.PauseSecondsMin)));
        }

        private void StepTownsperson(Townsperson p, int tick)
        {
            var rules = _config.Townsfolk ?? new TownsfolkDefinition();
            var layout = TownLayoutOf(p.PlaceId);
            if (layout == null) return;
            if (p.Activity != TownsfolkActivity.Walking)
            {
                if (tick >= p.WaitUntilTick || (p.Activity == TownsfolkActivity.Indoors && !IsNight(rules)) || (p.Activity != TownsfolkActivity.Indoors && IsNight(rules) && p.QuestId == null))
                    Decide(p, layout, tick, rules);
                return;
            }

            var goalIndex = p.Via >= 0 ? p.Via : p.Spot;
            var goal = goalIndex >= 0 ? layout.Spots[goalIndex].Position : p.PostAt;
            var offset = Flat(goal - p.Position);
            var distance = offset.Length;
            if (distance < 0.4f)
            {
                Arrive(p, layout, tick, rules);
                return;
            }
            var step = Math.Min(rules.WalkSpeed * TickDelta, distance);
            if (StepAside(p, offset * (1f / distance), step, rules)) return;
            var stale = tick - p.WaypointTick >= SteerEveryTicks || Flat(p.WaypointGoal - goal).Length > 1f || Flat(p.Waypoint - p.Position).Length < 0.3f;
            if (stale)
            {
                p.Waypoint = GroundPath.NextWaypoint(Ground, p.Position, goal);
                p.WaypointGoal = goal;
                p.WaypointTick = tick;
            }
            var toward = Flat(p.Waypoint - p.Position);
            var length = toward.Length;
            if (length < Epsilon) return;
            var to = p.Position + toward * (Math.Min(step, length) / length);
            p.Position = OnGround(Ground.Confine(p.SetOffFrom, to));
            p.Facing = toward * (1f / length);
        }

        /// <summary>A hunter just ahead: they step to the side instead of walking on (ticket 171). True when they did.</summary>
        private bool StepAside(Townsperson p, Vec3 heading, float step, TownsfolkDefinition rules)
        {
            foreach (var player in _players)
            {
                if (!player.IsAlive || player.Away) continue;
                var toPlayer = Flat(player.Position - p.Position);
                var d = toPlayer.Length;
                if (d > rules.StepAsideDistance || d < Epsilon) continue;
                var ahead = (toPlayer.X * heading.X + toPlayer.Z * heading.Z) / d;
                if (ahead < 0.3f) continue;
                // To the side away from the hunter.
                var side = new Vec3(-heading.Z, 0f, heading.X);
                if (side.X * toPlayer.X + side.Z * toPlayer.Z > 0f) side = new Vec3(heading.Z, 0f, -heading.X);
                var to = p.Position + side * step;
                p.Position = OnGround(Ground.Confine(p.SetOffFrom, to));
                return true;
            }
            return false;
        }

        private void Arrive(Townsperson p, TownLayout layout, int tick, TownsfolkDefinition rules)
        {
            if (p.Via >= 0)
            {
                p.Via = -1; // through the door: on to the spot
                return;
            }
            var kind = p.Spot >= 0 ? layout.Spots[p.Spot].Kind : TownSpotKind.Counter;
            if (p.Spot >= 0 && p.Spot == p.Home && IsNight(rules)) p.Activity = TownsfolkActivity.Indoors;
            else if (p.Post >= 0 || p.QuestId != null) p.Activity = TownsfolkActivity.Standing;
            else
                p.Activity = kind switch
                {
                    TownSpotKind.Bench => TownsfolkActivity.Sitting,
                    TownSpotKind.Work => TownsfolkActivity.Working,
                    TownSpotKind.Inside => TownsfolkActivity.Standing,
                    TownSpotKind.Door => TownsfolkActivity.Walking, // never stand in a doorway: decide again at once
                    _ => TownsfolkActivity.Standing,
                };
            if (p.Activity == TownsfolkActivity.Walking)
            {
                Decide(p, layout, tick, rules);
                return;
            }
            p.WaitUntilTick = tick + PauseTicks(p, tick, rules);
        }

        /// <summary>Where to go next, by the hour and their role.</summary>
        private void Decide(Townsperson p, TownLayout layout, int tick, TownsfolkDefinition rules)
        {
            var from = p.Spot;
            var seed = Mix((uint)p.Id, (uint)(tick / TownsfolkCheckEveryTicks), 0x5107u);
            int next;
            if (p.QuestId != null) { GoTo(p, layout, -1, tick, rules, stayIfThere: true); return; }
            if (IsNight(rules))
            {
                if (p.Activity == TownsfolkActivity.Indoors) { p.WaitUntilTick = tick + PauseTicks(p, tick, rules); return; }
                next = p.Home;
            }
            else if (p.Post >= 0) next = p.Post;
            else if (p.Role != TownsfolkRoles.Townsperson && p.Role != TownsfolkRoles.Shopkeeper && IsWorkTime(rules))
            {
                var work = SpotsOf(layout, TownSpotKind.Work);
                next = work.Count == 0 ? -1 : work[(int)(seed % (uint)work.Count)];
            }
            else
            {
                var open = OpenSpots(layout);
                next = open.Count == 0 ? -1 : open[(int)(seed % (uint)open.Count)];
                if (open.Count > 1 && next == from) next = open[(int)((seed + 1u) % (uint)open.Count)];
            }
            if (next < 0) { p.Activity = TownsfolkActivity.Standing; p.WaitUntilTick = tick + PauseTicks(p, tick, rules); return; }
            GoTo(p, layout, next, tick, rules, stayIfThere: next == from);
        }

        private void GoTo(Townsperson p, TownLayout layout, int spot, int tick, TownsfolkDefinition rules, bool stayIfThere)
        {
            var goal = spot >= 0 ? layout.Spots[spot].Position : p.PostAt;
            if (stayIfThere && Flat(goal - p.Position).Length < 0.6f)
            {
                p.Activity = p.Activity == TownsfolkActivity.Indoors ? TownsfolkActivity.Standing : p.Activity == TownsfolkActivity.Walking ? TownsfolkActivity.Standing : p.Activity;
                p.WaitUntilTick = tick + PauseTicks(p, tick, rules);
                return;
            }
            // Out through the door of the building they are in, and in through the door of the one they go to.
            p.Via = -1;
            var leaving = p.Spot >= 0 && layout.Spots[p.Spot].Kind == TownSpotKind.Inside ? DoorOf(layout, layout.Spots[p.Spot].Building) : -1;
            var entering = spot >= 0 && layout.Spots[spot].Kind == TownSpotKind.Inside ? DoorOf(layout, layout.Spots[spot].Building) : -1;
            p.Via = leaving >= 0 ? leaving : entering;
            if (leaving >= 0 && entering >= 0 && leaving != entering) p.Via = leaving; // the second door is gone through on the way (GroundPath finds it)
            p.Spot = spot;
            p.Activity = TownsfolkActivity.Walking;
        }

        private static int DoorOf(TownLayout layout, int building)
        {
            if (building < 0) return -1;
            for (var i = 0; i < layout.Spots.Count; i++)
                if (layout.Spots[i].Kind == TownSpotKind.Door && layout.Spots[i].Building == building) return i;
            return -1;
        }

        // --- Snapshots -----------------------------------------------------------------------------------

        private void WriteTownsfolk(BinaryWriter w, SnapshotInterest interest)
        {
            w.Write(_nextTownspersonId);
            var list = _townsfolk.Where(p => interest.IncludesTownsperson(p.Id)).ToList();
            w.Write(list.Count);
            foreach (var p in list)
            {
                w.Write(p.Id);
                w.Write(p.PlaceId ?? "");
                w.Write(p.Species);
                w.Write(p.Role ?? "");
                WriteVec(w, p.Position);
                WriteVec(w, p.Facing);
                w.Write((byte)p.Activity);
                w.Write(p.Spot);
                w.Write(p.Via);
                w.Write(p.Home);
                w.Write(p.Post);
                WriteVec(w, p.PostAt);
                w.Write(p.WaitUntilTick);
                WriteNullable(w, p.QuestId);
                WriteNullable(w, p.ShopId);
            }
        }

        private static (int next, List<Townsperson> folk) ReadTownsfolk(BinaryReader r)
        {
            var next = r.ReadInt32();
            var list = new List<Townsperson>();
            for (int i = 0, n = ReadCount(r); i < n; i++)
            {
                var p = new Townsperson
                {
                    Id = r.ReadInt32(), PlaceId = r.ReadString(), Species = r.ReadInt32(), Role = r.ReadString(), Position = ReadVec(r), Facing = ReadVec(r),
                    Activity = (TownsfolkActivity)r.ReadByte(), Spot = r.ReadInt32(), Via = r.ReadInt32(), Home = r.ReadInt32(), Post = r.ReadInt32(), PostAt = ReadVec(r),
                    WaitUntilTick = r.ReadInt32(), QuestId = ReadNullable(r), ShopId = ReadNullable(r),
                };
                if ((byte)p.Activity > (byte)TownsfolkActivity.Indoors) throw new FormatException("Unknown townsfolk activity.");
                p.SetOffFrom = p.Position;
                list.Add(p);
            }
            return (next, list);
        }

        private void RestoreTownsfolk(int next, List<Townsperson> folk)
        {
            _nextTownspersonId = Math.Max(1, next);
            _townsfolk.Clear();
            _townsfolk.AddRange(folk);
        }
    }
}
