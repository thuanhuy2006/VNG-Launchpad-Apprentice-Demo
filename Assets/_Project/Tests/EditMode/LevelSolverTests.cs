using System;
using System.Collections.Generic;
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
            CollectionAssert.AreEqual(new[] { 2 }, report.Order);
        }

        [Test]
        public void Deadlock_NamesTheArrowsInTheLoop_NotTheOnesWaitingBehindIt()
        {
            // Arrow 0 waits for arrow 1, which faces arrow 2.
            var report = LevelSolver.Solve(TestLevels.Parse("6x4: 1 3 D, 1 1 DR, 5 0 L"));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, report.StuckArrows);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, report.Deadlock);
        }

        [Test]
        public void Deadlock_CanGoThroughManyArrows()
        {
            // Four arrows chase each other around a square.
            var report = LevelSolver.Solve(TestLevels.Parse("4x4: 0 0 UU, 0 3 RR, 3 3 DD, 3 0 LL"));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, report.Deadlock);
        }

        /// <summary>Tries every order of taps on small boards, so the quick solver is checked against the plain truth.</summary>
        [Test]
        public void QuickSolver_AgreesWithTryingEverything()
        {
            var rng = new Rng(7);
            int solvable = 0, stuck = 0;
            for (int i = 0; i < 800; i++)
            {
                var level = RandomLevel(rng);
                var report = LevelSolver.Solve(level);
                Assert.AreEqual(FewestTaps(level), report.MinTaps, $"board {i}");
                if (report.Solvable) solvable++;
                else stuck++;

                var board = new Board(level);
                foreach (int id in report.Order)
                {
                    Assert.IsTrue(board.CanExit(id), $"board {i}: arrow {id} cannot leave yet");
                    board.Remove(id);
                }
                Assert.AreEqual(report.StuckArrows.Count, board.Remaining);

                for (int k = 0; k < report.Deadlock.Count; k++)
                    Assert.AreEqual(report.Deadlock[(k + 1) % report.Deadlock.Count], board.BlockerOf(report.Deadlock[k]), $"board {i}");
            }
            Assert.Greater(solvable, 50);
            Assert.Greater(stuck, 50);
        }

        // Breadth first over every set of arrows that can have left, so the first time the board is empty is the fewest taps.
        static int FewestTaps(Level level)
        {
            int all = (1 << level.Arrows.Count) - 1;
            var taps = new Dictionary<int, int> { [0] = 0 };
            var queue = new Queue<int>();
            queue.Enqueue(0);
            while (queue.Count > 0)
            {
                int gone = queue.Dequeue();
                if (gone == all) return taps[gone];
                var board = new Board(level);
                foreach (var arrow in level.Arrows)
                    if ((gone >> arrow.Id & 1) == 1) board.Remove(arrow.Id);
                foreach (var arrow in level.Arrows)
                    if (board.CanExit(arrow.Id) && taps.TryAdd(gone | 1 << arrow.Id, taps[gone] + 1)) queue.Enqueue(gone | 1 << arrow.Id);
            }
            return -1;
        }

        // Unlike the generator, this does not care whether the board can be solved.
        static Level RandomLevel(Rng rng)
        {
            var data = new LevelData { width = 5, height = 5, timeSeconds = 10 };
            Level level = null;
            for (int tries = 0; tries < 40 && data.arrows.Length < 8; tries++)
            {
                var moves = "";
                for (int i = 1 + rng.Next(3); i > 0; i--) moves += "UDLRQEZC"[rng.Next(8)];
                var before = data.arrows;
                data.arrows = new List<ArrowData>(before) { new() { x = rng.Next(5), y = rng.Next(5), moves = moves } }.ToArray();
                try
                {
                    level = LevelFactory.Create(data);
                }
                catch (FormatException)
                {
                    data.arrows = before;
                }
            }
            return level;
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
