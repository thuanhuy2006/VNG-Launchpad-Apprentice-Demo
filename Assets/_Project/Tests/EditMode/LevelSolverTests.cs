using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class LevelSolverTests
    {
        [Test]
        public void SolvableLevel_ReportsLayersAndMinimumTaps()
        {
            var report = LevelSolver.Solve(TestLevels.Parse(TestLevels.Blocked));

            Assert.IsTrue(report.Solvable);
            Assert.AreEqual(2, report.MinTaps);
            CollectionAssert.AreEqual(new[] { 1, 1 }, report.LayerSizes);
            CollectionAssert.IsEmpty(report.StuckArrows);
        }

        [Test]
        public void DeadlockedLevel_NamesTheStuckArrows()
        {
            // Arrow 2 is free, the other two face each other.
            var report = LevelSolver.Solve(TestLevels.Parse("4x2: 0 0 R, 3 0 L, 0 1 R"));

            Assert.IsFalse(report.Solvable);
            Assert.AreEqual(-1, report.MinTaps);
            CollectionAssert.AreEqual(new[] { 0, 1 }, report.StuckArrows);
        }

        [Test]
        public void PerfectPlayer_AlwaysWins() =>
            Assert.AreEqual(1.0, DifficultyMeter.WinRate(TestLevels.Parse(TestLevels.Blocked), 0, 200, 1));

        // Pure guessing on two arrows with one free: lost only after three wrong taps in a row, 0.5^3.
        [Test]
        public void GuessingPlayer_WinsAsOftenAsCalculated() =>
            Assert.AreEqual(0.875, DifficultyMeter.WinRate(TestLevels.Parse(TestLevels.Blocked), 1, 20000, 1), 0.015);

        [Test]
        public void UnsolvableLevel_IsNeverWon() =>
            Assert.AreEqual(0.0, DifficultyMeter.WinRate(TestLevels.Parse(TestLevels.Deadlock), 0.25, 50, 1));
    }
}
