using System;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // One ad opens each ten levels after 20 (Gor, 22 Dec).
    public class LevelBlocksTests
    {
        private static Func<int, bool> FirstPassed(int count) => i => i < count;
        private static readonly Func<int, bool> OnlyFree = LevelBlocks.IsFree;

        [TestCase(0, 0)]
        [TestCase(19, 1)]
        [TestCase(20, 2)]
        [TestCase(29, 2)]
        [TestCase(30, 3)]
        [TestCase(79, 7)]
        public void LevelsAreInBlocksOfTen(int index, int block) => Assert.AreEqual(block, LevelBlocks.Of(index));

        [Test]
        public void RangeLabel_IsWhatPlayersSee()
        {
            Assert.AreEqual("21-30", LevelBlocks.RangeLabel(2));
            Assert.AreEqual("71-80", LevelBlocks.RangeLabel(7));
        }

        [Test]
        public void FirstTwentyLevels_NeedNoAd()
        {
            for (int i = 0; i < 20; i++)
                Assert.AreEqual(LevelState.Open, LevelProgress.StateOf(i, FirstPassed(i), OnlyFree), $"level {i + 1}");
        }

        [Test]
        public void PassingTwenty_OffersTheAdOnTwentyOne_AndNothingAfterIt()
        {
            Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(20, FirstPassed(19), OnlyFree), "20 not passed yet");
            Assert.AreEqual(LevelState.AdLocked, LevelProgress.StateOf(20, FirstPassed(20), OnlyFree));
            for (int i = 21; i < 80; i++)
                Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(i, FirstPassed(20), OnlyFree), $"level {i + 1}");
            Assert.AreEqual(20, LevelProgress.FirstUnpassed(40, FirstPassed(20), OnlyFree), "START goes to the ad, not back to level 1");
        }

        [Test]
        public void AnAd_OpensTenLevels_StillOneAfterAnother()
        {
            Func<int, bool> open = b => b <= 2;
            Assert.AreEqual(LevelState.Open, LevelProgress.StateOf(20, FirstPassed(20), open));
            Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(21, FirstPassed(20), open));
            Assert.AreEqual(LevelState.Open, LevelProgress.StateOf(29, FirstPassed(29), open));
            Assert.AreEqual(LevelState.AdLocked, LevelProgress.StateOf(30, FirstPassed(30), open), "31-40 need their own ad");
        }

        [Test]
        public void AnOpenBlockAfterAClosedOne_StaysLocked()
        {
            Func<int, bool> open = b => b != 2;
            Assert.AreEqual(LevelState.Locked, LevelProgress.StateOf(30, FirstPassed(40), open));
        }
    }
}
