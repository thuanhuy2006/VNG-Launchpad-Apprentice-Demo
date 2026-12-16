using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class ComboTests
    {
        [Test]
        public void QuickHits_AddUp()
        {
            var combo = new Combo(2f);
            for (int i = 1; i <= 4; i++)
            {
                combo.Hit();
                Assert.AreEqual(i, combo.Count);
                combo.Tick(1.9f);
            }
        }

        [Test]
        public void WaitingTooLong_EndsIt()
        {
            var combo = new Combo(2f);
            combo.Hit();
            combo.Hit();
            combo.Tick(1.5f);
            Assert.AreEqual(2, combo.Count);
            combo.Tick(0.5f);
            Assert.AreEqual(0, combo.Count);

            combo.Hit();
            Assert.AreEqual(1, combo.Count);
        }

        [Test]
        public void TimeLeft_DrainsFromFull_AndRefillsOnAHit()
        {
            var combo = new Combo(2f);
            Assert.AreEqual(0f, combo.TimeLeft);
            combo.Hit();
            Assert.AreEqual(1f, combo.TimeLeft);
            combo.Tick(0.5f);
            Assert.AreEqual(0.75f, combo.TimeLeft, 1e-5f);
            combo.Hit();
            Assert.AreEqual(1f, combo.TimeLeft);
            combo.Tick(9f);
            Assert.AreEqual(0f, combo.TimeLeft);
        }

        [Test]
        public void Break_EndsItAtOnce()
        {
            var combo = new Combo(2f);
            combo.Hit();
            combo.Hit();
            combo.Break();
            Assert.AreEqual(0, combo.Count);
            Assert.AreEqual(0f, combo.TimeLeft);
        }
    }
}
