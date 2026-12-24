using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // Sliding walls and hunters (Gor, 22 Dec): their world file format, the
    // way they walk, and the test levels in Editor/Resources.
    public class MoversTests
    {
        private const string Head = "\"spawn\": [-3, 0], \"exit\": [3, 0], \"room\": [[-4,-2],[4,-2],[4,2],[-4,2]], ";
        private const float Dt = 0.02f;

        private static LevelData Parse(string body, int format = 3) =>
            LevelParser.Parse("{ \"format\": " + format + ", " + Head + body + " }", "test");

        private static LevelMover Mover(string extra = "") =>
            Parse("\"movers\": [{ \"at\": [0,-1], \"size\": [0.4,1], \"path\": [[0,1]], \"speed\": 1" + extra + " }]").Movers[0];

        private static IEnumerable<string> TestLevels()
        {
            string root = Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
            return Directory.GetFiles(Path.Combine(root, "Assets", "Editor", "Resources", "Levels"), "test-moving-*.json");
        }

        private static RoomSegments Segments(LevelData level, Vec2 hunterAt, out int hunterFirst)
        {
            var sources = new List<SegmentSource> { new SegmentSource(level.Room, true, level.RoomReflectivity, 0) };
            hunterFirst = level.Room.Length;
            foreach (var o in level.Objects)
            {
                sources.Add(new SegmentSource(o.Points, false, null, (int)o.Kind));
                hunterFirst += o.Points.Length;
            }
            foreach (var d in level.Doors)
            {
                sources.Add(new SegmentSource(d.Points, false, null, (int)LevelObjectKind.Door));
                hunterFirst += d.Points.Length;
            }
            sources.Add(new SegmentSource(level.Hunters[0].ShapeAt(hunterAt), false, null, 0));
            return RoomSegments.From(sources);
        }

        // Runs a noise hunter; after each step `each` sees where it is.
        private static void Run(LevelData level, NoiseChase chase, float seconds, Action<Vec2> each = null, bool doorsOpen = false)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                var segments = Segments(level, chase.Position, out int first);
                chase.Advance(Dt, segments.All, first, level.Hunters[0].Shape.Length, d => doorsOpen);
                each?.Invoke(chase.Position);
            }
        }

        [Test]
        public void Parse_ReadsMoversAndHunters()
        {
            var level = Parse("\"movers\": [{ \"kind\": \"box\", \"type\": \"silent\", \"at\": [0,-1], \"path\": [[0,1]], \"wait\": 0.5 }],"
                + "\"hunters\": [{ \"kind\": \"noise\", \"at\": [2,1] }, { \"at\": [1,1], \"path\": [[2,1],[2,-1]], \"loop\": true, \"every\": 0.6 }]");
            Assert.AreEqual(0f, level.Movers[0].Reflectivity);
            Assert.AreEqual(2, level.Movers[0].Stops.Length);
            Assert.AreEqual(0.5f, level.Movers[0].Wait);
            Assert.AreEqual(HunterKind.Noise, level.Hunters[0].Kind);
            Assert.AreEqual(0.25f, level.Hunters[0].Radius, 1e-4f);
            Assert.AreEqual(HunterKind.Patrol, level.Hunters[1].Kind);
            Assert.IsTrue(level.Hunters[1].Loop);
        }

        [Test]
        public void Parse_RefusesWhatCannotWork()
        {
            const string mover = "\"movers\": [{ \"at\": [0,-1], \"size\": [0.4,1], \"path\": [[0,1]] }]";
            StringAssert.Contains("\"format\": 3", Assert.Throws<LevelFormatException>(() => Parse(mover, format: 2)).Message);
            foreach (var bad in new[]
            {
                "\"movers\": [{ \"at\": [0,0], \"size\": [1,1] }]",                                       // nowhere to go
                "\"movers\": [{ \"at\": [0,0], \"size\": [1,1], \"path\": [[0,0]] }]",                    // same place
                "\"movers\": [{ \"at\": [0,0], \"size\": [1,1], \"path\": [[0,1]], \"speed\": 0 }]",
                "\"movers\": [{ \"at\": [0,0], \"size\": [1,1], \"path\": [[0,1]], \"speed\": 5 }]",
                "\"movers\": [{ \"at\": [0,0], \"points\": [[0,0],[1,0],[0,1]], \"path\": [[0,1]] }]",
                "\"hunters\": [{ \"kind\": \"noise\", \"at\": [0,0], \"path\": [[1,0]] }]",
                "\"hunters\": [{ \"kind\": \"patrol\", \"at\": [0,0] }]",
                "\"hunters\": [{ \"kind\": \"ghost\", \"at\": [0,0] }]",
                "\"sources\": [{ \"at\": [0,0], \"sound\": \"growl\" }]",
            })
                Assert.Throws<LevelFormatException>(() => Parse(bad), bad);
        }

        [Test]
        public void Walker_GoesThereAndBack_AndRestsAtEachStop()
        {
            var w = new PathWalker(Mover(", \"wait\": 1"));
            w.Advance(1f);
            Assert.AreEqual(0f, w.Position.Y, 1e-3f);
            w.Advance(1.5f);
            Assert.AreEqual(1f, w.Position.Y, 1e-3f, "resting at the far stop");
            Assert.AreEqual(1, w.Arrivals);
            w.Advance(1.5f);
            Assert.AreEqual(0f, w.Position.Y, 1e-3f, "on the way back");
        }

        [Test]
        public void Walker_Loop_ReturnsToTheFirstStop_AndReverseTurnsRound()
        {
            var level = Parse("\"hunters\": [{ \"at\": [0,0], \"path\": [[1,0],[1,1],[0,1]], \"loop\": true, \"speed\": 1 }]");
            var w = new PathWalker(level.Hunters[0]);
            w.Advance(3.5f);
            Assert.AreEqual(0f, w.Position.X, 1e-3f);
            Assert.AreEqual(0.5f, w.Position.Y, 1e-3f);
            w.Reverse();
            w.Advance(1f);
            Assert.AreEqual(0.5f, w.Position.X, 1e-3f, "back past [0,1] towards [1,1]");
            Assert.AreEqual(1f, w.Position.Y, 1e-3f);
        }

        [Test]
        public void Walker_CopyCanBeThrownAway()
        {
            var w = new PathWalker(Mover());
            var copy = w;
            copy.Advance(0.5f);
            Assert.AreEqual(-1f, w.Position.Y, 1e-4f);
        }

        [Test]
        public void Body_Touches_AtItsEdgeAndInside()
        {
            var m = Mover();
            Assert.IsTrue(m.Touches(Vec2.Zero, Vec2.Zero, 0.1f), "the middle of a big block");
            Assert.IsTrue(m.Touches(Vec2.Zero, new Vec2(0.3f, 0f), 0.15f));
            Assert.IsFalse(m.Touches(Vec2.Zero, new Vec2(0.4f, 0f), 0.15f));
        }

        [Test]
        public void Segments_MoveInPlace_KeepingTheirIds()
        {
            var s = RoomSegments.From(new[] { new SegmentSource(Shapes.Regular(Vec2.Zero, 1f, 4, 0f), false, null, 2) });
            int version = s.Version;
            s.MoveTo(1, new Vec2(5, 5), new Vec2(6, 5));
            Assert.AreEqual(5f, s.All[1].A.X);
            Assert.AreEqual(1, s.All[1].Id);
            Assert.AreEqual(2, s.All[1].MaterialId);
            Assert.AreNotEqual(version, s.Version);
        }

        [Test]
        public void LevelCheck_FindsAMoverThatHitsAWall_OrShutsTheWayForGood()
        {
            Assert.IsEmpty(LevelCheck.Problems(Parse("\"movers\": [{ \"at\": [0,-1], \"size\": [0.4,1], \"path\": [[0,1]] }]"), 0.3f));
            var intoWall = LevelCheck.Problems(Parse("\"movers\": [{ \"at\": [0,-1], \"size\": [0.4,1], \"path\": [[0,1.8]] }]"), 0.3f);
            Assert.IsTrue(intoWall.Exists(p => p.Contains("runs into")), string.Join("; ", intoWall));
            var shut = LevelCheck.Problems(Parse("\"movers\": [{ \"at\": [-0.5,0], \"size\": [0.4,3.8], \"path\": [[0.5,0]] }]"), 0.3f);
            Assert.IsTrue(shut.Exists(p => p.Contains("blocks the way")), string.Join("; ", shut));
            var onSpawn = LevelCheck.Problems(Parse("\"hunters\": [{ \"at\": [0,0], \"path\": [[-2.5,0]] }]"), 0.3f);
            Assert.IsTrue(onSpawn.Exists(p => p.Contains("spawn")), string.Join("; ", onSpawn));
        }

        [Test]
        public void NoiseHunter_WaitsForAWave_ThenWalksRoundWallsToWhereItWasSent()
        {
            var level = Parse("\"objects\": [{ \"kind\": \"wall\", \"at\": [0,-0.5], \"size\": [0.4,2.8] }], \"hunters\": [{ \"kind\": \"noise\", \"at\": [2,-1], \"speed\": 1.5 }]");
            var chase = new NoiseChase(level.Hunters[0], level);
            Run(level, chase, 1f);
            Assert.AreEqual(2f, chase.Position.X, 1e-4f, "no wave, no move");

            var wave = new Vec2(-2, -1);
            chase.Hear(wave, 5f);
            Run(level, chase, 0.7f);
            Assert.AreEqual(0, chase.Heard, "the wave takes 0.8 s to get there");
            var wall = level.Objects[0].Points;
            Run(level, chase, 6f, p => Assert.GreaterOrEqual(LevelCheck.DistanceToLoop(wall, p), level.Hunters[0].Radius - 0.01f, "through the wall"));
            Assert.AreEqual(1, chase.Heard);
            Assert.Less(Vec2.Distance(chase.Position, wave), 0.2f);
            Assert.IsFalse(chase.Moving, "it stays and waits");
        }

        [Test]
        public void NoiseHunter_NewestWaveWins_SoItCanBeLured()
        {
            var level = Parse("\"hunters\": [{ \"kind\": \"noise\", \"at\": [0,0], \"speed\": 1 }]");
            var chase = new NoiseChase(level.Hunters[0], level);
            chase.Hear(new Vec2(-3, 0), 5f);
            Run(level, chase, 1.6f);
            Assert.Less(chase.Position.X, -0.5f);
            chase.Hear(new Vec2(3, 1), 5f);
            Run(level, chase, 6f);
            Assert.Less(Vec2.Distance(chase.Position, new Vec2(3, 1)), 0.2f);
        }

        // Level 50 can be won because a wave sent by the key leads the
        // listener away from the last door.
        [Test]
        public void Level50_AWaveByTheKey_ClearsTheLastDoor()
        {
            var level = CloudLevelFileTests.Load("50-it-hears-you");
            Assert.AreEqual(HunterKind.Noise, level.Hunters[0].Kind);
            var chase = new NoiseChase(level.Hunters[0], level);
            chase.Hear(level.Keys[0].Position, 5f);
            Run(level, chase, 10f);
            Assert.AreEqual(1, chase.Heard);
            Assert.IsFalse(chase.Moving);
            Assert.Greater(LevelCheck.DistanceToLoop(level.Doors[1].Points, chase.Position), 5f);
        }

        [Test]
        public void NoiseHunter_StopsAtAShutDoor()
        {
            var level = Parse("\"keys\": [{ \"id\": \"k\", \"at\": [-3,1] }], \"doors\": [{ \"at\": [0,0], \"size\": [0.2,4.04], \"key\": \"k\" }],"
                + "\"hunters\": [{ \"kind\": \"noise\", \"at\": [2,0], \"speed\": 1.5 }]");
            var chase = new NoiseChase(level.Hunters[0], level);
            chase.Hear(new Vec2(-2, 0), 5f);
            Run(level, chase, 5f);
            Assert.Greater(chase.Position.X, 0.3f, "shut");
            Assert.Less(chase.Position.X, 0.6f, "but it came to the door");
            chase.Hear(new Vec2(-2, 0), 5f);
            // Open: its edges are parked, so leave the door out of the room.
            var openLevel = Parse("\"hunters\": [{ \"kind\": \"noise\", \"at\": [2,0], \"speed\": 1.5 }]");
            Run(openLevel, chase, 5f, doorsOpen: true);
            Assert.Less(Vec2.Distance(chase.Position, new Vec2(-2, 0)), 0.2f);
        }

        private const string Predictor = "\"hunters\": [{ \"kind\": \"predictor\", \"at\": [3,-1.5], \"speed\": 1.5 }]";

        // Sends the waves, lets the hunter hear them, and says where it goes.
        private static Vec2 TargetAfter(LevelData level, params Vec2[] waves)
        {
            var chase = new NoiseChase(level.Hunters[0], level);
            foreach (var w in waves)
            {
                chase.Hear(w, 5f);
                Run(level, chase, 1.5f);
            }
            Assert.AreEqual(waves.Length, chase.Heard);
            return chase.Target;
        }

        private static void AssertAt(Vec2 expected, Vec2 actual, float within = 0.05f) =>
            Assert.Less(Vec2.Distance(expected, actual), within, $"{actual.X}, {actual.Y}");

        [Test]
        public void Predictor_NeedsFormat4_AndHasItsOwnShape()
        {
            StringAssert.Contains("\"format\": 4", Assert.Throws<LevelFormatException>(() => Parse(Predictor, format: 3)).Message);
            var hunter = Parse(Predictor, format: 4).Hunters[0];
            Assert.AreEqual(HunterKind.Predictor, hunter.Kind);
            Assert.AreEqual(2.5f, hunter.Lead);
            Assert.AreEqual(3, hunter.Shape.Length, "a triangle: the listener is a circle");
            Assert.Throws<LevelFormatException>(() => Parse("\"hunters\": [{ \"kind\": \"predictor\", \"at\": [2,0], \"lead\": 0 }]", format: 4));
            Assert.Throws<LevelFormatException>(() => Parse("\"hunters\": [{ \"kind\": \"predictor\", \"at\": [2,0], \"path\": [[1,0]] }]", format: 4));
        }

        [Test]
        public void Predictor_GoesAheadOfTheLastTwoWaves()
        {
            var level = Parse(Predictor, format: 4);
            AssertAt(new Vec2(1.5f, 0), TargetAfter(level, new Vec2(-2, 0), new Vec2(-1, 0)));
            // Only the last two count, however far apart they were.
            AssertAt(new Vec2(-2.5f, 1), TargetAfter(level, new Vec2(-2, 1), new Vec2(3, 1), new Vec2(0, 1)));
        }

        [Test]
        public void Predictor_WithNoDirection_GoesToTheWave()
        {
            var level = Parse(Predictor, format: 4);
            AssertAt(new Vec2(-1, 0), TargetAfter(level, new Vec2(-1, 0)));
            AssertAt(new Vec2(-1, 0), TargetAfter(level, new Vec2(-1.1f, 0), new Vec2(-1, 0)));
        }

        [Test]
        public void Predictor_NeverAimsBehindAWall()
        {
            var level = Parse("\"objects\": [{ \"kind\": \"wall\", \"at\": [0,0], \"size\": [0.2,3] }], " + Predictor, format: 4);
            var target = TargetAfter(level, new Vec2(-2, 0), new Vec2(-1, 0));
            AssertAt(new Vec2(-0.25f, 0), target);
        }

        // Test level 5: the player walks `way` at 2.2 m/s and sends a wave at
        // each of the first `waves` points. How close did the hunter come?
        private static float ClosestCall(Vec2[] way, int waves)
        {
            string path = new List<string>(TestLevels()).Find(p => p.Contains("test-moving-5"));
            var level = LevelParser.Parse(File.ReadAllText(path), "test-moving-5");
            var chase = new NoiseChase(level.Hunters[0], level);
            var player = way[0];
            float closest = float.MaxValue;
            chase.Hear(player, 5f);
            for (int next = 1; next < way.Length;)
            {
                var left = way[next] - player;
                bool there = left.Length <= 2.2f * Dt;
                player = there ? way[next] : player + left * (2.2f * Dt / left.Length);
                Run(level, chase, Dt * 0.5f);
                closest = Math.Min(closest, Vec2.Distance(player, chase.Position));
                if (!there) continue;
                if (next < waves) chase.Hear(player, 5f);
                next++;
            }
            Assert.IsTrue(level.Exit.Contains(player));
            return closest;
        }

        [Test]
        public void PredictorTestLevel_PunishesWavesOnTheWay_AndRewardsTheTrick()
        {
            var honest = new[] { new Vec2(-5, -1), new Vec2(-4, -2.6f), new Vec2(-2, -2.6f), new Vec2(0, -2.6f), new Vec2(3.6f, -2.6f), new Vec2(5.2f, 0) };
            Assert.Less(ClosestCall(honest, 4), 0.3f, "waves down the hall: it is there first");
            var trick = new[] { new Vec2(-5, 0.5f), new Vec2(-4, 2), new Vec2(-4, -2.6f), new Vec2(3.6f, -2.6f), new Vec2(5.2f, 0) };
            Assert.Greater(ClosestCall(trick, 2), 0.8f, "two waves up, then down in silence");
        }

        [Test]
        public void TestLevels_AreAllPlayable()
        {
            int count = 0;
            foreach (var path in TestLevels())
            {
                count++;
                string id = Path.GetFileNameWithoutExtension(path);
                var level = LevelParser.Parse(File.ReadAllText(path), id);
                Assert.IsEmpty(LevelCheck.Problems(level, 0.3f), id);
                Assert.Greater(level.Movers.Count + level.Hunters.Count + level.Zones.Count, 0, id);
            }
            Assert.AreEqual(8, count);
        }
    }
}
