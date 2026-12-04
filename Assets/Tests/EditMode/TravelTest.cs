using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Every hunter rides a horse (tickets 90, 156). Mounting up goes 16 m/s for everyone. A horse keeps the ground rules of
    /// ticket 42: it follows the ground, does not climb, and stops at a cliff or water; a hit unseats the rider. The coat of the
    /// horse is the rider's choice, made once, saved and seen by guests.
    /// </summary>
    public class TravelTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 Start = new Vec3(100f, 0f, 0f);

        private static readonly PlayerCommand Toggle = new PlayerCommand(0f, 0f, toggleMount: true);
        private static readonly PlayerCommand East = new PlayerCommand(1f, 0f);
        private static PlayerCommand Coat(int coat) => new PlayerCommand(0f, 0f, action: PlayerAction.ChooseHorseCoat(coat));

        /// <summary>20 x 1 cells of 10 m from (0, -5): the map runs from x 0 to 200. Cell 15 (x 150 to 160) is <paramref name="obstacle"/>.</summary>
        private static HeightmapGround Ground(GroundKind obstacle) =>
            new HeightmapGround(0f, -5f, 10f, 20, 1, new float[42], Enumerable.Range(0, 20).Select(i => i == 15 ? obstacle : GroundKind.Walkable).ToArray());

        private static SimulationConfig Config(IGround ground = null) => new SimulationConfig
        {
            TickRate = 60, PlayerMoveSpeed = 5f, MountSpeed = 16f, HorseCoatCount = 6,
            Hub = new HubDefinition { Centre = new Vec3(-500f, 0f, 0f) },
            Overworld = new OverworldDefinition { TownRadius = 40f },
            Ground = ground,
            Gates = new[] { new GateDefinition { Id = "den", Name = "Den", Rooms = { new RoomDefinition() } } },
        };

        private static CharacterRecord Hunter(int level = 16, int coat = 0) => new CharacterRecord { Name = "Tester", Level = level, HasMount = true, HorseCoat = coat };

        private static SimulationWorld World(int level = 16, IGround ground = null, int coat = 0)
        {
            var world = new SimulationWorld(Config(ground));
            world.AddPlayer(P, Start, Hunter(level, coat));
            Step(world, PlayerCommand.None);
            return world;
        }

        private static void Step(SimulationWorld world, PlayerCommand command, int ticks = 1)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = command });
        }

        private static PlayerState Me(SimulationWorld world) => world.GetPlayer(P);

        [Test]
        public void EveryHunterRidesAtSixteenMetresASecond()
        {
            var world = World();
            Step(world, Toggle);
            Assert.That(Me(world).IsMounted, Is.True);
            Step(world, East, 60);
            Assert.That(Me(world).Position.X - Start.X, Is.EqualTo(16f).Within(0.05f));
        }

        [Test]
        public void ARiderStopsAtACliffAndAtWater()
        {
            foreach (var obstacle in new[] { GroundKind.Blocked, GroundKind.Water })
            {
                var world = World(ground: Ground(obstacle));
                Step(world, Toggle);
                Step(world, East, 60 * 5);
                Assert.That(Me(world).Position.X, Is.LessThan(150f), obstacle + ": the horse stops");
            }
        }

        [Test]
        public void NobodyRidesOffTheMap()
        {
            var world = World(ground: Ground(GroundKind.Walkable));
            Step(world, Toggle);
            Step(world, East, 60 * 10);
            Assert.That(Me(world).Position.X, Is.LessThanOrEqualTo(200f), "the map ends at x 200");
        }

        [Test]
        public void AHitUnseatsTheRider()
        {
            var world = World();
            Step(world, Toggle);
            world.SpawnEnemy(new EnemyDefinition
            {
                Name = "Biter", MaxHealth = 100, MoveSpeed = 0f, AttackDamage = 5, AttackRange = 2f, AttackWindupSeconds = 0.1f, AttackCooldownSeconds = 10f, XpReward = 0,
            }, Start + new Vec3(0f, 0f, 1f));
            Step(world, PlayerCommand.None, 30);
            Assert.That(Me(world).IsMounted, Is.False, "put back on foot");
            Assert.That(Me(world).Position.Y, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void AGateStillPutsARiderOnFoot()
        {
            var world = World();
            Step(world, Toggle);
            world.StartGate("den");
            Step(world, PlayerCommand.None, 2);
            Assert.That(Me(world).IsMounted, Is.False);
        }

        [Test]
        public void TheCoatIsChosenOnceFromTheCoatsThereAre()
        {
            var world = World();
            Assert.That(Me(world).HorseCoat, Is.Zero, "not chosen yet");
            Step(world, Coat(0));
            Step(world, Coat(7));
            Step(world, Coat(-1));
            Assert.That(Me(world).HorseCoat, Is.Zero, "a coat the game does not have is ignored");
            Step(world, Coat(4));
            Assert.That(Me(world).HorseCoat, Is.EqualTo(4));
            Step(world, Coat(2));
            Assert.That(Me(world).HorseCoat, Is.EqualTo(4), "only once");
        }

        [Test]
        public void ANewHunterWithNoHorseYetCannotPickACoat()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Start, new CharacterRecord { Name = "Tester", Level = 3 });
            Step(world, Coat(3));
            Assert.That(Me(world).HorseCoat, Is.Zero);
        }

        [Test]
        public void TheCoatIsSavedAndSnapshotsCarryIt()
        {
            var world = World(coat: 5);
            var saved = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            Assert.That(saved.HorseCoat, Is.EqualTo(5));
            var again = new SimulationWorld(Config());
            again.AddPlayer(P, Start, saved);
            Assert.That(Me(again).HorseCoat, Is.EqualTo(5));

            var client = new SimulationWorld(Config());
            client.RestoreSnapshot(world.CaptureSnapshot());
            Assert.That(client.GetPlayer(P).HorseCoat, Is.EqualTo(5), "guests see the coat");
        }

        [Test]
        public void AHunterSavedBeforeCoatsKeepsTheirHorseAndIsAskedOnce()
        {
            var record = new CharacterRecord { Name = "Old", Level = 20, HasMount = true, HorseCoat = 3 };
            var old = CharacterCodec.Decode(CharacterCodec.EncodeVersion12ForTests(record));
            Assert.That(old.HorseCoat, Is.Zero, "an older format has none");
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Start, old);
            Assert.That(Me(world).HorseCoat, Is.Zero);
        }

        [Test]
        public void AGuestsRideIsPredictedAndAgreesWithTheHost()
        {
            const int latency = 4;
            var network = new SimulatedNetwork(latency);
            var host = new HostSession(Config(), network.HostEndpoint, _ => Start, 3);
            host.AddLocalPlayer();
            var guest = new ClientSession(Config(), network.Connect(), "rider", Hunter(16, 2));

            void Tick(PlayerCommand command, int times = 1)
            {
                for (var i = 0; i < times; i++)
                {
                    network.Advance();
                    host.Tick(PlayerCommand.None);
                    guest.Tick(command);
                }
            }

            Tick(PlayerCommand.None, latency * 3);
            var me = guest.PlayerId.Value;
            Tick(Toggle);
            Assert.That(guest.World.GetPlayer(me).IsMounted, Is.True, "predicted at once");
            Tick(East, 60);
            Tick(PlayerCommand.None, latency * 3);

            var onHost = host.World.GetPlayer(me);
            Assert.That(onHost.IsMounted, Is.True);
            Assert.That(onHost.HorseCoat, Is.EqualTo(2), "the host sees the guest's coat");
            Assert.That(guest.World.GetPlayer(me).Position.X, Is.EqualTo(onHost.Position.X).Within(1e-3f));
            Assert.That(guest.LargestCorrection, Is.LessThan(1e-3f), "never pulled back");
        }
    }
}
