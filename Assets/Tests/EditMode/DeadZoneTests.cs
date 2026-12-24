using System;
using System.IO;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // Dead zones (Gor, 24 Dec): the file format, the warning and the strike,
    // and that the player can always get through in time.
    public class DeadZoneTests
    {
        private const float Dt = 0.02f;

        // A 12 x 4 m room; the zone is `width` m of it, from wall to wall.
        private static LevelData Parse(string width, string extra = "", int format = 5) =>
            LevelParser.Parse("{ \"format\": " + format + ", \"spawn\": [-5, 0], \"exit\": [5, 0], \"room\": [[-6,-2],[6,-2],[6,2],[-6,2]], "
                + "\"zones\": [{ \"at\": [0,0], \"size\": [" + width + ",4]" + extra + " }] }", "test");

        private static LevelData TestLevel()
        {
            string root = Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
            return LevelParser.Parse(File.ReadAllText(Path.Combine(root, "Assets", "Editor", "Resources", "Levels", "test-moving-6-dead-zone.json")), "test-moving-6");
        }

        [Test]
        public void Zones_NeedFormat5_AndAFairWarning()
        {
            var zone = Parse("3").Zones[0];
            Assert.AreEqual(2.1f, zone.Warn);
            Assert.AreEqual(1f, zone.Rest);
            StringAssert.Contains("\"format\": 5", Assert.Throws<LevelFormatException>(() => Parse("3", format: 4)).Message);
            Assert.Throws<LevelFormatException>(() => Parse("3", ", \"warn\": 0.5"));
            Assert.Throws<LevelFormatException>(() => Parse("3", ", \"rest\": -1"));
        }

        [Test]
        public void Clock_WarnsWithThreeBeats_StrikesAndRests()
        {
            var clock = new ZoneClock(new LevelZone { Warn = 2f, Rest = 1f });
            Assert.IsFalse(clock.Advance(5f, inside: false));
            Assert.AreEqual(ZoneClock.Phase.Quiet, clock.Now, "it waits for the player");

            Assert.IsFalse(clock.Advance(5f, inside: true), "stepping in never kills");
            Assert.AreEqual(ZoneClock.Phase.Warning, clock.Now);
            float killedAt = -1f;
            int beats = 0;
            for (float t = Dt; killedAt < 0f && t < 5f; t += Dt)
            {
                if (clock.Advance(Dt, inside: true)) killedAt = t;
                beats = Math.Max(beats, clock.BeatsSounded);
            }
            Assert.AreEqual(3, beats);
            Assert.AreEqual(2f, killedAt, 0.05f);

            Assert.IsFalse(clock.Advance(Dt, inside: false), "outside is safe");
            clock.Advance(ZoneClock.StrikeSeconds, inside: false);
            Assert.AreEqual(ZoneClock.Phase.Rest, clock.Now);
            Assert.IsFalse(clock.Advance(0.5f, inside: true));
            clock.Advance(0.6f, inside: true);
            clock.Advance(Dt, inside: true);
            Assert.AreEqual(ZoneClock.Phase.Warning, clock.Now, "still inside: it starts again");
        }

        [Test]
        public void Clock_StartedWarning_StrikesEvenWhenThePlayerLeft()
        {
            var clock = new ZoneClock(new LevelZone { Warn = 1f, Rest = 1f });
            clock.Advance(Dt, inside: true);
            for (int i = 0; i < 60; i++) Assert.IsFalse(clock.Advance(Dt, inside: false));
            Assert.AreEqual(1, clock.Strikes);
        }

        [Test]
        public void LevelCheck_RefusesAZoneThatCantBeCrossedInTime()
        {
            Assert.IsEmpty(LevelCheck.Problems(Parse("3"), 0.3f));
            var tooWide = LevelCheck.Problems(Parse("4.2"), 0.3f);
            Assert.IsTrue(tooWide.Exists(p => p.Contains("strikes before")), string.Join("; ", tooWide));
            Assert.IsEmpty(LevelCheck.Problems(Parse("4.2", ", \"warn\": 3"), 0.3f));
            var onSpawn = LevelCheck.Problems(Parse("11", ", \"warn\": 9"), 0.3f);
            Assert.IsTrue(onSpawn.Exists(p => p.Contains("spawn is inside")), string.Join("; ", onSpawn));
        }

        // Test level 6: walks `way` at the player's 2.2 m/s. Dead?
        private static bool Dies(params Vec2[] way)
        {
            var level = TestLevel();
            var clocks = new[] { new ZoneClock(level.Zones[0]), new ZoneClock(level.Zones[1]) };
            var player = way[0];
            int next = 1;
            for (float t = 0f; t < 15f; t += Dt)
            {
                if (next < way.Length)
                {
                    var left = way[next] - player;
                    bool there = left.Length <= 2.2f * Dt;
                    var to = there ? way[next] : player + left * (2.2f * Dt / left.Length);
                    Assert.GreaterOrEqual(LevelCheck.ClearanceAt(level, to), 0.15f, $"the way runs into something at {to.X}, {to.Y}");
                    player = to;
                    if (there) next++;
                }
                for (int z = 0; z < clocks.Length; z++)
                    if (clocks[z].Advance(Dt, new Polygon(level.Zones[z].Points).Contains(player))) return true;
            }
            Assert.AreEqual(way.Length, next, "never got there");
            return false;
        }

        [Test]
        public void TestLevel_IsSurvivedByKnowingTheWay_AndNoCornerIsSafe()
        {
            var door1 = new Vec2(-3.95f, 0);
            Assert.IsFalse(Dies(door1, new Vec2(-0.8f, 1.5f), new Vec2(0, 1.5f), new Vec2(0, -2.4f), new Vec2(0.95f, -2.4f),
                new Vec2(2.3f, -1.55f), new Vec2(2.7f, -1.55f), new Vec2(4.6f, -1.5f), new Vec2(5.1f, 2)), "straight through both rooms");
            foreach (var spot in new[] { new Vec2(-3.6f, 3.3f), new Vec2(-1.1f, 3.3f), new Vec2(-3.6f, -3.3f), new Vec2(-1.1f, -3.3f), new Vec2(-3.1f, -2.2f) })
                Assert.IsTrue(Dies(door1, new Vec2(spot.X, 0), spot), $"{spot.X}, {spot.Y} is a hiding place");
            Assert.IsFalse(Dies(door1, new Vec2(-3f, 0), door1), "changing your mind at the door is allowed");
        }

        [Test]
        public void Triangles_FillTheWholeShape()
        {
            var shapes = new[]
            {
                new[] { new Vec2(0, 0), new Vec2(4, 0), new Vec2(4, 1), new Vec2(1, 1), new Vec2(1, 3), new Vec2(0, 3) }, // L
                new[] { new Vec2(0, 3), new Vec2(1, 3), new Vec2(1, 1), new Vec2(4, 1), new Vec2(4, 0), new Vec2(0, 0) }, // clockwise
                TestLevel().Room, // spurs with doorways
                Shapes.Circle(Vec2.Zero, 2f),
            };
            foreach (var points in shapes)
            {
                var shape = new Polygon(points);
                var t = shape.Triangles();
                Assert.AreEqual((points.Length - 2) * 3, t.Length);
                float area = 0f;
                for (int i = 0; i < t.Length; i += 3)
                {
                    float piece = new Polygon(new[] { points[t[i]], points[t[i + 1]], points[t[i + 2]] }).SignedArea();
                    Assert.GreaterOrEqual(piece, -1e-4f, "a triangle is the wrong way round");
                    area += piece;
                }
                Assert.AreEqual(Math.Abs(shape.SignedArea()), area, 1e-2f);
            }
        }
    }
}
