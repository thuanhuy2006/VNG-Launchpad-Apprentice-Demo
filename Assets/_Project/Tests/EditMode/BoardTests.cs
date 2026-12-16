using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class BoardTests
    {
        [Test]
        public void BlockedArrow_StopsBeforeTheBlocker()
        {
            var board = new Board(LevelParser.Parse(TestLevels.Blocked));

            Assert.IsFalse(board.CanExit(0));
            Assert.AreEqual(1, board.ClearDistance(0));
            CollectionAssert.AreEqual(new[] { 1 }, board.ExitableArrows());
        }

        [Test]
        public void BlockedArrow_CanExit_AfterBlockerIsRemoved()
        {
            var board = new Board(LevelParser.Parse(TestLevels.Blocked));

            board.Remove(1);

            Assert.IsTrue(board.CanExit(0));
            Assert.AreEqual(2, board.ClearDistance(0));
            Assert.AreEqual(1, board.Remaining);
            Assert.IsFalse(board.Contains(1));
        }

        [Test]
        public void BlockerOf_NamesTheArrowInTheWay()
        {
            var board = new Board(LevelParser.Parse(TestLevels.Blocked));

            Assert.AreEqual(1, board.BlockerOf(0));
            Assert.AreEqual(Board.None, board.BlockerOf(1));

            board.Remove(1);
            Assert.AreEqual(Board.None, board.BlockerOf(0));
        }

        [TestCase(TestLevels.Blocked, 1, 2f, TestName = "Straight_BlockedByCell")]
        [TestCase(TestLevels.DiagonalBlocked, 1, 2.8284f, TestName = "Diagonal_BlockedByCell")]
        [TestCase(TestLevels.DiagonalCrossed, 0, 0.7071f, TestName = "Diagonal_BlockedByCrossingBody")]
        public void Blocked(string level, int clearCells, float distance)
        {
            var board = new Board(LevelParser.Parse(level));

            Assert.IsFalse(board.CanExit(0));
            Assert.AreEqual(1, board.BlockerOf(0));
            Assert.AreEqual(clearCells, board.ClearDistance(0));
            Assert.AreEqual(distance, board.DistanceToBlocker(0), 0.001f);

            Assert.IsTrue(board.CanExit(1));
            board.Remove(1);
            Assert.IsTrue(board.CanExit(0));
        }

        [Test]
        public void DiagonalArrow_SlipsBetweenNeighbours()
        {
            Assert.IsTrue(new Board(LevelParser.Parse(TestLevels.DiagonalGap)).CanExit(0));
        }

        [Test]
        public void HeadToHeadArrows_BlockEachOther()
        {
            CollectionAssert.IsEmpty(new Board(LevelParser.Parse(TestLevels.Deadlock)).ExitableArrows());
        }
    }
}
