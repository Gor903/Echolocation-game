using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // The sleeper and the decoy bell (Gor, 24 Dec): the file format, what
    // wakes a sleeper, who follows a bell, and their two test levels.
    public class SleeperAndBellTests
    {
        private const float Dt = 0.02f;
        private const float PlayerSpeed = 2.2f, PlayerRadius = 0.15f, WaveSpeed = 5f;
        // LevelRunner's reach: touching a hunter.
        private const float TouchReach = PlayerRadius + 0.06f;

        private const string Sleeper = "\"hunters\": [{ \"kind\": \"sleeper\", \"at\": [0,0] }]";

        private static LevelData Parse(string body, int format = 6) =>
            LevelParser.Parse("{ \"format\": " + format + ", \"spawn\": [-5, 0], \"exit\": [5, 0], \"room\": [[-6,-3],[6,-3],[6,3],[-6,3]], " + body + " }", "test");

        private static string Root => Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();

        private static LevelData TestLevel(string id) =>
            LevelParser.Parse(File.ReadAllText(Path.Combine(Root, "Assets", "Editor", "Resources", "Levels", id + ".json")), id);

        // The level played without Unity: the player walks a way, sending a
        // wave at some of its points, while hunters and bells do their part.
        private sealed class Play
        {
            public readonly LevelData Level;
            public readonly NoiseChase[] Chases;
            public readonly SleeperMind[] Sleepers;
            public readonly BellClock[] Bells;
            public Vec2 Player;
            public float Time;
            public bool Caught;

            public Play(LevelData level)
            {
                Level = level;
                Player = level.Spawn;
                Chases = level.Hunters.ConvertAll(h => h.Kind == HunterKind.Sleeper ? null : new NoiseChase(h, level)).ToArray();
                Sleepers = level.Hunters.ConvertAll(h => h.Kind == HunterKind.Sleeper ? new SleeperMind(h, level) : null).ToArray();
                Bells = level.Bells.ConvertAll(b => new BellClock(b)).ToArray();
            }

            private Vec2 At(int h) => Chases[h] != null ? Chases[h].Position : Sleepers[h].Position;

            public void Wave()
            {
                foreach (var c in Chases) c?.Hear(Player, WaveSpeed);
                foreach (var s in Sleepers) s?.Hear(Player, WaveSpeed);
            }

            public void Wait(float seconds)
            {
                for (float t = 0f; t < seconds && !Caught; t += Dt) Step();
            }

            public void Walk(params Vec2[] way)
            {
                foreach (var to in way)
                    while (!Caught && Vec2.Distance(Player, to) > 1e-3f)
                    {
                        var left = to - Player;
                        Player = Player + left * Math.Min(1f, PlayerSpeed * Dt / left.Length);
                        Assert.GreaterOrEqual(LevelCheck.ClearanceAt(Level, Player), PlayerRadius, $"the way runs into something at {Player.X}, {Player.Y}");
                        Step();
                    }
            }

            private void Step()
            {
                Time += Dt;
                for (int i = 0; i < Bells.Length; i++)
                {
                    if (!Bells[i].Advance(Dt, Level.Bells[i].TouchedFrom(Player))) continue;
                    foreach (var c in Chases) c?.HearBell(Level.Bells[i].Position, WaveSpeed);
                    foreach (var s in Sleepers) s?.Hear(Level.Bells[i].Position, WaveSpeed, bell: true);
                }
                var sources = new List<SegmentSource> { new SegmentSource(Level.Room, true, Level.RoomReflectivity, 0) };
                int next = Level.Room.Length;
                foreach (var o in Level.Objects)
                {
                    sources.Add(new SegmentSource(o.Points, false, null, (int)o.Kind));
                    next += o.Points.Length;
                }
                for (int h = 0; h < Level.Hunters.Count; h++) sources.Add(new SegmentSource(Level.Hunters[h].ShapeAt(At(h)), false, null, 0));
                var segments = RoomSegments.From(sources).All;
                for (int h = 0; h < Level.Hunters.Count; h++)
                {
                    int count = Level.Hunters[h].Shape.Length;
                    Chases[h]?.Advance(Dt, segments, next, count, d => false);
                    Sleepers[h]?.Advance(Dt, Player, segments, next, count, d => false);
                    next += count;
                    Caught |= Level.Hunters[h].Touches(At(h), Player, TouchReach);
                }
            }
        }

        [Test]
        public void Files_NeedFormat6_AndSaneNumbers()
        {
            const string bell = "\"bells\": [{ \"at\": [0,1] }]";
            foreach (var body in new[] { Sleeper, bell })
                StringAssert.Contains("\"format\": 6", Assert.Throws<LevelFormatException>(() => Parse(body, format: 5)).Message);
            var hunter = Parse(Sleeper).Hunters[0];
            Assert.AreEqual(HunterKind.Sleeper, hunter.Kind);
            Assert.AreEqual(3, hunter.Wakes);
            Assert.AreEqual(2.5f, hunter.Hears);
            Assert.Greater(hunter.Speed, PlayerSpeed, "faster than the player");
            Assert.AreEqual(4, hunter.Shape.Length, "a square: not a listener's circle or a predictor's triangle");
            Assert.AreEqual(3f, Parse(bell).Bells[0].Seconds);
            foreach (var bad in new[]
            {
                "\"hunters\": [{ \"kind\": \"sleeper\", \"at\": [0,0], \"wakes\": 0 }]",
                "\"hunters\": [{ \"kind\": \"sleeper\", \"at\": [0,0], \"wakes\": 1.5 }]",
                "\"hunters\": [{ \"kind\": \"sleeper\", \"at\": [0,0], \"hears\": 20 }]",
                "\"hunters\": [{ \"kind\": \"sleeper\", \"at\": [0,0], \"speed\": 4 }]",
                "\"hunters\": [{ \"kind\": \"sleeper\", \"at\": [0,0], \"path\": [[1,0]] }]",
                "\"hunters\": [{ \"kind\": \"noise\", \"at\": [0,0], \"speed\": 2.6 }]",
                "\"bells\": [{ \"at\": [0,1], \"seconds\": 0 }]",
                "\"sources\": [{ \"at\": [0,0], \"sound\": \"snore\" }]",
            })
                Assert.Throws<LevelFormatException>(() => Parse(bad), bad);
        }

        [Test]
        public void LevelCheck_FindsABellInTheWrongPlace()
        {
            Assert.IsEmpty(LevelCheck.Problems(Parse("\"bells\": [{ \"at\": [0,1] }]"), 0.3f));
            foreach (var at in new[] { "[0,9]", "[2,1]", "[-5,0.2]" })
                Assert.IsNotEmpty(LevelCheck.Problems(Parse("\"objects\": [{ \"kind\": \"box\", \"at\": [2,1] }], \"bells\": [{ \"at\": " + at + " }]"), 0.3f), at);
        }

        [Test]
        public void Sleeper_CountsOnlyWavesSentClose_AndTheThirdWakesIt()
        {
            var play = new Play(Parse(Sleeper)) { Player = new Vec2(-3f, 0f) };
            for (int i = 0; i < 5; i++)
            {
                play.Wave();
                play.Wait(1f);
            }
            var mind = play.Sleepers[0];
            Assert.AreEqual(0, mind.Heard, "3 m away: not one of them");

            play.Player = new Vec2(-2.4f, 0f);
            for (int i = 1; i <= 2; i++)
            {
                play.Wave();
                play.Wait(20f); // it never forgets
                Assert.AreEqual(i, mind.Heard);
                Assert.IsFalse(mind.Awake);
            }
            play.Wave();
            play.Wait(0.4f);
            Assert.IsFalse(mind.Awake, "the wave takes 0.48 s to get there");
            play.Wait(0.2f);
            Assert.IsTrue(mind.Awake);
            Assert.AreEqual(0f, mind.Position.X, "getting up");
            play.Wait(3f);
            Assert.IsTrue(play.Caught);
        }

        [Test]
        public void Sleeper_Awake_FollowsAPlayerWhoRuns_IntoEveryCorner()
        {
            foreach (var corner in new[] { new Vec2(-5.84f, -2.84f), new Vec2(5.84f, 2.84f), new Vec2(0f, 2.84f) })
            {
                var play = new Play(Parse("\"objects\": [{ \"kind\": \"wall\", \"at\": [-3,-1.5], \"size\": [0.4,2.9] }], " + Sleeper)) { Player = new Vec2(0f, 1f) };
                for (int i = 0; i < 3; i++) play.Wave();
                play.Wait(0.5f);
                play.Player = new Vec2(1f, 2f);
                play.Walk(corner.X < 0f ? new[] { new Vec2(-3.5f, 1.5f), corner } : new[] { corner });
                play.Wait(5f);
                Assert.IsTrue(play.Caught, $"{corner.X}, {corner.Y} is a hiding place");
            }
        }

        [Test]
        public void Bell_CountsDown_Rings_AndNeedsANewTouch()
        {
            var clock = new BellClock(new LevelBell { Seconds = 3f });
            Assert.IsFalse(clock.Advance(1f, touched: false));
            Assert.AreEqual(0, clock.Count);
            clock.Advance(Dt, touched: true);
            Assert.AreEqual(3, clock.Count);
            clock.Advance(1.5f, touched: true);
            Assert.AreEqual(2, clock.Count);
            Assert.IsFalse(clock.Advance(1f, touched: false), "walking away doesn't stop it");
            Assert.AreEqual(1, clock.Count);
            Assert.IsTrue(clock.Advance(0.6f, touched: true));
            Assert.AreEqual(0, clock.Count);
            clock.Advance(1f, touched: true);
            Assert.IsFalse(clock.Counting, "still standing on it");
            clock.Advance(Dt, touched: false);
            clock.Advance(Dt, touched: true);
            Assert.IsTrue(clock.Counting, "touched again");
            Assert.AreEqual(1, clock.Rings);
        }

        // Gor, 24 Dec: listeners go to the bell, a predictor also forgets
        // the way it thought the player was going, a close sleeper wakes.
        [TestCase("noise")]
        [TestCase("predictor")]
        public void Bell_CallsHuntersThatListen(string kind)
        {
            var play = new Play(Parse("\"hunters\": [{ \"kind\": \"" + kind + "\", \"at\": [4,-2], \"speed\": 1.5 }]"));
            var chase = play.Chases[0];
            foreach (float x in new[] { -5f, -4f })
            {
                play.Player = new Vec2(x, 2f);
                play.Wave();
                play.Wait(2f);
            }
            var bell = new Vec2(1f, -2f);
            chase.HearBell(bell, WaveSpeed);
            play.Wait(8f);
            Assert.Less(Vec2.Distance(bell, chase.Position), 0.2f, "at the bell, not past it");
            play.Player = new Vec2(-3f, 2f);
            play.Wave();
            play.Wait(2f);
            Assert.Less(Vec2.Distance(play.Player, chase.Target), 0.01f, "no direction left from before the bell");
        }

        [Test]
        public void Bell_WakesASleeperAtOnce_OnlyWhenClose()
        {
            var level = Parse(Sleeper);
            var far = new SleeperMind(level.Hunters[0], level);
            far.Hear(new Vec2(2.6f, 0f), WaveSpeed, bell: true);
            var near = new SleeperMind(level.Hunters[0], level);
            near.Hear(new Vec2(2.4f, 0f), WaveSpeed, bell: true);
            foreach (var mind in new[] { far, near }) mind.Advance(1f, level.Spawn, new List<Segment>(), 0, 0, d => true);
            Assert.IsFalse(far.Awake);
            Assert.IsTrue(near.Awake);
        }

        private static readonly Vec2[] PastTheSleeper =
        {
            new Vec2(-3.4f, -2.2f), new Vec2(-1.2f, -2.2f), new Vec2(1.1f, -1.2f), new Vec2(1.1f, 1.2f), new Vec2(2.4f, 2.2f), new Vec2(5.2f, 0f),
        };

        [Test]
        public void SleeperTestLevel_LetsTheQuietPass_AndCatchesTheLoud()
        {
            var quiet = new Play(TestLevel("test-moving-7-sleeper"));
            quiet.Wave();
            quiet.Walk(PastTheSleeper[0]);
            quiet.Wave();
            quiet.Walk(PastTheSleeper);
            Assert.IsFalse(quiet.Caught);
            Assert.AreEqual(0, quiet.Sleepers[0].Heard);

            var loud = new Play(TestLevel("test-moving-7-sleeper"));
            loud.Walk(PastTheSleeper[0], PastTheSleeper[1], new Vec2(-0.6f, -1.9f));
            for (int i = 0; i < 3; i++)
            {
                loud.Wave();
                loud.Wait(1.7f); // a wave's life, then the next
            }
            loud.Walk(new Vec2(1.1f, -1.2f), new Vec2(1.1f, 1.2f), new Vec2(2.4f, 2.2f), new Vec2(5.2f, 0f));
            Assert.IsTrue(loud.Caught);
        }

        private static readonly Vec2[] BottomHall =
        {
            new Vec2(-3.6f, 2.6f), new Vec2(-3.6f, -1.8f), new Vec2(3.4f, -1.8f), new Vec2(5.3f, 0f),
        };

        [Test]
        public void BellTestLevel_TheTopBellClearsTheWay_TheOtherOneIsAMistake()
        {
            const string id = "test-moving-8-decoy-bell";
            var straight = new Play(TestLevel(id));
            straight.Walk(BottomHall);
            Assert.IsTrue(straight.Caught, "the listener stands at the exit");

            var decoy = new Play(TestLevel(id));
            decoy.Walk(BottomHall[0], new Vec2(-0.4f, 2.6f));
            Assert.AreEqual(3, decoy.Bells[0].Count);
            decoy.Walk(BottomHall);
            Assert.IsFalse(decoy.Caught);
            Assert.IsTrue(decoy.Level.Exit.Contains(decoy.Player));
            Assert.AreEqual(0, decoy.Bells[1].Rings);

            var mistake = new Play(TestLevel(id));
            mistake.Walk(BottomHall[0], BottomHall[1], new Vec2(-2.2f, -2.8f));
            mistake.Wait(3.5f);
            Assert.IsTrue(mistake.Sleepers[1].Awake);
            mistake.Wait(5f);
            Assert.IsTrue(mistake.Caught);
        }

        // Gor, 24 Dec: "not use in levels 1-80".
        [Test]
        public void Levels1To80_HaveNeither()
        {
            int count = 0;
            foreach (var folder in new[] { Path.Combine(Root, "Assets", "Resources", "Levels"), Path.Combine(Root, "cloud", "levels") })
                foreach (var path in Directory.GetFiles(folder, "*.json"))
                {
                    string id = Path.GetFileNameWithoutExtension(path);
                    if (!int.TryParse(id.Split('-')[0], out int number) || number > 80) continue;
                    var level = LevelParser.Parse(File.ReadAllText(path), id);
                    Assert.IsEmpty(level.Bells, id);
                    Assert.IsFalse(level.Hunters.Exists(h => h.Kind == HunterKind.Sleeper), id);
                    count++;
                }
            Assert.GreaterOrEqual(count, 40);
        }
    }
}
