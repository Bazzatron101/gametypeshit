using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using HunterSystem.Game;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Where a world tick's time goes (ticket 148): the spread-out stress test's ten riders on Sicily (ticket 44), host and nine
    /// clients over a simulated network, timed part by part through <see cref="SimulationWorld.StepObserver"/>. It writes
    /// TestResults/world-tick-cost.md and guards nothing: the stress test holds the guard. Skipped unless HUNTER_MEASURE is 1, so the
    /// suites do not pay for it: <c>$env:HUNTER_MEASURE = '1'; pwsh scripts/test.ps1 -Filter WorldTickCostTest</c>.
    /// </summary>
    public class WorldTickCostTest
    {
        private const int Latency = 6; // ticks each way, as the stress test
        private const int MeasuredTicks = 600;
        private const int WarmUpTicks = 120;

        /// <summary>Adds up the time of each part of every step it is told about, with its own clock.</summary>
        private sealed class PhaseTimer : IStepObserver
        {
            private readonly Stopwatch _clock = new Stopwatch();
            public readonly Dictionary<string, double> Totals = new Dictionary<string, double>();
            public readonly List<string> Order = new List<string>();
            public int Steps;
            public bool Counting;

            public void StepStarted()
            {
                if (Counting) Steps++;
                _clock.Restart();
            }

            public void PhaseDone(string phase)
            {
                var ms = _clock.Elapsed.TotalMilliseconds;
                _clock.Restart();
                if (!Counting) return;
                if (!Totals.ContainsKey(phase)) { Totals[phase] = 0; Order.Add(phase); }
                Totals[phase] += ms;
            }

            public double Total => Totals.Values.Sum();
        }

        [Test, Timeout(30 * 60 * 1000)]
        public void TimeEachPartOfATickWithTenRidersOnSicily()
        {
            if (System.Environment.GetEnvironmentVariable("HUNTER_MEASURE") != "1")
                Assert.Ignore("A measurement, run on its own: set HUNTER_MEASURE=1 (see the class comment).");
            var continent = AssetDatabase.LoadAssetAtPath<OverworldAsset>(SpreadOutStressTest.ContinentPath);
            if (continent == null || !continent.IsBaked || !File.Exists(continent.TilePath(SpreadOutStressTest.FirstBakedTile(continent))))
                Assert.Ignore("The continent's tiles are not built here: Hunter System > Overworld > Rebuild Continent Scene.");

            var hostConfig = SpreadOutStressTest.ContentConfig();
            var hostGround = continent.CreateTiledGround();
            continent.ApplyTo(hostConfig, hostGround);
            var centres = TenPlaces(hostConfig.Overworld);
            var hostStreamer = new TileStreamer(hostGround, SpreadOutStressTest.LoadGround(continent), 600f, 800f);
            hostStreamer.LoadNow(centres);
            var spread = centres.Select(c => Circling(hostGround, c)).ToList();
            var network = new SimulatedNetwork(Latency);
            var host = new HostSession(hostConfig, network.HostEndpoint, id => spread[id.Value - 1].start);
            var hostId = host.AddLocalPlayer();

            var clients = new List<(ClientSession session, SpreadOutStressTest.Rider rider, TileStreamer streamer)>();
            for (var i = 1; i < spread.Count; i++)
            {
                var config = SpreadOutStressTest.ContentConfig();
                var ground = continent.CreateTiledGround();
                continent.ApplyTo(config, ground);
                var streamer = new TileStreamer(ground, SpreadOutStressTest.LoadGround(continent), 600f, 800f);
                streamer.LoadNow(new[] { spread[i].start });
                clients.Add((new ClientSession(config, network.Connect(), $"rider-{i}"), spread[i].rider, streamer));
            }

            var hostPhases = new PhaseTimer();
            var clientPhases = new PhaseTimer();
            host.World.StepObserver = hostPhases;
            var clock = new Stopwatch();
            double hostTickMs = 0, clientTickMs = 0;
            for (var tick = 0; tick < WarmUpTicks + MeasuredTicks; tick++)
            {
                var counting = tick >= WarmUpTicks;
                hostPhases.Counting = clientPhases.Counting = counting;
                network.Advance();
                if (tick == 30) foreach (var id in host.World.PlayerIds) host.World.GrantMount(id);

                var command = spread[0].rider.Drive(host.World, hostId, tick);
                clock.Restart();
                host.Tick(command);
                if (counting) hostTickMs += clock.Elapsed.TotalMilliseconds;
                hostStreamer.Update(host.World.PlayerIds.Select(id => host.World.GetPlayer(id).Position));

                foreach (var (session, rider, streamer) in clients)
                {
                    var me = session.PlayerId;
                    var next = session.IsJoined && me.HasValue ? rider.Drive(session.World, me.Value, tick) : PlayerCommand.None;
                    if (session.World != null) session.World.StepObserver = clientPhases;
                    clock.Restart();
                    session.Tick(next);
                    if (counting) clientTickMs += clock.Elapsed.TotalMilliseconds;
                    if (session.IsJoined && me.HasValue && session.World.HasPlayer(me.Value)) streamer.Update(new[] { session.World.GetPlayer(me.Value).Position });
                }
            }

            Assert.That(clients.All(c => c.session.IsJoined), Is.True, "every rider joined");
            Assert.That(host.World.PlayerIds.Count(), Is.EqualTo(spread.Count));

            var b = new StringBuilder();
            b.AppendLine($"# World tick cost ({spread.Count} riders on Sicily, {MeasuredTicks} ticks after {WarmUpTicks} to settle)");
            b.AppendLine();
            b.AppendLine(Invariant($"Host tick (step, companions, snapshots): **{hostTickMs / MeasuredTicks:0.000} ms**; of that the world step {hostPhases.Total / MeasuredTicks:0.000} ms, so snapshots and the rest {(hostTickMs - hostPhases.Total) / MeasuredTicks:0.000} ms."));
            b.AppendLine(Invariant($"A client tick, on average: **{clientTickMs / MeasuredTicks / clients.Count:0.000} ms**, running {clientPhases.Steps / (double)MeasuredTicks / clients.Count:0.0} steps a tick (its own and the replays after each snapshot), {clientPhases.Total / clientPhases.Steps:0.000} ms a step."));
            b.AppendLine();
            b.AppendLine("| Part of a step | Host, ms a step | Client, ms a step |");
            b.AppendLine("|---|---|---|");
            foreach (var phase in hostPhases.Order)
            {
                clientPhases.Totals.TryGetValue(phase, out var c);
                b.AppendLine(Invariant($"| {phase} | {hostPhases.Totals[phase] / hostPhases.Steps:0.0000} | {(clientPhases.Steps > 0 ? c / clientPhases.Steps : 0):0.0000} |"));
            }
            b.AppendLine(Invariant($"| **whole step** | **{hostPhases.Total / hostPhases.Steps:0.0000}** | **{(clientPhases.Steps > 0 ? clientPhases.Total / clientPhases.Steps : 0):0.0000}** |"));
            // What the ground costs: lookups at every enemy and player, with the bridges and without.
            var points = host.World.EnemyIds.Select(id => host.World.GetEnemy(id).Position).Concat(host.World.PlayerIds.Select(id => host.World.GetPlayer(id).Position)).ToList();
            double TimeLookups()
            {
                var watch = Stopwatch.StartNew();
                for (var round = 0; round < 100; round++)
                    foreach (var p in points) { hostGround.HeightAt(p); hostGround.KindAt(p); }
                return watch.Elapsed.TotalMilliseconds * 1000.0 / (100 * points.Count);
            }
            var withBridges = TimeLookups();
            var bridges = hostGround.Bridges;
            hostGround.Bridges = System.Array.Empty<BridgeDeck>();
            var withoutBridges = TimeLookups();
            hostGround.Bridges = bridges;
            var onDeckTiles = points.Count(p => hostGround.DeckTiles.Contains(hostGround.TileAt(p)));
            b.AppendLine();
            b.AppendLine(Invariant($"On the host at the end: {host.World.EnemyIds.Count} enemies, {host.World.PlayerIds.Count()} players, {bridges.Count} bridges; {onDeckTiles} of those {points.Count} stand on a tile near a bridge."));
            b.AppendLine(Invariant($"One HeightAt plus KindAt at those places: {withBridges:0.00} µs with the bridges, {withoutBridges:0.00} µs without."));
            // What one client's snapshot costs the host, part by part: with the map's fog (about once a second) and without (the rest).
            var viewer = host.World.PlayerIds.Last();
            foreach (var withFog in new[] { true, false })
            {
                var interest = host.World.InterestOf(viewer, host.InterestRadius);
                if (!withFog) interest = interest.WithoutMapFog();
                var world = host.World.CaptureSnapshot(interest);
                var baseline = host.World.CaptureSnapshot(interest);
                var capture = Stopwatch.StartNew();
                for (var i = 0; i < 50; i++) world = host.World.CaptureSnapshot(interest);
                var captureMs = capture.Elapsed.TotalMilliseconds / 50;
                var encode = Stopwatch.StartNew();
                byte[] message = null;
                for (var i = 0; i < 50; i++) message = Wire.Snapshot(new SnapshotMessage { Tick = host.World.Tick, World = world }, baseline);
                var encodeMs = encode.Elapsed.TotalMilliseconds / 50;
                b.AppendLine(Invariant($"One client's snapshot {(withFog ? "with" : "without")} the map's fog: the world {world.Length} bytes, {captureMs:0.000} ms to capture, {encodeMs:0.000} ms to compress against the last ({message.Length} bytes)."));
            }
            var report = b.ToString();
            TestContext.WriteLine(report);
            var path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "TestResults", "world-tick-cost.md"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, report);
        }

        /// <summary>
        /// Every gate on the map first (their monsters leak round them), then named places, as far from each other as can be: the
        /// overworld's busy case. Not the roads, so it does not depend on them (ticket 124).
        /// </summary>
        private static List<Vec3> TenPlaces(OverworldDefinition overworld)
        {
            var gates = overworld.Gates.Where(g => g != null).Select(g => g.Entrance).ToList();
            var places = overworld.Places.Where(p => p != null).Select(p => p.Position).ToList();
            Assume.That(gates.Count + places.Count, Is.GreaterThanOrEqualTo(HostSession.MaxPlayers), "ten gates and places on the map");
            var chosen = gates.Take(HostSession.MaxPlayers).ToList();
            while (chosen.Count < HostSession.MaxPlayers)
                chosen.Add(places.Where(s => !chosen.Contains(s)).OrderByDescending(s => chosen.Count == 0 ? 0f : chosen.Min(c => Flat(s - c))).First());
            return chosen;
        }

        /// <summary>A rider starting on the nearest walkable ground to <paramref name="centre"/> and circling 80 m round it.</summary>
        private static (Vec3 start, SpreadOutStressTest.Rider rider) Circling(IGround ground, Vec3 centre)
        {
            var start = centre;
            for (var r = 5f; r < 200f && !ground.IsWalkable(start); r += 5f)
                for (var i = 0; i < 16; i++)
                {
                    var p = centre + new Vec3(r * (float)System.Math.Cos(i * System.Math.PI / 8), 0f, r * (float)System.Math.Sin(i * System.Math.PI / 8));
                    if (ground.IsWalkable(p)) { start = p; break; }
                }
            var route = Enumerable.Range(0, 8).Select(i => centre + new Vec3(80f * (float)System.Math.Cos(i * System.Math.PI / 4), 0f, 80f * (float)System.Math.Sin(i * System.Math.PI / 4))).ToList();
            return (start, new SpreadOutStressTest.Rider { Route = route, Next = 0, LastProgressAt = start });
        }

        private static float Flat(Vec3 v) => new Vec3(v.X, 0f, v.Z).Length;

        private static string Invariant(System.FormattableString text) => System.FormattableString.Invariant(text);
    }
}
