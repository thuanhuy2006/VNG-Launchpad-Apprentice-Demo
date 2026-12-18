using System;
using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class PortalTests
    {
        static Board Make(string level) => new(TestLevels.Parse(level));

        [Test]
        public void ArrowEnteringTheMouth_LeavesThroughTheExit()
        {
            var board = Make(TestLevels.ThroughPortal);

            Assert.IsTrue(board.CanExit(0));
            var flight = board.Fly(0);
            Assert.AreEqual(2, flight.Legs.Count);
            Assert.AreEqual(new Cell(1, 2), flight.Legs[0].From);
            Assert.AreEqual(Direction.Right, flight.Legs[0].Way);
            Assert.AreEqual(1, flight.Legs[0].Steps, "from the head to the entrance");
            Assert.AreEqual(new Cell(4, 4), flight.Legs[1].From);
            Assert.AreEqual(Direction.Up, flight.Legs[1].Way);
            Assert.AreEqual(1, flight.Legs[1].Steps, "from the exit off the board");
        }

        [TestCase("5x5: 0 2 R | 2 2 U > 4 4 U x1", TestName = "Entrance hit on its side")]
        [TestCase("5x5: 0 2 R | 2 2 R > 4 4 U x1", TestName = "Entrance hit on its back")]
        [TestCase("5x5: 0 2 R | 3 0 D > 2 2 U x1", TestName = "Exit")]
        [TestCase("5x5: 0 2 R | 2 2 Q > 4 4 U x1", TestName = "Diagonal entrance hit by a straight arrow")]
        [TestCase("5x5: 0 0 E | 2 2 L > 4 4 U x1", TestName = "Straight entrance hit by a diagonal arrow")]
        public void PortalHitAnyOtherWay_IsAWall(string level)
        {
            var board = Make(level);

            Assert.IsFalse(board.CanExit(0));
            Assert.AreEqual(Board.Wall, board.BlockerOf(0));
        }

        [Test]
        public void DiagonalArrow_EntersADiagonalMouth()
        {
            // Flies up-right from (1,1) into (2,2), whose mouth opens down-left towards it.
            var board = Make("5x5: 0 0 E | 2 2 Z > 4 0 R x1");

            Assert.IsTrue(board.CanExit(0));
            Assert.AreEqual(Direction.Right, board.Fly(0).Legs[1].Way, "comes out straight");
        }

        [Test]
        public void ArrowBehindTheExit_BlocksAndThenLetsGo()
        {
            var board = Make("5x5: 0 2 R, 4 3 U | 2 2 L > 4 1 U x1");

            Assert.AreEqual(1, board.BlockerOf(0));
            Assert.AreEqual(1, board.ClearDistance(0), "one free cell between the exit and the blocker");
            Assert.AreEqual(1f + 2f, board.DistanceToBlocker(0), 1e-4, "to the entrance, then from the exit to the blocker");

            board.Remove(1);
            Assert.IsTrue(board.CanExit(0));
        }

        [Test]
        public void Leaving_UsesUpTheEntrance_ButBouncingDoesNot()
        {
            var board = Make("6x5: 0 2 R, 4 3 U | 2 2 L > 4 1 U x1");
            int entrance = board.Level.Portals.Count - 1;

            Assert.AreEqual(1, board.BlockerOf(0));
            Assert.AreEqual(1, board.UsesLeft(entrance), "a bounce uses nothing");
            board.Remove(1);
            board.Remove(0);
            Assert.AreEqual(0, board.UsesLeft(entrance));
        }

        [Test]
        public void UsedUpEntrance_IsAWall()
        {
            // Two arrows in a row fly into an entrance that works once.
            var board = Make("6x5: 0 2 R, 2 2 R | 4 2 L > 5 4 U x1");

            Assert.AreEqual(1, board.BlockerOf(0));
            Assert.IsTrue(board.CanExit(1));
            board.Remove(1);
            Assert.AreEqual(Board.Wall, board.BlockerOf(0));
            Assert.IsFalse(LevelSolver.Solve(board.Level).Solvable);
        }

        [Test]
        public void TwoEntrances_ShareOneExit()
        {
            var level = TestLevels.Parse("6x6: 0 1 R, 0 4 R | 2 1 L > 5 3 R x1, 2 4 L > 5 3 R x1");
            var board = new Board(level);

            Assert.AreEqual(3, level.Portals.Count);
            Assert.IsTrue(board.CanExit(0));
            Assert.IsTrue(board.CanExit(1));
            Assert.IsTrue(LevelSolver.Solve(level).Solvable);
        }

        [Test]
        public void Solver_NeedsEnoughUses()
        {
            Assert.IsTrue(LevelSolver.Solve(TestLevels.Parse("6x5: 0 2 R, 2 2 R | 4 2 L > 5 4 U x2")).Solvable);

            var report = LevelSolver.Solve(TestLevels.Parse("6x5: 0 2 R, 2 2 R | 4 2 L > 5 4 U x1"));
            Assert.IsFalse(report.Solvable);
            CollectionAssert.AreEqual(new[] { 0 }, report.StuckArrows);
            CollectionAssert.AreEqual(new[] { 0 }, report.Deadlock, "ends at the wall");
        }

        [Test]
        public void Ray_GoesThroughArrowsAndPortals_ButStopsAtWalls()
        {
            var board = Make("6x6: 0 2 R, 3 4 U | 2 2 L > 3 3 U x1");

            var ray = board.Fly(0, throughArrows: true);
            Assert.AreEqual(Board.None, ray.Blocker);
            Assert.AreEqual(3, ray.Legs[1].Steps, "over the arrow above the exit, then off the board");

            var wall = Make("6x6: 0 2 R | 3 2 U > 5 5 U x1").Fly(0, throughArrows: true);
            Assert.AreEqual(Board.Wall, wall.Blocker);
            Assert.AreEqual(1, wall.Legs.Count);
            Assert.AreEqual(1, wall.Legs[0].Steps, "up to the portal");
        }

        [TestCase("5x5: 0 2 R | 2 2 L > 4 4 Q x1", "straight")]
        [TestCase("5x5: 0 2 R | 2 2 L > 4 4 U x0", "uses")]
        [TestCase("5x5: 0 2 R | 1 2 L > 4 4 U x1", "occupied")]
        [TestCase("5x5: 0 2 R | 2 2 L > 2 2 U x1", "occupied")]
        [TestCase("5x5: 0 2 R | 2 2 L > 4 9 U x1", "outside")]
        [TestCase("5x5: 0 2 R | 2 2 W > 4 4 U x1", "mouth")]
        public void BadPortals_AreRefused(string level, string message)
        {
            var error = Assert.Throws<FormatException>(() => TestLevels.Parse(level));
            StringAssert.Contains(message, error.Message);
        }

        [Test]
        public void Portals_NeedTheirMechanic()
        {
            var data = TestLevels.Data(TestLevels.ThroughPortal);
            data.mechanics = Array.Empty<string>();

            var error = Assert.Throws<FormatException>(() => LevelFactory.Create(data));
            StringAssert.Contains(Mechanics.Portals, error.Message);
        }

        [Test]
        public void PortalsFromJson_KeepTheirFields()
        {
            var data = TestLevels.Data(TestLevels.ThroughPortal);
            var level = LevelFactory.Create(data);

            var exit = level.Portals[0];
            var entrance = level.Portals[1];
            Assert.IsTrue(exit.IsExit);
            Assert.AreEqual(Direction.Up, exit.Mouth);
            Assert.IsFalse(entrance.IsExit);
            Assert.AreEqual(new Cell(2, 2), entrance.Cell);
            Assert.AreEqual(Direction.Left, entrance.Mouth);
            Assert.AreEqual(0, entrance.Exit);
            Assert.AreEqual(1, entrance.Uses);
            Assert.AreEqual(0, entrance.Group);
        }
    }
}
