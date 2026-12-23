using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    public class LevelProgressTests
    {
        private static System.Func<int, bool> Passed(params int[] levels) =>
            i => System.Array.IndexOf(levels, i) >= 0;

        private static bool AllOpen(int block) => true;

        [Test]
        public void NewGame_OnlyLevelOneIsOpen()
        {
            var none = Passed();
            Assert.AreEqual(LevelState.Open, LevelProgress.StateOf(0, none, AllOpen));
            for (int i = 1; i < 40; i++) Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(i, none, AllOpen), $"level {i + 1}");
        }

        [Test]
        public void PassingALevel_OpensTheNextOne()
        {
            var p = Passed(0, 1, 2);
            Assert.AreEqual(LevelState.Passed, LevelProgress.StateOf(2, p, AllOpen));
            Assert.AreEqual(LevelState.Open, LevelProgress.StateOf(3, p, AllOpen));
            Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(4, p, AllOpen));
            Assert.AreEqual(3, LevelProgress.FirstUnpassed(40, p, AllOpen));
        }

        [Test]
        public void ALevelPassedOutOfOrder_OpensNothing_UntilThePlayerGetsThere()
        {
            // Before the level select, any level could be picked.
            var p = Passed(0, 6);
            Assert.AreEqual(LevelState.Open, LevelProgress.StateOf(1, p, AllOpen));
            Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(2, p, AllOpen));
            Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(6, p, AllOpen));
            Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(7, p, AllOpen));
            Assert.AreEqual(1, LevelProgress.FirstUnpassed(40, p, AllOpen));

            var caughtUp = Passed(0, 1, 2, 3, 4, 5, 6);
            Assert.AreEqual(LevelState.Passed, LevelProgress.StateOf(6, caughtUp, AllOpen));
            Assert.AreEqual(LevelState.Open, LevelProgress.StateOf(7, caughtUp, AllOpen));
        }

        // Gor, 23 Dec: every tenth level needs 18 stars from the nine before it.
        [Test]
        public void TenthLevel_NeedsEighteenStarsFromTheNineBefore()
        {
            var stars = new int[40];
            System.Func<int, bool> passed = i => stars[i] > 0;
            LevelState State(int i) => LevelProgress.StateOf(i, passed, AllOpen, l => StarGate.IsOpen(l, s => stars[s]));
            for (int i = 0; i < 9; i++) stars[i] = 2;
            Assert.AreEqual(LevelState.Open, State(9), "18 stars");
            stars[4] = 1;
            Assert.AreEqual(LevelState.StarLocked, State(9), "17 stars");
            Assert.AreEqual(9, LevelProgress.FirstUnpassed(40, passed, AllOpen), "START leads to it");
            Assert.AreEqual(17, StarGate.Have(9, s => stars[s]));
            Assert.AreEqual("1-9", StarGate.RangeLabel(9));

            stars[9] = 1;
            Assert.AreEqual(LevelState.Passed, State(9), "passed before the rule: stays open");
            Assert.AreEqual(LevelState.Open, State(10));

            // Extra stars of the first ten don't count for level 20.
            for (int i = 0; i < 9; i++) stars[i] = 3;
            for (int i = 10; i < 19; i++) stars[i] = 1;
            Assert.AreEqual(LevelState.StarLocked, State(19));
            Assert.AreEqual("11-19", StarGate.RangeLabel(19));
            stars[10] = stars[11] = stars[12] = 3;
            stars[13] = stars[14] = stars[15] = 2;
            Assert.AreEqual(LevelState.Open, State(19), "any mix of 18");
        }

        [Test]
        public void AllPassed_FirstUnpassedIsLevelOne()
        {
            Assert.AreEqual(0, LevelProgress.FirstUnpassed(3, Passed(0, 1, 2), AllOpen));
        }
    }
}
