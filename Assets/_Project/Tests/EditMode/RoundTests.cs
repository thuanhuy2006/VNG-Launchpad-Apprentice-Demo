using System;
using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class RoundTests
    {
        [Test]
        public void StartsWithThreeHearts_AndTheWholeTime()
        {
            var round = new Round(180f);
            Assert.AreEqual((3, 3, 180f, 180f), (round.Lives, round.MaxLives, round.Seconds, round.TimeLeft));
            Assert.AreEqual(RoundState.Playing, round.State);
            Assert.IsTrue(round.IsPlaying);
            Assert.IsFalse(round.IsLost);
        }

        [Test]
        public void ThreeMisses_LoseTheTry()
        {
            var round = new Round(180f);
            Assert.IsFalse(round.Miss());
            Assert.IsFalse(round.Miss());
            Assert.AreEqual(1, round.Lives);
            Assert.IsTrue(round.IsPlaying);

            Assert.IsTrue(round.Miss());
            Assert.AreEqual(0, round.Lives);
            Assert.AreEqual(RoundState.OutOfLives, round.State);
            Assert.IsTrue(round.IsLost);
        }

        [Test]
        public void RunningOutOfTime_LosesTheTry()
        {
            var round = new Round(10f);
            Assert.IsFalse(round.Tick(9.5f));
            Assert.AreEqual(0.5f, round.TimeLeft, 1e-5f);

            Assert.IsTrue(round.Tick(1f));
            Assert.AreEqual(0f, round.TimeLeft);
            Assert.AreEqual(RoundState.OutOfTime, round.State);
            Assert.IsTrue(round.IsLost);
        }

        [Test]
        public void NothingChanges_OnceTheTryIsOver()
        {
            var lost = new Round(10f, lives: 1);
            Assert.IsTrue(lost.Miss());
            Assert.IsFalse(lost.Tick(20f));
            Assert.IsFalse(lost.Miss());
            lost.Win();
            Assert.AreEqual((RoundState.OutOfLives, 0, 10f), (lost.State, lost.Lives, lost.TimeLeft));

            var won = new Round(10f);
            won.Tick(4f);
            won.Win();
            Assert.IsFalse(won.Tick(20f));
            Assert.IsFalse(won.Miss());
            Assert.AreEqual((RoundState.Won, 3, 6f), (won.State, won.Lives, won.TimeLeft));
            Assert.IsFalse(won.IsLost);
        }

        [Test]
        public void ZeroOrBackwardTime_DoesNothing()
        {
            var round = new Round(10f);
            Assert.IsFalse(round.Tick(0f));
            Assert.IsFalse(round.Tick(-3f));
            Assert.AreEqual(10f, round.TimeLeft);
        }

        [Test]
        public void NoTimeOrNoHearts_IsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Round(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Round(10f, lives: 0));
        }
    }
}
