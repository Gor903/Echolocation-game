using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    public class CheckTimerTests
    {
        private static CheckTimer Needed()
        {
            var timer = new CheckTimer();
            timer.Need();
            return timer;
        }

        private static void Ask(CheckTimer timer, double now, bool answered)
        {
            Assert.IsTrue(timer.Due(now, true), $"due at {now}");
            timer.Start();
            Assert.IsFalse(timer.Due(now, true), "one check at a time");
            timer.Finish(now, answered);
        }

        [Test]
        public void AnAnswer_EndsTheAsking()
        {
            var timer = Needed();
            Ask(timer, 0, true);
            Assert.IsFalse(timer.Due(100000, true));
            timer.Need();
            Assert.IsTrue(timer.Due(100000, true));
        }

        [Test]
        public void WithoutAConnection_NothingIsAsked_AndItAsksAsSoonAsItIsBack()
        {
            var timer = Needed();
            for (int s = 0; s < 1000; s++) Assert.IsFalse(timer.Due(s, false));
            Assert.IsTrue(timer.Due(1000, true));
        }

        [Test]
        public void NoAnswer_WaitsTwiceAsLongEachTime_UpToFiveMinutes()
        {
            var timer = Needed();
            double now = 0;
            Ask(timer, now, false);
            foreach (double wait in new double[] { 15, 30, 60, 120, 240, 300, 300 })
            {
                Assert.IsFalse(timer.Due(now + wait - 1, true), $"{wait} seconds");
                now += wait;
                Ask(timer, now, false);
            }
            // The connection went and came back: no five-minute wait.
            Assert.IsFalse(timer.Due(now + 1, false));
            Assert.IsFalse(timer.Due(now + 2, true), "a shaky connection doesn't ask every second");
            Assert.IsTrue(timer.Due(now + 15, true));
        }
    }
}
