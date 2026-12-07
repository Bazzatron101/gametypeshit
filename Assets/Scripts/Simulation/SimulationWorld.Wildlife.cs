using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// Life out in the land (ticket 171, ADR 0038): herds of wild animals at the wild sites, and roaming packs of a region's monsters away
    /// from any gate. Both are the host's (<see cref="RunsLeaks"/>), exist only while their ground is loaded (ticket 40), and come back a while
    /// after they are killed: an animal where its herd lives, a pack somewhere else in its region. Neither ever comes into a settlement's
    /// reach: a town is safe.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private const int WildlifeCheckEveryTicks = 30;

        /// <summary>The prefix of a wild animal's <c>LeakedFrom</c>: <c>wild:</c> and its site's index.</summary>
        public const string WildPrefix = "wild:";

        /// <summary>The prefix of a roaming pack's <c>LeakedFrom</c>: <c>pack:</c>, its region, <c>#</c> and its slot.</summary>
        public const string PackPrefix = "pack:";

        private readonly Dictionary<AnimalDefinition, EnemyDefinition> _animalEnemies = new Dictionary<AnimalDefinition, EnemyDefinition>();
        private readonly List<Enemy> _wildScratch = new List<Enemy>();

        /// <summary>A roaming pack's slot: how many times it has come back, where it roams from now (a pack site's index, -1 for none yet), and its wait.</summary>
        private struct PackSlot
        {
            public int Generation;
            public int Site;
            public bool Filled;
            public int NextTick;
        }

        private readonly SortedDictionary<string, PackSlot> _packs = new SortedDictionary<string, PackSlot>(StringComparer.Ordinal);
        private List<(Vec3 at, string region)> _packSites;
        private Dictionary<string, List<EnemyDefinition>> _regionKinds;

        /// <summary>Every wild animal in the game (ticket 171).</summary>
        public IReadOnlyList<AnimalDefinition> Animals => _config.Animals ?? Array.Empty<AnimalDefinition>();

        // --- Wild animals ----------------------------------------------------------------------------------

        /// <summary>The species that live at a site: those whose habitats name its habitat, in id order.</summary>
        private List<AnimalDefinition> AnimalsFor(string habitat) =>
            (_config.Animals ?? Array.Empty<AnimalDefinition>()).Where(a => a != null && a.Habitats.Contains(habitat)).OrderBy(a => a.Id, StringComparer.Ordinal).ToList();

        private readonly Dictionary<string, List<AnimalDefinition>> _animalsByHabitat = new Dictionary<string, List<AnimalDefinition>>(StringComparer.Ordinal);
        private string[] _wildKeys;
        private readonly Dictionary<string, List<Enemy>> _byLeak = new Dictionary<string, List<Enemy>>(StringComparer.Ordinal);
        private static readonly List<Enemy> NoEnemies = new List<Enemy>();

        /// <summary>The species of the herd at site <paramref name="index"/>, or null when nothing lives on its kind of land.</summary>
        public AnimalDefinition AnimalAtSite(int index)
        {
            var sites = _config.Overworld?.WildSites;
            if (sites == null || index < 0 || index >= sites.Count) return null;
            var habitat = sites[index].Habitat ?? "";
            if (!_animalsByHabitat.TryGetValue(habitat, out var kinds)) _animalsByHabitat[habitat] = kinds = AnimalsFor(habitat);
            return kinds.Count == 0 ? null : kinds[(int)(Mix((uint)index, 0x171u, 3u) % (uint)kinds.Count)];
        }

        /// <summary>Every overworld enemy by what it belongs to (its <c>LeakedFrom</c>), in one pass: the checks below look each group up.</summary>
        private void GroupByLeak()
        {
            foreach (var list in _byLeak.Values) list.Clear();
            foreach (var e in _enemies)
            {
                if (e.LeakedFrom == null) continue;
                if (!_byLeak.TryGetValue(e.LeakedFrom, out var list)) _byLeak[e.LeakedFrom] = list = new List<Enemy>();
                list.Add(e);
            }
        }

        /// <summary>How many animals the herd at site <paramref name="index"/> has when whole.</summary>
        public int HerdSizeAt(int index)
        {
            var animal = AnimalAtSite(index);
            if (animal == null) return 0;
            var low = Math.Max(1, animal.HerdMin);
            var high = Math.Max(low, animal.HerdMax);
            return low + (int)(Mix((uint)index, 0x171u, 4u) % (uint)(high - low + 1));
        }

        private EnemyDefinition EnemyFor(AnimalDefinition animal)
        {
            if (!_animalEnemies.TryGetValue(animal, out var enemy)) _animalEnemies[animal] = enemy = animal.ToEnemy();
            return enemy;
        }

        private void UpdateWildlife(int tick)
        {
            if (!RunsLeaks || !InOverworld || (tick - 1) % WildlifeCheckEveryTicks != 0) return; // from the first tick on
            var overworld = _config.Overworld;
            var rules = overworld.Wildlife ?? new WildlifeDefinition();
            var wait = Math.Max(1, SecondsToTicks(rules.RespawnSeconds));
            if (_wildKeys == null || _wildKeys.Length != overworld.WildSites.Count)
            {
                _wildKeys = new string[overworld.WildSites.Count];
                for (var i = 0; i < _wildKeys.Length; i++) _wildKeys[i] = WildPrefix + i;
            }
            GroupByLeak();
            for (var i = 0; i < overworld.WildSites.Count; i++)
            {
                var site = overworld.WildSites[i];
                if (site == null) continue;
                var key = _wildKeys[i];
                var mine = _byLeak.TryGetValue(key, out var group) ? group : NoEnemies;
                if (!IsGroundLoaded(site.Position))
                {
                    if (mine.Count == 0 && !_leaks.ContainsKey(key)) continue;
                    foreach (var e in mine) DespawnEnemy(e.Id);
                    _leaks.Remove(key);
                    continue;
                }
                var alive = 0;
                foreach (var e in mine) if (e.Health > 0) alive++;
                var animal = AnimalAtSite(i);
                if (animal == null) continue;
                var herd = HerdSizeAt(i);
                _leaks.TryGetValue(key, out var state);
                if (!state.filled)
                {
                    foreach (var dead in mine) if (dead.Health <= 0) DespawnEnemy(dead.Id);
                    for (var n = alive; n < herd; n++) SpawnAnimal(animal, site, i, n, tick);
                    _leaks[key] = (true, 0);
                    continue;
                }
                if (alive >= herd)
                {
                    if (state.nextTick != 0) _leaks[key] = (true, 0);
                    continue;
                }
                if (state.nextTick == 0) { _leaks[key] = (true, tick + wait); continue; }
                if (tick < state.nextTick) continue;
                foreach (var dead in mine) if (dead.Health <= 0) DespawnEnemy(dead.Id);
                SpawnAnimal(animal, site, i, alive, tick);
                _leaks[key] = (true, alive + 1 < herd ? tick + wait : 0);
            }
        }

        private void SpawnAnimal(AnimalDefinition animal, WildSite site, int siteIndex, int n, int tick)
        {
            var rules = _config.Overworld.Wildlife ?? new WildlifeDefinition();
            var at = SpotNear(site.Position, rules.WanderRadius * 0.5f, Mix((uint)siteIndex, (uint)n, (uint)tick)) ?? site.Position;
            var id = SpawnEnemy(EnemyFor(animal), at);
            var enemy = _enemiesById[id];
            enemy.LeakedFrom = WildPrefix + siteIndex;
            enemy.Home = site.Position;
            enemy.Leash = rules.WanderRadius;
            enemy.WanderGoal = enemy.Position;
            enemy.WanderAtTick = tick + (int)(Mix((uint)id.Value, 9u, 0u) % 120u);
        }

        /// <summary>A walkable spot within <paramref name="radius"/> of <paramref name="centre"/>, outside every settlement, picked by <paramref name="seed"/>; null with none found.</summary>
        private Vec3? SpotNear(Vec3 centre, float radius, uint seed)
        {
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var h = Mix(seed, (uint)attempt, 0x51u);
                var angle = (h % 3600u) / 3600f * 2f * MathF.PI;
                var distance = radius * ((h >> 12) % 1000u) / 1000f;
                var p = centre + new Vec3(MathF.Cos(angle) * distance, 0f, MathF.Sin(angle) * distance);
                if (Ground.IsWalkable(p) && !InsideASettlement(p)) return p;
            }
            return null;
        }

        /// <summary>
        /// A wild animal's turn (ticket 171): it runs from the nearest hunter within its flee distance until none is within its calm distance,
        /// and otherwise grazes, wandering to a new spot near home now and then. It never attacks.
        /// </summary>
        private void UpdateAnimal(Enemy enemy, int tick)
        {
            var animal = enemy.Definition.Animal;
            var threat = NearestLivePlayer(enemy.Position, out var distance);
            var fleeing = threat != null && (distance <= animal.FleeDistance || (enemy.BackingOff && distance <= animal.CalmDistance));
            enemy.BackingOff = fleeing; // in snapshots: it is running
            if (fleeing)
            {
                var away = Flat(enemy.Position - threat.Position);
                var length = away.Length;
                var direction = length > Epsilon ? away * (1f / length) : enemy.Facing;
                FaceTowards(enemy, direction);
                StepAnimal(enemy, direction, animal.FleeSpeed * TickDelta);
                return;
            }
            var rules = _config.Overworld?.Wildlife ?? new WildlifeDefinition();
            if (tick >= enemy.WanderAtTick)
            {
                // A few steps on to fresh grass, or back towards home when it has strayed: it mostly stands and grazes.
                var home = enemy.Home ?? enemy.Position;
                var strayed = Flat(enemy.Position - home).Length > rules.WanderRadius;
                enemy.WanderGoal = strayed ? home : SpotNear(enemy.Position, Math.Min(6f, rules.WanderRadius), Mix((uint)enemy.Id.Value, (uint)tick, 0xA11u)) ?? enemy.Position;
                var span = Math.Max(0f, rules.GrazeSecondsMax - rules.GrazeSecondsMin);
                enemy.WanderAtTick = tick + Math.Max(1, SecondsToTicks(rules.GrazeSecondsMin + span * (Mix((uint)enemy.Id.Value, (uint)tick, 7u) % 1000u) / 1000f));
            }
            var toGoal = Flat(enemy.WanderGoal - enemy.Position);
            var gap = toGoal.Length;
            if (gap < 0.3f) return;
            FaceTowards(enemy, toGoal * (1f / gap));
            StepAnimal(enemy, toGoal * (1f / gap), Math.Min(animal.MoveSpeed * TickDelta, gap));
        }

        /// <summary>
        /// An animal's step: straight, sliding along what it cannot cross when the ground settles everyone (no way-finding: it only grazes and
        /// runs, so a search would cost the host for nothing), and never into a settlement's reach.
        /// </summary>
        private void StepAnimal(Enemy enemy, Vec3 direction, float step)
        {
            var next = enemy.Position + direction * step;
            if (InsideASettlement(next) && !InsideASettlement(enemy.Position)) return;
            enemy.Position = next;
        }

        /// <summary>A hunted animal's drops (ticket 171): its own list, rolled for the hunter who killed it.</summary>
        private void DropAnimalProduce(Enemy enemy, Player hunter, int tick)
        {
            var animal = enemy.Definition.Animal;
            if (animal == null || hunter == null) return;
            var n = 0u;
            foreach (var drop in animal.Drops)
            {
                n++;
                if (drop == null || MaterialById(drop.MaterialId) == null) continue;
                var roll = Mix((uint)tick, (uint)enemy.Id.Value, 0xD00u + n);
                if (roll % 100u >= (uint)Math.Clamp(drop.ChancePercent, 0, 100)) continue;
                var low = Math.Max(0, drop.Min);
                var high = Math.Max(low, drop.Max);
                var count = low + (int)((roll >> 8) % (uint)(high - low + 1));
                AddMaterial(hunter, drop.MaterialId, count);
                if (count > 0) _events.Add(new AnimalProduceTaken(tick, hunter.Id, enemy.Id, drop.MaterialId, count));
            }
        }

        /// <summary>Ticket 171: every animal has a unique id, a known habitat, some health, and drops only materials the game has.</summary>
        private void ValidateAnimals()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var animal in _config.Animals ?? Array.Empty<AnimalDefinition>())
            {
                if (animal == null || string.IsNullOrWhiteSpace(animal.Id)) throw new ArgumentException("An animal has no Id.", nameof(_config));
                if (!ids.Add(animal.Id)) throw new ArgumentException($"Animal '{animal.Id}' is defined twice.", nameof(_config));
                if (animal.MaxHealth < 1) throw new ArgumentException($"Animal '{animal.Id}': MaxHealth must be at least 1.", nameof(_config));
                foreach (var habitat in animal.Habitats)
                    if (Array.IndexOf(Habitats.All, habitat) < 0) throw new ArgumentException($"Animal '{animal.Id}': unknown habitat '{habitat}'.", nameof(_config));
                foreach (var drop in animal.Drops)
                    if (drop == null || MaterialById(drop.MaterialId) == null) throw new ArgumentException($"Animal '{animal.Id}' drops '{drop?.MaterialId}', which is no material.", nameof(_config));
            }
        }

        // --- Towns are safe ------------------------------------------------------------------------------

        /// <summary>Whether <paramref name="p"/> lies within any settlement's reach (ticket 171: no monster or pack comes in).</summary>
        public bool InsideASettlement(Vec3 p)
        {
            var places = _config.Overworld?.Places;
            if (places == null) return false;
            foreach (var place in places)
                if (place != null && place.Radius > 0f && Flat(p - place.Position).Length <= place.Radius) return true;
            return false;
        }

        // --- Roaming packs -------------------------------------------------------------------------------

        /// <summary>
        /// The places a pack may roam from (ticket 171): a jittered grid over the map, each outside every settlement (with a margin) and clear of
        /// every gate, in the region of its nearest gate. The same every time.
        /// </summary>
        public IReadOnlyList<(Vec3 at, string region)> PackSites
        {
            get
            {
                if (_packSites != null) return _packSites;
                _packSites = new List<(Vec3, string)>();
                var overworld = _config.Overworld;
                var rules = overworld?.Packs;
                if (overworld == null || rules == null || overworld.MapWidth <= 0f || overworld.Gates.Count == 0) return _packSites;
                var spacing = Math.Max(50f, rules.SiteSpacing);
                var columns = (int)(overworld.MapWidth / spacing);
                var rows = (int)(overworld.MapDepth / spacing);
                for (var j = 0; j < rows; j++)
                for (var i = 0; i < columns; i++)
                {
                    var h = Mix((uint)i, (uint)j, 0x9AC4u);
                    var at = new Vec3(overworld.MapOriginX + (i + 0.2f + 0.6f * (h % 1000u) / 1000f) * spacing, 0f,
                        overworld.MapOriginZ + (j + 0.2f + 0.6f * ((h >> 10) % 1000u) / 1000f) * spacing);
                    var clear = true;
                    foreach (var place in overworld.Places)
                        if (place != null && Flat(at - place.Position).Length <= place.Radius + rules.TownMargin) { clear = false; break; }
                    GateSite nearest = null;
                    var nearestDistance = float.MaxValue;
                    foreach (var gate in overworld.Gates)
                    {
                        if (gate == null) continue;
                        var d = Flat(at - gate.Entrance).Length;
                        if (d < rules.GateClearance) clear = false;
                        if (d < nearestDistance) { nearestDistance = d; nearest = gate; }
                    }
                    if (clear && nearest?.Region != null) _packSites.Add((at, nearest.Region));
                }
                return _packSites;
            }
        }

        /// <summary>The monsters a region's packs are made of: every kind its gates place (no bosses), sorted by name; matched to its rank by its own gates.</summary>
        public IReadOnlyList<EnemyDefinition> PackKindsOf(string region)
        {
            if (_regionKinds == null)
            {
                _regionKinds = new Dictionary<string, List<EnemyDefinition>>(StringComparer.Ordinal);
                foreach (var site in _config.Overworld?.Gates ?? new List<GateSite>())
                {
                    if (site?.Region == null) continue;
                    var gate = (_config.Gates ?? Array.Empty<GateDefinition>()).FirstOrDefault(g => g.Id == site.GateId);
                    if (gate == null) continue;
                    if (!_regionKinds.TryGetValue(site.Region, out var list)) _regionKinds[site.Region] = list = new List<EnemyDefinition>();
                    foreach (var kind in LeakKinds(gate)) if (!list.Contains(kind)) list.Add(kind);
                }
                foreach (var list in _regionKinds.Values) list.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            }
            return region != null && _regionKinds.TryGetValue(region, out var kinds) ? kinds : (IReadOnlyList<EnemyDefinition>)Array.Empty<EnemyDefinition>();
        }

        private void UpdatePacks(int tick)
        {
            if (!RunsLeaks || !InOverworld) return;
            var rules = _config.Overworld.Packs;
            if (rules == null || rules.PacksPerRegion <= 0 || rules.PackSize <= 0) return;
            if ((tick - 1) % WildlifeCheckEveryTicks != 0) return;
            var sites = PackSites;
            if (sites.Count == 0) return;
            var wait = Math.Max(1, SecondsToTicks(rules.RespawnSeconds));
            var wanderTicks = Math.Max(1, SecondsToTicks(rules.WanderSeconds));
            foreach (var region in sites.Select(s => s.region).Distinct().OrderBy(r => r, StringComparer.Ordinal).ToList())
            {
                var kinds = PackKindsOf(region);
                if (kinds.Count == 0) continue;
                for (var slot = 0; slot < rules.PacksPerRegion; slot++)
                {
                    var key = $"{PackPrefix}{region}#{slot}";
                    _packs.TryGetValue(key, out var state);
                    if (!_packs.ContainsKey(key)) state.Site = -1;
                    var mine = _wildScratch;
                    mine.Clear();
                    var alive = 0;
                    foreach (var e in _enemies)
                    {
                        if (e.LeakedFrom != key) continue;
                        mine.Add(e);
                        if (e.Health > 0) alive++;
                    }

                    if (state.Filled && state.Site >= 0 && !IsGroundLoaded(sites[state.Site].at))
                    {
                        foreach (var e in mine) DespawnEnemy(e.Id); // its ground is gone: so is the pack, until it comes back
                        state.Filled = false;
                        state.Site = -1;
                        _packs[key] = state;
                        continue;
                    }
                    if (state.Filled && alive == 0)
                    {
                        if (state.NextTick == 0) state.NextTick = tick + wait; // killed: the wait starts
                        else if (tick >= state.NextTick)
                        {
                            foreach (var e in mine) DespawnEnemy(e.Id);
                            state.Generation++;
                            state.Filled = false;
                            state.NextTick = 0;
                        }
                        _packs[key] = state;
                        continue;
                    }
                    if (!state.Filled)
                    {
                        var site = ChoosePackSite(sites, region, slot, state.Generation, state.Site);
                        if (site < 0) { _packs[key] = state; continue; }
                        state.Site = site;
                        state.Filled = true;
                        state.NextTick = 0;
                        for (var n = 0; n < rules.PackSize; n++)
                        {
                            var kind = kinds[(int)(Mix(StableHash(key), (uint)state.Generation, (uint)n) % (uint)kinds.Count)];
                            var at = SpotNear(sites[site].at, 6f, Mix(StableHash(key), (uint)n, (uint)tick)) ?? sites[site].at;
                            if (!Ground.IsWalkable(at)) continue;
                            var id = SpawnEnemy(kind, at);
                            var enemy = _enemiesById[id];
                            enemy.LeakedFrom = key;
                            enemy.Home = sites[site].at;
                            enemy.Leash = rules.Leash;
                        }
                        _packs[key] = state;
                        continue;
                    }
                    // Roaming: now and then the pack's home moves to another spot near its site; with nobody to chase they walk there together.
                    if ((tick / WildlifeCheckEveryTicks + slot * 7) % Math.Max(1, wanderTicks / WildlifeCheckEveryTicks) == 0)
                    {
                        var home = SpotNear(sites[state.Site].at, rules.WanderRadius, Mix(StableHash(key), (uint)state.Generation, (uint)(tick / wanderTicks))) ?? sites[state.Site].at;
                        foreach (var e in mine) if (e.Health > 0) e.Home = home;
                    }
                }
            }
        }

        /// <summary>
        /// Where a slot's pack comes (back) to: of its region's sites whose ground is loaded, the one its slot and generation pick, not the one
        /// it was last at when another will do. -1 when none is loaded.
        /// </summary>
        private int ChoosePackSite(IReadOnlyList<(Vec3 at, string region)> sites, string region, int slot, int generation, int last)
        {
            var best = -1;
            var bestScore = 0u;
            for (var i = 0; i < sites.Count; i++)
            {
                if (sites[i].region != region || !IsGroundLoaded(sites[i].at) || !Ground.IsWalkable(sites[i].at)) continue;
                if (NearAnyPlayer(sites[i].at, PackKeepsAwayWhenSpawning)) continue; // it comes out of sight, not under a hunter's nose
                var score = Mix((uint)slot, (uint)generation, (uint)i) | 1u;
                if (i == last) score >>= 8; // somewhere else, if it can
                if (score > bestScore) { bestScore = score; best = i; }
            }
            // Two slots of a region never share a site.
            if (best >= 0)
                foreach (var pair in _packs)
                    if (pair.Value.Filled && pair.Value.Site == best && pair.Key != $"{PackPrefix}{region}#{slot}") return -1;
            return best;
        }

        /// <summary>A pack never appears this close to a hunter, in metres (ticket 171).</summary>
        public const float PackKeepsAwayWhenSpawning = 200f;

        private bool NearAnyPlayer(Vec3 p, float within)
        {
            foreach (var player in _players) if (!player.Away && Flat(player.Position - p).Length < within) return true;
            return false;
        }

        private void WritePacks(BinaryWriter w)
        {
            w.Write(_packs.Count);
            foreach (var pair in _packs)
            {
                w.Write(pair.Key);
                w.Write(pair.Value.Generation);
                w.Write(pair.Value.Site);
                w.Write(pair.Value.Filled);
                w.Write(pair.Value.NextTick);
            }
        }

        private static List<(string key, int generation, int site, bool filled, int nextTick)> ReadPacks(BinaryReader r)
        {
            var list = new List<(string, int, int, bool, int)>();
            for (int i = 0, n = ReadCount(r); i < n; i++) list.Add((r.ReadString(), r.ReadInt32(), r.ReadInt32(), r.ReadBoolean(), r.ReadInt32()));
            return list;
        }

        private void RestorePacks(IEnumerable<(string key, int generation, int site, bool filled, int nextTick)> packs)
        {
            _packs.Clear();
            foreach (var (key, generation, site, filled, nextTick) in packs)
                _packs[key] = new PackSlot { Generation = generation, Site = site, Filled = filled, NextTick = nextTick };
        }
    }

    /// <summary>A hunter took what a hunted animal left (ticket 171).</summary>
    public sealed class AnimalProduceTaken : SimulationEvent
    {
        public PlayerId Player { get; }
        public EnemyId Animal { get; }
        public string MaterialId { get; }
        public int Count { get; }

        public AnimalProduceTaken(int tick, PlayerId player, EnemyId animal, string materialId, int count) : base(tick)
        {
            Player = player;
            Animal = animal;
            MaterialId = materialId;
            Count = count;
        }
    }
}
