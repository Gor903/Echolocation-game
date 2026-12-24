using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    public class LockColorsTests
    {
        private static LevelData Level(int plates, params string[] keys)
        {
            var level = new LevelData();
            for (int i = 0; i < plates; i++)
            {
                level.Plates.Add(new LevelPlate { Id = "p" + i });
                level.Doors.Add(new LevelDoor { Plate = "p" + i });
            }
            foreach (var key in keys)
            {
                level.Keys.Add(new LevelKey { Id = key });
                level.Doors.Add(new LevelDoor { Key = key });
            }
            return level;
        }

        [Test]
        public void OnePlateIsGreen_OneKeyIsPink()
        {
            Assert.AreEqual(LockColor.Green, new LockColors(Level(1)).Doors[0]);
            Assert.AreEqual(LockColor.Pink, new LockColors(Level(0, "a")).Doors[0]);
        }

        [Test]
        public void ThreeOpeners_HaveThreeColours_InAnyMix()
        {
            foreach (var level in new[] { Level(3), Level(2, "a"), Level(1, "a", "b"), Level(0, "a", "b", "c") })
                CollectionAssert.AllItemsAreUnique(new LockColors(level).Doors);
        }

        [Test]
        public void TwoDoorsOfOnePlate_ShareItsColour_AndAClockDoorHasItsOwn()
        {
            var level = Level(1);
            level.Doors.Add(new LevelDoor { Plate = "p0" });
            level.Doors.Add(new LevelDoor { Every = 8f, OpenSeconds = 3f });
            CollectionAssert.AreEqual(new[] { LockColor.Green, LockColor.Green, LockColor.Clock }, new LockColors(level).Doors);
        }

        // Every level of the game and of the packs: with more openers than
        // colours, two would look the same.
        [Test]
        public void NoLevel_NeedsMoreColoursThanThereAre()
        {
            string root = System.Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
            var files = new List<string>(Directory.GetFiles(Path.Combine(root, "Assets", "Resources", "Levels"), "*-*.json"));
            files.AddRange(Directory.GetFiles(Path.Combine(root, "cloud", "levels"), "*-*.json", SearchOption.AllDirectories));
            int read = 0;
            foreach (var file in files)
            {
                if (!char.IsDigit(Path.GetFileName(file)[0])) continue; // lists, not levels
                var level = LevelParser.Parse(File.ReadAllText(file), Path.GetFileName(file));
                Assert.LessOrEqual(level.Plates.Count + level.Keys.Count, LockColors.Count, file);
                read++;
            }
            Assert.GreaterOrEqual(read, 80);
        }
    }
}
