using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // Every shipped world file in Assets/Resources/Levels parses, is listed
    // in levels.json, and is playable: things sit inside the room and the
    // player can walk from the spawn onto the exit.
    public class LevelFileTests
    {
        // Tuning.asset: playerRadius 0.3, waveSpeed 5 * lifeSeconds 1.5.
        private const float PlayerRadius = 0.3f;
        private const float LifeDistance = 7.5f;

        private static string LevelsDir
        {
            get
            {
                // Unity runs tests from the project root; the cloud .NET
                // harness sets ECHO_PROJECT_ROOT.
                string root = Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
                return Path.Combine(root, "Assets", "Resources", "Levels");
            }
        }

        private static List<string> LevelOrder()
        {
            var index = (Dictionary<string, object>)JsonLite.Parse(File.ReadAllText(Path.Combine(LevelsDir, "levels.json")));
            var result = new List<string>();
            foreach (var name in (List<object>)index["levels"]) result.Add((string)name);
            return result;
        }

        private static LevelData Load(string id) =>
            LevelParser.Parse(File.ReadAllText(Path.Combine(LevelsDir, id + ".json")), id);

        private static IEnumerable<string> ShippedLevels()
        {
            foreach (var path in Directory.GetFiles(LevelsDir, "*.json"))
            {
                string id = Path.GetFileNameWithoutExtension(path);
                if (id != "levels") yield return id;
            }
        }

        [Test]
        public void EveryLevelFile_IsListedInLevelsJson_AndEveryListedLevelExists()
        {
            var order = LevelOrder();
            Assert.GreaterOrEqual(order.Count, 3);
            CollectionAssert.AllItemsAreUnique(order);
            CollectionAssert.AreEquivalent(new List<string>(ShippedLevels()), order);
        }

        [Test]
        public void EveryLevel_ParsesAndPassesLevelCheck()
        {
            // Every broken level at once, not just the first.
            var all = new List<string>();
            foreach (var id in LevelOrder())
            {
                var level = Load(id);
                var problems = LevelCheck.Problems(level, PlayerRadius);
                if (problems.Count > 0) all.Add($"{id}: {string.Join("; ", problems)}");
                Assert.IsFalse(string.IsNullOrEmpty(level.Name), id);
                Assert.Greater(new Polygon(level.Room).SignedArea(), 0f, $"{id}: room must end up counter-clockwise");
            }
            Assert.IsEmpty(all, string.Join("\n", all));
        }

        [Test]
        public void FirstLevel_ExitIsSeenByTheVeryFirstWave()
        {
            var level = Load(LevelOrder()[0]);
            Assert.IsTrue(ExitVisibleFrom(level, level.Spawn), "level 1 teaches one wave = see the exit");
            Assert.AreEqual(1, level.ThreeStarWaves);
        }

        [Test]
        public void AroundTheCorner_ExitIsHiddenFromTheSpawn()
        {
            var level = Load("03-around-the-corner");
            Assert.IsFalse(ExitVisibleFrom(level, level.Spawn), "the exit must need a second wave from elsewhere");
        }

        [Test]
        public void Hotel_MatchesTheOldHotelLayout()
        {
            var level = Load("22-hotel");
            var hotel = HotelLayout.Default;
            Assert.AreEqual(hotel.Points.Length, level.Room.Length);
            for (int i = 0; i < hotel.Points.Length; i++)
            {
                Assert.AreEqual(hotel.Points[i].X, level.Room[i].X, 1e-4f, $"corner {i}");
                Assert.AreEqual(hotel.Points[i].Y, level.Room[i].Y, 1e-4f, $"corner {i}");
                Assert.AreEqual(hotel.EdgeReflectivity[i], level.RoomReflectivity[i], 1e-5f, $"wall {i}");
            }
            Assert.AreEqual(hotel.PlayerSpawn.X, level.Spawn.X, 1e-4f);
            Assert.AreEqual(hotel.PlayerSpawn.Y, level.Spawn.Y, 1e-4f);
        }

        [Test]
        public void EveryDoor_Matters_TheExitIsShutOffUntilItOpens()
        {
            int levelsWithDoors = 0;
            foreach (var id in LevelOrder())
            {
                var level = Load(id);
                if (level.Doors.Count == 0) continue;
                levelsWithDoors++;
                Assert.IsFalse(LevelCheck.ExitReachable(level, PlayerRadius, openDoors: false),
                    $"{id}: the exit can be reached without opening any door");
                Assert.IsFalse(ExitVisibleFrom(level, level.Spawn), $"{id}: the exit is in sight of the spawn");
            }
            Assert.GreaterOrEqual(levelsWithDoors, 3);
        }

        [Test]
        public void DangerLevels_SpawnIsNotTouchingRed()
        {
            foreach (var id in LevelOrder())
            {
                var level = Load(id);
                if (!level.RedKills) continue;
                for (int i = 0; i < level.Room.Length; i++)
                {
                    if (level.RoomReflectivity[i] > 0.01f) continue;
                    Assert.Greater(LevelCheck.DistanceToSegment(level.Spawn, level.Room[i], level.Room[(i + 1) % level.Room.Length]), 0.6f, id);
                }
                foreach (var o in level.Objects)
                {
                    if (o.Reflectivity != 0f) continue;
                    for (int i = 0; i < o.Points.Length; i++)
                        Assert.Greater(LevelCheck.DistanceToSegment(level.Spawn, o.Points[i], o.Points[(i + 1) % o.Points.Length]), 0.6f, id);
                }
            }
        }

        // Gor's plan (18 Dec): 40 levels in four packs of ten. 1-10 only
        // walls and furniture, no red - except that level 10 shows the first
        // door (Gor, 22 Dec: a chapter's last level shows the next one's
        // new thing); 11-20 plates/keys/doors, no red;
        // 21-30 red walls (deadly in every one, Gor 18 Dec); 31-40 sound sources and clock
        // doors.
        [Test]
        public void FortyLevels_InFourPacks()
        {
            var order = LevelOrder();
            Assert.AreEqual(40, order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                var level = Load(order[i]);
                int pack = i / 10;
                bool hasRed = HasRed(level);
                bool hasDoorsOrPlates = level.Doors.Count > 0 || level.Plates.Count > 0 || level.Keys.Count > 0;
                bool hasSound = level.Sources.Count > 0 || level.Doors.Exists(d => d.Timed);
                string id = order[i];
                StringAssert.StartsWith((i + 1).ToString("00") + "-", id, "file names are numbered in play order");
                switch (pack)
                {
                    case 0:
                        Assert.IsFalse(hasRed || hasSound, $"{id}: the first pack is only about finding the exit");
                        Assert.AreEqual(i == 9, hasDoorsOrPlates, $"{id}: the first door is in level 10, and only there");
                        break;
                    case 1:
                        Assert.IsTrue(level.Doors.Count > 0, $"{id}: pack 2 levels have doors");
                        Assert.IsFalse(hasRed || hasSound, id);
                        break;
                    case 2:
                        Assert.IsTrue(hasRed, $"{id}: pack 3 levels have red");
                        Assert.IsFalse(hasSound, id);
                        Assert.IsTrue(level.RedKills, $"{id}: red kills in every red level");
                        break;
                    default:
                        Assert.IsTrue(hasSound, $"{id}: pack 4 levels have sounds on a beat");
                        break;
                }
            }
        }

        // Gor (22 Dec), chapter 1: 1-3 teach (clean rooms), 4-5 warn, 6-9 are
        // very hard, 10 is the hardest. The measure is the fewest waves a
        // player who only walks on floor a wave has shown needs to see the
        // exit; three stars must be possible, with little to spare.
        [Test]
        public void ChapterOne_GetsHarder_AndThreeStarsArePossibleButTight()
        {
            var order = LevelOrder();
            var fewest = new int[10];
            for (int i = 0; i < 10; i++)
            {
                var level = Load(order[i]);
                fewest[i] = FewestWaves(level);
                Assert.GreaterOrEqual(level.ThreeStarWaves, fewest[i], $"{order[i]}: three stars must be possible");
                Assert.LessOrEqual(level.ThreeStarWaves, fewest[i] + 2, $"{order[i]}: three stars must not come by themselves");
                if (i < 3) Assert.AreEqual(0, level.Objects.Count, $"{order[i]}: the teaching levels are clean");
            }
            string all = string.Join(", ", fewest);
            for (int i = 0; i < 3; i++) Assert.LessOrEqual(fewest[i], 3, all);
            for (int i = 5; i < 9; i++) Assert.Greater(fewest[i], Math.Max(fewest[3], fewest[4]), $"6-9 are harder than 4-5: {all}");
            for (int i = 0; i < 9; i++) Assert.GreaterOrEqual(fewest[9], fewest[i], $"10 is the hardest: {all}");
        }

        // Waves until the exit is seen, each sent from floor an earlier one
        // showed. With a door: until its plate is seen, then on from there.
        private static int FewestWaves(LevelData level)
        {
            if (level.Doors.Count == 0) return WavesToSee(level, level.Spawn, level.Exit.Center, doorsShut: true);
            var plate = level.Plates[0].Center;
            return WavesToSee(level, level.Spawn, plate, doorsShut: true) + WavesToSee(level, plate, level.Exit.Center, doorsShut: false);
        }

        private static int WavesToSee(LevelData level, Vec2 start, Vec2 target, bool doorsShut)
        {
            const float step = 0.3f;
            var sources = new List<SegmentSource> { new SegmentSource(level.Room, true, level.RoomReflectivity, 0) };
            foreach (var o in level.Objects) sources.Add(new SegmentSource(o.Points, false, null, (int)o.Kind));
            if (doorsShut) foreach (var d in level.Doors) sources.Add(new SegmentSource(d.Points, false, null, (int)LevelObjectKind.Door));
            var segments = RoomSegments.From(sources);

            var room = new Polygon(level.Room);
            var floor = new List<Vec2>();
            for (int x = -40; x <= 40; x++)
            {
                for (int y = -40; y <= 40; y++)
                {
                    var p = new Vec2(start.X + x * step, start.Y + y * step);
                    if (!room.Contains(p) || LevelCheck.ClearanceAt(level, p) < 0.2f) continue;
                    if (level.Objects.Exists(o => new Polygon(o.Points).Contains(p))) continue;
                    floor.Add(p);
                }
            }

            var from = new List<Vec2> { start };
            for (int waves = 1; waves < 50 && from.Count > 0; waves++)
            {
                var next = new List<Vec2>();
                foreach (var p in from)
                {
                    var seen = Visibility.Compute(p, segments, LifeDistance, new List<VisibleInterval>());
                    bool Sees(Vec2 q) => Vec2.Distance(p, q) <= LifeDistance && Visibility.IsVisible(seen, q);
                    if (Sees(target)) return waves;
                    for (int i = floor.Count - 1; i >= 0; i--)
                    {
                        if (!Sees(floor[i])) continue;
                        next.Add(floor[i]);
                        floor.RemoveAt(i);
                    }
                }
                from = next;
            }
            Assert.Fail($"{level.Id}: the target is never seen");
            return -1;
        }

        // Gor (20 Dec): every tenth level is a boss with a wave limit, and
        // only those; its stars must be reachable inside the limit.
        [Test]
        public void EveryTenthLevel_IsABoss_WithAWaveLimit()
        {
            var order = LevelOrder();
            for (int i = 0; i < order.Count; i++)
            {
                var level = Load(order[i]);
                bool boss = Boss.IsBossLevel(i + 1);
                Assert.AreEqual(boss, level.HasWaveLimit, $"{order[i]}: {(boss ? "a boss level needs" : "only boss levels have")} a waveLimit");
                if (!boss) continue;
                Assert.LessOrEqual(level.TwoStarWaves, level.WaveLimit, order[i]);
                StringAssert.DoesNotContain("boss", (level.Name + " " + level.Hint).ToLowerInvariant(), $"{order[i]}: players never see the word boss (Gor, 22 Dec)");
                StringAssert.Contains(level.WaveLimit.ToString(), level.Hint, $"{order[i]}: the hint says how many waves");
            }
        }

        // Gor (20 Dec): not only square rooms. Every pack has at least two
        // levels with a wall that is not straight up or across (triangles,
        // circles, many-sided rooms), and every boss is one of them.
        [Test]
        public void EveryPack_HasRoomsThatAreNotSquare()
        {
            var order = LevelOrder();
            for (int pack = 0; pack < order.Count / 10; pack++)
            {
                int shaped = 0;
                for (int i = pack * 10; i < pack * 10 + 10; i++)
                {
                    bool odd = !AllWallsSquare(Load(order[i]).Room);
                    if (odd) shaped++;
                    if (Boss.IsBossLevel(i + 1)) Assert.IsTrue(odd, $"{order[i]}: a boss room is not a plain square-cornered room");
                }
                Assert.GreaterOrEqual(shaped, 2, $"levels {pack * 10 + 1}-{pack * 10 + 10}: at least two rooms that are not square");
            }
        }

        private static bool AllWallsSquare(Vec2[] room)
        {
            for (int i = 0; i < room.Length; i++)
            {
                var d = room[(i + 1) % room.Length] - room[i];
                if (Math.Abs(d.X) > 1e-3f && Math.Abs(d.Y) > 1e-3f) return false;
            }
            return true;
        }

        private static bool HasRed(LevelData level)
        {
            foreach (var r in level.RoomReflectivity) if (r <= 0.01f) return true;
            foreach (var o in level.Objects) if (o.Reflectivity == 0f) return true;
            return false;
        }

        internal static bool ExitVisibleFrom(LevelData level, Vec2 from)
        {
            var sources = new List<SegmentSource> { new SegmentSource(level.Room, true, level.RoomReflectivity, 0) };
            foreach (var o in level.Objects) sources.Add(new SegmentSource(o.Points, false, null, (int)o.Kind));
            foreach (var d in level.Doors) sources.Add(new SegmentSource(d.Points, false, null, (int)LevelObjectKind.Door));
            var segments = RoomSegments.From(sources);
            var poly = Visibility.Compute(from, segments, LifeDistance, new List<VisibleInterval>());
            return Vec2.Distance(from, level.Exit.Center) <= LifeDistance && Visibility.IsVisible(poly, level.Exit.Center);
        }
    }
}
