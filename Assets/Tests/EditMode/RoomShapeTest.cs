using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace HunterSystem.Tests
{
    /// <summary>Room shapes (ticket 75): L-rooms, round chambers, halls with alcoves and T-junctions; the floor keeps everyone inside, and doorways must open onto it.</summary>
    public class RoomShapeTest
    {
        private static RoomPart Part(float x, float z, float w, float l) => new RoomPart { Offset = new Vec3(x, 0f, z), Width = w, Length = l };

        private static RoomDefinition L() => Shaped(16f, 16f, RoomShape.Parts, Part(0f, -4f, 16f, 8f), Part(-4f, 4f, 8f, 8f));
        private static RoomDefinition Round() => Shaped(14f, 14f, RoomShape.Round);
        private static RoomDefinition Alcoves() => Shaped(18f, 20f, RoomShape.Parts, Part(0f, 0f, 10f, 20f), Part(-7f, -5f, 4f, 4f), Part(-7f, 5f, 4f, 4f), Part(7f, -5f, 4f, 4f), Part(7f, 5f, 4f, 4f));
        private static RoomDefinition T() => Shaped(18f, 16f, RoomShape.Parts, Part(0f, 4f, 18f, 8f), Part(0f, -4f, 6f, 8f));

        private static RoomDefinition Shaped(float w, float l, RoomShape shape, params RoomPart[] parts)
        {
            var room = new RoomDefinition { Width = w, Length = l, Shape = shape };
            room.Parts.AddRange(parts);
            return room;
        }

        private static RoomDefinition Plain(float w = 10f, float l = 10f) => new RoomDefinition { Width = w, Length = l };

        private static GateLayout One(RoomDefinition room)
        {
            var gate = new GateDefinition { Id = "g", Name = "G" };
            gate.Rooms.Add(room);
            return new GateLayout(gate);
        }

        // Floor point, in the room's own coordinates from its centre.
        private static bool Walkable(GateLayout layout, float x, float z) => layout.Ground.KindAt(layout.Rooms[0].Centre + new Vec3(x, 0f, z)) == GroundKind.Walkable;

        [Test]
        public void AnLRoomHasFloorOnItsTwoArmsAndNoneInTheCornerBetween()
        {
            var layout = One(L());

            Assert.That(Walkable(layout, 0f, -4f), Is.True, "the bar");
            Assert.That(Walkable(layout, -4f, 4f), Is.True, "the column");
            Assert.That(Walkable(layout, 4f, 4f), Is.False, "the missing corner");
            Assert.That(Walkable(layout, 7.9f, -0.1f), Is.True, "the bar's far end");
            Assert.That(Walkable(layout, 7.9f, 0.1f), Is.False, "just above it");
        }

        [Test]
        public void ARoundChamberIsACircleInItsBox()
        {
            var layout = One(Round());

            Assert.That(Walkable(layout, 0f, 0f), Is.True);
            Assert.That(Walkable(layout, 6.9f, 0f), Is.True, "the edge of the circle");
            Assert.That(Walkable(layout, 5f, 5f), Is.False, "the box's corner is outside the circle");
            Assert.That(Walkable(layout, 4.8f, 4.8f), Is.True, "but 6.8 m from the middle is inside");
        }

        [Test]
        public void AHallWithAlcovesHasEachAlcoveAndNoFloorBetweenThem()
        {
            var layout = One(Alcoves());

            Assert.That(Walkable(layout, 0f, 9f), Is.True, "the hall");
            foreach (var (x, z) in new[] { (-7f, -5f), (-7f, 5f), (7f, -5f), (7f, 5f) }) Assert.That(Walkable(layout, x, z), Is.True, $"alcove at {x}, {z}");
            Assert.That(Walkable(layout, -7f, 0f), Is.False, "the wall between two alcoves");
            Assert.That(Walkable(layout, 8.9f, 5f), Is.True);
            Assert.That(Walkable(layout, 9.5f, 5f), Is.False, "outside");
        }

        [Test]
        public void ATJunctionHasABarAndAStem()
        {
            var layout = One(T());

            Assert.That(Walkable(layout, -8f, 4f), Is.True, "the bar's west end");
            Assert.That(Walkable(layout, 8f, 4f), Is.True, "and its east end");
            Assert.That(Walkable(layout, 0f, -7f), Is.True, "the stem's end");
            Assert.That(Walkable(layout, -6f, -4f), Is.False, "beside the stem");
            Assert.That(Walkable(layout, 6f, -4f), Is.False);
        }

        [Test]
        public void WallsPushEveryoneBackInsideTheShape()
        {
            var layout = One(L());
            var inside = layout.Rooms[0].Centre + new Vec3(-4f, 0f, 4f);
            var corner = layout.Rooms[0].Centre + new Vec3(4f, 0f, 4f); // the missing corner

            var pushed = layout.Ground.Confine(inside, corner);

            Assert.That(layout.Ground.KindAt(pushed), Is.EqualTo(GroundKind.Walkable), "back on the floor");
            var round = One(Round());
            var edge = round.Ground.Confine(round.Rooms[0].Centre, round.Rooms[0].Centre + new Vec3(20f, 0f, 0f));
            Assert.That((edge - round.Rooms[0].Centre).Length, Is.EqualTo(7f).Within(0.01f), "at the circle's edge, not the box's");
        }

        [Test]
        public void ADoorwayOnTheFloorLinesUpAndOneOnTheMissingCornerIsRefused()
        {
            // The L's column ends at the north with 8 m of floor (x -8 to 0), so a doorway centred over it fits; one over the empty corner does not.
            var good = new GateDefinition { Id = "g", Name = "G" };
            good.Rooms.Add(Plain());
            good.Rooms.Add(L());
            good.Doorways.Add(new DoorwayDefinition { From = 0, Side = RoomSide.North, To = 1, Shift = 0f, Width = 3f });
            Assert.That(GateCheck.Problems(good).Where(p => p.Contains("bare wall")), Is.Empty, "the L's south edge is all floor");

            var bad = new GateDefinition { Id = "g", Name = "G" };
            bad.Rooms.Add(Plain());
            bad.Rooms.Add(L());
            bad.Rooms.Add(Plain());
            bad.Doorways.Add(new DoorwayDefinition { From = 0, Side = RoomSide.North, To = 1, Shift = 0f, Width = 3f });
            // Room 2 beyond the L's north side, centred over its empty east half: 8 m to the east of the L's centre.
            bad.Doorways.Add(new DoorwayDefinition { From = 1, Side = RoomSide.North, To = 2, Shift = 4f, Width = 3f });
            Assert.That(GateCheck.Problems(bad).Any(p => p.Contains("bare wall")), Is.True, "a doorway where the L has no floor");
        }

        [Test]
        public void APartThatSticksOutOfItsBoxOrAPartlessRoomIsRefused()
        {
            var outside = Shaped(10f, 10f, RoomShape.Parts, Part(0f, 0f, 14f, 4f));
            var empty = Shaped(10f, 10f, RoomShape.Parts);

            Assert.That(GateCheck.Problems(Single(outside)).Any(p => p.Contains("sticks out")), Is.True);
            Assert.That(GateCheck.Problems(Single(empty)).Any(p => p.Contains("has none")), Is.True);
        }

        private static GateDefinition Single(RoomDefinition room)
        {
            var gate = new GateDefinition { Id = "g", Name = "G" };
            gate.Rooms.Add(room);
            return gate;
        }

        [Test]
        public void ThroughTheDoorwayIntoARoundChamberAndOnIsOpenFloorWithNoGapAtTheCurve()
        {
            var gate = new GateDefinition { Id = "g", Name = "G" };
            gate.Rooms.Add(Plain());
            gate.Rooms.Add(Round());
            gate.Doorways.Add(new DoorwayDefinition { From = 0, Side = RoomSide.North, To = 1, Shift = 0f, Width = 3f });
            var layout = new GateLayout(gate);
            var round = layout.Rooms[1];
            var from = new Vec3(layout.Rooms[0].Centre.X, 0f, layout.Rooms[0].MaxZ - 1f);
            var into = new Vec3(round.Centre.X, 0f, round.Centre.Z);

            Assert.That(GroundPath.IsClear(layout.Ground, from, into), Is.True, "walk straight through the doorway to the middle");
            foreach (var x in new[] { -1.4f, 0f, 1.4f }) // across the doorway's width
                Assert.That(layout.Ground.KindAt(new Vec3(round.Centre.X + x, 0f, round.MinZ + 0.1f)), Is.EqualTo(GroundKind.Walkable), $"at x {x}");
            Assert.That(layout.WallPieces(1).Any(w => System.Math.Abs((w.x1 + w.x2) / 2f - round.Centre.X) < 1f && (w.z1 + w.z2) / 2f < round.MinZ + 0.6f), Is.False, "no wall across the way in");
        }

        [Test]
        public void TheOutlineHasWallsOnlyWhereThereIsNoFloorBeyond()
        {
            var layout = One(L());

            var walls = layout.WallPieces(0);
            var length = walls.Sum(w => System.Math.Abs(w.x2 - w.x1) + System.Math.Abs(w.z2 - w.z1));

            Assert.That(length, Is.EqualTo(64f).Within(0.1f), "an L's boundary is as long as its box's perimeter (16 x 4)");
            Assert.That(One(T()).WallPieces(0).Sum(w => System.Math.Abs(w.x2 - w.x1) + System.Math.Abs(w.z2 - w.z1)), Is.EqualTo(2 * (18f + 16f)).Within(0.1f), "a T's outline too: its notches are corners");
            Assert.That(One(Round()).WallPieces(0).Count, Is.EqualTo(24), "a circle is a ring of short pieces");
        }

        [Test]
        public void ARoomTurnsWithItsShape()
        {
            var turned = L();
            turned.Turned = true;
            var layout = One(turned);

            // Unturned the column stands on the west half at the north; a quarter turn clockwise puts it on the north half at the east.
            Assert.That(Walkable(layout, -4f, -4f), Is.True, "the bar now runs north to south on the west");
            Assert.That(Walkable(layout, 4f, 4f), Is.True, "the column's block lies north-east");
            Assert.That(Walkable(layout, 4f, -4f), Is.False, "and the notch is south-east");
        }

        [Test]
        public void TheFourNewPiecesExistWithTheirShapes()
        {
            RoomPieceAsset Load(string name) => AssetDatabase.FindAssets("t:RoomPieceAsset").Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<RoomPieceAsset>).FirstOrDefault(r => r != null && r.name == name.Replace(" ", ""));

            Assert.That(Load("L Room")?.Shape, Is.EqualTo(RoomShape.Parts));
            Assert.That(Load("Round Chamber")?.Shape, Is.EqualTo(RoomShape.Round));
            Assert.That(Load("Alcove Hall")?.Parts.Count, Is.EqualTo(5));
            Assert.That(Load("T Junction")?.Parts.Count, Is.EqualTo(2));
            var definition = Load("T Junction").ToDefinition(null, new Dictionary<UnityEngine.ScriptableObject, EnemyDefinition>());
            Assert.That(definition.Shape, Is.EqualTo(RoomShape.Parts));
            Assert.That(definition.Parts.Count, Is.EqualTo(2));
            Assert.That(GateCheck.Problems(Single(definition)).Any(p => p.Contains("bare wall") || p.Contains("sticks out")), Is.False);
        }
    }
}
