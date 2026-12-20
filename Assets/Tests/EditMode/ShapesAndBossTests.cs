using System;
using System.Collections.Generic;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // Round and many-sided rooms and objects (Core.Shapes, world file forms
    // "circle", "sides", "arc"), and boss levels' wave limit (Core.Boss).
    public class ShapesAndBossTests
    {
        private static LevelData Parse(string body) =>
            LevelParser.Parse("{ \"format\": 2, \"spawn\": [0, 0], \"exit\": [1, 1], " + body + " }", "test");

        // Gor's rule (17 Dec): round things must reveal as a perfect circle.
        // No straight piece may stray from the true circle by more than
        // RoundTolerance, at any size a level would use.
        [TestCase(0.2f)]
        [TestCase(0.35f)]
        [TestCase(1f)]
        [TestCase(4f)]
        [TestCase(6.5f)]
        [TestCase(9f)]
        public void Circle_NeverStraysFromTheTrueCircle(float radius)
        {
            var centre = new Vec2(1, -2);
            var pts = Shapes.Circle(centre, radius);
            for (int i = 0; i < pts.Length; i++)
            {
                Assert.AreEqual(radius, Vec2.Distance(centre, pts[i]), 1e-4f, "corners sit on the circle");
                var mid = Vec2.Lerp(pts[i], pts[(i + 1) % pts.Length], 0.5f);
                Assert.LessOrEqual(radius - Vec2.Distance(centre, mid), Shapes.RoundTolerance + 1e-4f, $"piece {i} is a visible facet");
            }
            Assert.Greater(new Polygon(pts).SignedArea(), 0f, "counter-clockwise");
        }

        [Test]
        public void Regular_TriangleWithTurn90_HasItsTipAtTheTop()
        {
            var pts = Shapes.Regular(Vec2.Zero, 2f, 3, 90f);
            Assert.AreEqual(3, pts.Length);
            Assert.AreEqual(0f, pts[0].X, 1e-5f);
            Assert.AreEqual(2f, pts[0].Y, 1e-5f);
        }

        [Test]
        public void Room_Circle_IsSmoothAndCounterClockwise()
        {
            var level = Parse("\"room\": { \"circle\": 5, \"at\": [0, 0] }");
            Assert.AreEqual(Shapes.CircleSides(5f), level.Room.Length);
            Assert.Greater(level.Room.Length, 60);
            Assert.Greater(new Polygon(level.Room).SignedArea(), 0f);
            foreach (var r in level.RoomReflectivity) Assert.AreEqual(1f, r);
        }

        [Test]
        public void Room_Sides_MakesAHexagon_WithItsWallType()
        {
            var level = Parse("\"room\": { \"sides\": 6, \"radius\": 4, \"at\": [0, 0], \"type\": 0.5 }");
            Assert.AreEqual(6, level.Room.Length);
            foreach (var r in level.RoomReflectivity) Assert.AreEqual(0.5f, r);
        }

        [Test]
        public void Room_TwoArcsThatMeet_GiveOneCircle_WithEachHalfsWallType()
        {
            var level = Parse("\"room\": [" +
                "{ \"arc\": [0, 0], \"radius\": 5, \"from\": -90, \"to\": 90 }," +
                "{ \"arc\": [0, 0], \"radius\": 5, \"from\": 90, \"to\": 270, \"type\": \"silent\" } ]");
            var room = level.Room;
            for (int i = 0; i < room.Length; i++)
            {
                var a = room[i];
                var b = room[(i + 1) % room.Length];
                Assert.Greater(Vec2.Distance(a, b), 1e-3f, $"no zero-length wall at {i}");
                // The right half echoes; the left half is red.
                var mid = Vec2.Lerp(a, b, 0.5f);
                float expected = mid.X > 0 ? 1f : 0f;
                Assert.AreEqual(expected, level.RoomReflectivity[i], $"wall {i} at {mid.X:F2},{mid.Y:F2}");
            }
        }

        [Test]
        public void Room_ArcMixedWithCorners_KeepsTheCorners()
        {
            // A D shape: straight wall on the left, round on the right.
            var level = Parse("\"room\": [ [0, -3], { \"arc\": [0, 0], \"radius\": 3, \"from\": -90, \"to\": 90 }, [0, 3] ]");
            Assert.IsTrue(new Polygon(level.Room).IsSimple());
            Assert.AreEqual(9f * MathF.PI / 2f, new Polygon(level.Room).SignedArea(), 0.05f);
        }

        [Test]
        public void Object_CircleAndArcWall_AndArcDoor()
        {
            var level = Parse("\"room\": { \"circle\": 8, \"at\": [0, 0] }, " +
                "\"objects\": [ { \"kind\": \"pillar\", \"circle\": 0.4, \"at\": [3, 0] }, " +
                "{ \"kind\": \"wall\", \"arc\": [0, 0], \"radius\": 4, \"from\": 0, \"to\": 270 } ], " +
                "\"plates\": [ { \"id\": \"p\", \"at\": [-6, 0] } ], " +
                "\"doors\": [ { \"arc\": [0, 0], \"radius\": 4, \"width\": 0.16, \"from\": 269, \"to\": 361, \"plate\": \"p\" } ]");
            Assert.AreEqual(Shapes.CircleSides(0.4f), level.Objects[0].Points.Length);
            var wall = new Polygon(level.Objects[1].Points);
            Assert.IsTrue(wall.IsSimple());
            // Area of a 0.2-wide band three quarters round at radius 4.
            Assert.AreEqual(0.75f * 2f * MathF.PI * 4f * 0.2f, wall.SignedArea(), 0.02f);
            Assert.IsTrue(wall.Contains(new Vec2(0, 4)), "the band runs through the top");
            Assert.IsFalse(wall.Contains(new Vec2(0, -4)), "the gap is at the bottom");
            Assert.IsTrue(new Polygon(level.Doors[0].Points).Contains(new Vec2(0, -4)), "the door fills the gap");
        }

        [TestCase("\"room\": { \"circle\": 0, \"at\": [0, 0] }")]
        [TestCase("\"room\": { \"sides\": 2, \"radius\": 3, \"at\": [0, 0] }")]
        [TestCase("\"room\": { \"sides\": 5.5, \"radius\": 3, \"at\": [0, 0] }")]
        [TestCase("\"room\": { \"circle\": 3, \"sides\": 5, \"radius\": 3, \"at\": [0, 0] }")]
        [TestCase("\"room\": { \"at\": [0, 0] }")]
        [TestCase("\"room\": [ { \"arc\": [0, 0], \"radius\": 3, \"from\": 0, \"to\": 0 } ]")]
        [TestCase("\"room\": { \"circle\": 5, \"at\": [0, 0] }, \"objects\": [ { \"kind\": \"wall\", \"arc\": [0, 0], \"radius\": 2, \"from\": 0, \"to\": 360 } ]")]
        [TestCase("\"room\": { \"circle\": 5, \"at\": [0, 0] }, \"objects\": [ { \"kind\": \"pillar\", \"circle\": 0.3, \"at\": [2, 0], \"size\": [1, 1] } ]")]
        public void BadShapes_AreRefused_WithAMessage(string body)
        {
            var e = Assert.Throws<LevelFormatException>(() => Parse(body));
            StringAssert.StartsWith("test", e.Message);
        }

        // Many short walls must not confuse the sweep: from anywhere inside
        // a round room, the whole wall is in sight.
        [TestCase(0f, 0f)]
        [TestCase(3f, 1f)]
        [TestCase(-5.6f, 0.2f)]
        [TestCase(0.1f, -5.9f)]
        public void RoundRoom_WholeWallIsInSight_FromInside(float x, float y)
        {
            var room = Shapes.Circle(Vec2.Zero, 6f);
            var segments = RoomSegments.From(new List<SegmentSource> { new SegmentSource(room, true, null, 0) });
            var intervals = new List<VisibleInterval>();
            Visibility.Compute(new Vec2(x, y), segments, 100f, intervals);
            float seen = 0f;
            foreach (var iv in intervals) seen += (iv.T1 - iv.T0) * segments.All[iv.SegmentId].Length;
            float wall = 0f;
            foreach (var s in segments.All) wall += s.Length;
            Assert.AreEqual(wall, seen, wall * 0.01f, "seen length of the round wall");
        }

        // Older games can't read shapes or wave limits, so a file that uses
        // them must say format 2 (they then skip it: "Update the game").
        [Test]
        public void Format1File_UsingShapes_IsRefused()
        {
            var e = Assert.Throws<LevelFormatException>(() => LevelParser.Parse(
                "{ \"spawn\": [0, 0], \"exit\": [1, 1], \"room\": { \"circle\": 5, \"at\": [0, 0] } }", "old"));
            StringAssert.Contains("\"format\": 2", e.Message);
            Assert.Throws<LevelFormatException>(() => LevelParser.Parse(
                "{ \"format\": 1, \"spawn\": [0, 0], \"exit\": [1, 1], \"room\": [[-3,-3],[3,-3],[3,3],[-3,3]], \"waveLimit\": 9 }", "old"));
            Assert.AreEqual(2, LevelParser.Parse(
                "{ \"format\": 2, \"spawn\": [0, 0], \"exit\": [1, 1], \"room\": { \"circle\": 5, \"at\": [0, 0] } }", "new").Format);
        }

        [Test]
        public void BossLevels_AreEveryTenth()
        {
            Assert.IsFalse(Boss.IsBossLevel(0));
            Assert.IsFalse(Boss.IsBossLevel(9));
            Assert.IsTrue(Boss.IsBossLevel(10));
            Assert.IsFalse(Boss.IsBossLevel(11));
            Assert.IsTrue(Boss.IsBossLevel(40));
            Assert.IsTrue(Boss.IsBossLevel(50));
        }

        [Test]
        public void WaveLimit_LetsYouSendExactlyThatMany()
        {
            Assert.IsTrue(Boss.CanSendWave(0, 3));
            Assert.IsTrue(Boss.CanSendWave(2, 3));
            Assert.IsFalse(Boss.CanSendWave(3, 3), "the fourth press with a limit of 3 loses");
            Assert.IsTrue(Boss.CanSendWave(99, 0), "no limit");
            Assert.AreEqual(3, Boss.WavesLeft(0, 3));
            Assert.AreEqual(0, Boss.WavesLeft(5, 3));
            Assert.AreEqual(-1, Boss.WavesLeft(5, 0));
        }

        [Test]
        public void WaveLimit_IsParsed_AndStarsMustFitInsideIt()
        {
            var level = Parse("\"room\": [[-3,-3],[3,-3],[3,3],[-3,3]], \"waveLimit\": 10, \"stars\": { \"three\": 4, \"two\": 8 }");
            Assert.AreEqual(10, level.WaveLimit);
            Assert.IsTrue(level.HasWaveLimit);
            Assert.IsFalse(Parse("\"room\": [[-3,-3],[3,-3],[3,3],[-3,3]]").HasWaveLimit);
            Assert.Throws<LevelFormatException>(() =>
                Parse("\"room\": [[-3,-3],[3,-3],[3,3],[-3,3]], \"waveLimit\": 6, \"stars\": { \"three\": 4, \"two\": 8 }"));
            Assert.Throws<LevelFormatException>(() =>
                Parse("\"room\": [[-3,-3],[3,-3],[3,3],[-3,3]], \"waveLimit\": 0"));
        }
    }
}
