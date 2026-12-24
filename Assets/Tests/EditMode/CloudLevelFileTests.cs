using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // The downloadable packs in cloud/levels (served from the repo's main
    // branch): the index parses, every file it lists is there and passes
    // the same checks the game runs before it installs a pack, and doors
    // matter as in the shipped levels.
    public class CloudLevelFileTests
    {
        private const float PlayerRadius = 0.3f;

        private static string Root =>
            Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();

        private static string CloudDir => Path.Combine(Root, "cloud", "levels");

        private static List<string> ShippedIds()
        {
            var index = (Dictionary<string, object>)JsonLite.Parse(File.ReadAllText(Path.Combine(Root, "Assets", "Resources", "Levels", "levels.json")));
            var result = new List<string>();
            foreach (var name in (List<object>)index["levels"]) result.Add((string)name);
            return result;
        }

        // Each pack list is checked on its own: packs.json (what players
        // read) and packs-test.json (test mode on Gor's phone, CloudLevels.TestMode).
        private static readonly string[] Lists = { "packs.json", "packs-test.json" };

        private static List<CloudPack> Packs(string list) =>
            CloudIndex.Parse(File.ReadAllText(Path.Combine(CloudDir, list)), "cloud/levels/" + list);

        // Every pack in every list (for the checks that look at one pack at a time).
        private static List<CloudPack> Packs()
        {
            var all = new List<CloudPack>();
            foreach (var list in Lists) all.AddRange(Packs(list));
            return all;
        }

        [Test]
        public void EveryPack_PassesTheInstallChecks()
        {
            var all = new List<string>();
            foreach (var list in Lists)
            {
            var taken = new HashSet<string>(ShippedIds());
            foreach (var pack in Packs(list))
            {
                Assert.LessOrEqual(pack.Format, LevelData.FormatVersion, pack.Id);
                var files = new Dictionary<string, string>();
                foreach (var id in pack.Levels)
                {
                    string path = Path.Combine(CloudDir, id + ".json");
                    if (File.Exists(path)) files[id] = File.ReadAllText(path);
                }
                all.AddRange(CloudPlan.Problems(pack, files, taken, PlayerRadius));
                foreach (var id in pack.Levels) taken.Add(id);
            }
            }
            Assert.IsEmpty(all, string.Join("\n", all));
        }

        // The game checks a pack in one frame: 26 seconds of it froze the
        // game (Gor, 23 Dec). Takes some 50 ms without the walk.
        [Test]
        public void InstallChecksInTheGame_AreQuick()
        {
            foreach (var pack in Packs("packs-test.json"))
            {
                var files = new Dictionary<string, string>();
                foreach (var id in pack.Levels) files[id] = File.ReadAllText(Path.Combine(CloudDir, id + ".json"));
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Assert.IsEmpty(CloudPlan.Problems(pack, files, new HashSet<string>(), PlayerRadius, findWalk: false));
                Assert.Less(watch.ElapsedMilliseconds, 2000, pack.Id);
            }
        }

        [Test]
        public void EveryFileInTheFolder_IsListed()
        {
            var listed = new HashSet<string>();
            foreach (var pack in Packs()) listed.UnionWith(pack.Levels);
            // Files only older builds still download (index.json) count as listed too.
            foreach (var pack in CloudIndex.Parse(File.ReadAllText(Path.Combine(CloudDir, "index.json")), "index.json")) listed.UnionWith(pack.Levels);
            foreach (var path in Directory.GetFiles(CloudDir, "*.json"))
            {
                string id = Path.GetFileNameWithoutExtension(path);
                if (id == "index" || id == "packs" || id == "packs-test") continue;
                Assert.IsTrue(listed.Contains(id), $"cloud/levels/{id}.json is not in packs.json or index.json");
            }
        }

        // Builds from before paid packs read index.json with the old rules
        // (every pack has levels); it must keep parsing and keep its packs.
        [Test]
        public void OldIndex_StillParses_AndItsPacksComeFirstInPacksJson()
        {
            var old = CloudIndex.Parse(File.ReadAllText(Path.Combine(CloudDir, "index.json")), "cloud/levels/index.json");
            var packs = Packs("packs.json");
            for (int i = 0; i < old.Count; i++)
            {
                Assert.IsNotEmpty(old[i].Levels, $"{old[i].Id}: old builds refuse a pack with no levels");
                Assert.AreEqual(old[i].Id, packs[i].Id, "same pack order in both lists");
            }
        }

        [Test]
        public void PaidPacks_HaveTheirOwnProduct()
        {
            foreach (var list in Lists)
            {
                var products = new HashSet<string>();
                foreach (var pack in Packs(list))
                {
                    if (pack.Product == null) continue;
                    Assert.IsTrue(products.Add(pack.Product), $"{list}: {pack.Product} sells two packs");
                }
            }
        }

        [Test]
        public void Levels_AreNumberedOnFromTheShippedOnes()
        {
            foreach (var list in Lists)
            {
            int number = ShippedIds().Count;
            foreach (var pack in Packs(list))
                foreach (var id in pack.Levels)
                {
                    number++;
                    StringAssert.StartsWith($"{number:00}-", id, "file names carry their level number");
                }
            }
        }

        // Every tenth level is a boss in the downloaded packs too.
        [Test]
        public void BossLevels_HaveAWaveLimit()
        {
            foreach (var list in Lists)
            {
            int number = ShippedIds().Count;
            foreach (var pack in Packs(list))
                foreach (var id in pack.Levels)
                {
                    number++;
                    var level = LevelParser.Parse(File.ReadAllText(Path.Combine(CloudDir, id + ".json")), id);
                    Assert.AreEqual(Boss.IsBossLevel(number), level.HasWaveLimit, $"{id}: only every tenth level (a boss) has a waveLimit");
                    StringAssert.DoesNotContain("boss", (level.Name + " " + level.Hint).ToLowerInvariant(), $"{id}: players never see the word boss (Gor, 22 Dec)");
                    // Older games read the pack's format to know they can't play it.
                    Assert.GreaterOrEqual(pack.Format, level.Format, $"{id}: says format {level.Format}, so its pack needs \"format\": {level.Format} too");
                }
            }
        }

        internal static LevelData Load(string id) =>
            LevelParser.Parse(File.ReadAllText(Path.Combine(CloudDir, id + ".json")), id);

        // The levels after 40 in order, from the list that has them all.
        internal static List<string> TestPackLevels()
        {
            var ids = new List<string>();
            foreach (var pack in Packs("packs-test.json")) ids.AddRange(pack.Levels);
            return ids;
        }

        // Gor, 24 Dec: 41-50 are about hunters that walk, 51-60 about ones
        // that listen, 61-70 about ones that guess and 71-80 about dead zones.
        // The last level of each ten shows the next one's new thing first.
        [Test]
        public void Levels41To80_ShowEachNewThing_OneChapterAtATime()
        {
            var ids = TestPackLevels();
            for (int i = 0; i < 40; i++)
            {
                var level = Load(ids[i]);
                bool Has(HunterKind kind) => level.Hunters.Exists(h => h.Kind == kind);
                int number = 41 + i;
                if (number <= 50) Assert.IsTrue(Has(HunterKind.Patrol), $"{ids[i]}: walks");
                AssertFrom(50, 60, number, Has(HunterKind.Noise), $"{ids[i]}: listens");
                AssertFrom(60, 70, number, Has(HunterKind.Predictor), $"{ids[i]}: guesses");
                AssertFrom(70, 80, number, level.Zones.Count > 0, $"{ids[i]}: dead zone");
            }
        }

        // Not before level `first`, then in every level up to `last`.
        private static void AssertFrom(int first, int last, int number, bool has, string what)
        {
            if (number < first) Assert.IsFalse(has, what);
            else if (number <= last) Assert.IsTrue(has, what);
        }

        [Test]
        public void EveryDoor_Matters()
        {
            foreach (var pack in Packs())
                foreach (var id in pack.Levels)
                {
                    var level = LevelParser.Parse(File.ReadAllText(Path.Combine(CloudDir, id + ".json")), id);
                    if (level.Doors.Count == 0) continue;
                    Assert.IsFalse(LevelCheck.ExitReachable(level, PlayerRadius, openDoors: false), $"{id}: exit reachable with doors shut");
                    Assert.IsFalse(LevelFileTests.ExitVisibleFrom(level, level.Spawn), $"{id}: exit in sight of the spawn");
                }
        }
    }
}
