using NUnit.Framework;
using EchoLocation.EditorTools;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    // The EchoLocation menu changes the saved game, so this runs only on
    // GitHub, never over somebody's own progress.
    public class TestMenuTests
    {
        [SetUp]
        public void SetUp() => Assume.That(TestRun.Is);

        [TearDown]
        public void TearDown() => TestMenu.ClearEverything();

        [Test]
        public void SkipTo_MakesThatLevelNext_AndNewPlayerStartsAtOne()
        {
            foreach (int level in new[] { 40, 10, 20 })
            {
                TestMenu.SkipTo(level);
                Assert.AreEqual(level - 1, LevelSession.FirstUnpassed());
                Assert.IsTrue(LevelUnlocks.IsLevelOpen(level - 1));
            }
            Assert.IsFalse(LevelSession.NeedsStars(19));
            Assert.IsFalse(LevelUnlocks.IsLevelOpen(20), "21-30 still need their ad");

            TestMenu.SkipTo(10, 1);
            Assert.IsTrue(LevelSession.NeedsStars(9));

            TestMenu.ClearEverything();
            Assert.AreEqual(0, LevelSession.FirstUnpassed());
            Assert.AreEqual(0, LevelSession.CurrentIndex);
        }

        // The Day items: the server's clock moves to the pack's own day.
        [Test]
        public void DayItems_ReachTheReleaseDaysInTheFile()
        {
            foreach (var pack in CloudLevelFileTests.Packs())
                Assert.AreEqual(pack.Release, pack.Release.HasValue
                    ? System.DateTime.UtcNow.Date.AddDays(TestMenu.DaysUntilRelease(pack.Id).Value) : (System.DateTime?)null, pack.Id);
        }

        [Test]
        public void PassLevel40_IsReadyForTheNextPack_ButOpensNoneOfIt()
        {
            TestMenu.PassLevel40();
            Assert.AreEqual(40, LevelSession.Count);
            Assert.AreEqual(40, LevelSession.PassedInARow());
            Assert.IsTrue(LevelSession.ReadyForNextPack);
            Assert.AreEqual(39, LevelSession.CurrentIndex);
            Assert.IsFalse(LevelUnlocks.IsLevelOpen(40), "41-50 still need their ad");
            Assert.IsTrue(InstallDates.Of(InstallDates.Game).HasValue);
        }
    }
}
