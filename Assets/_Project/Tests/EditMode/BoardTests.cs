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

        [Test]
        public void HeadToHeadArrows_BlockEachOther()
        {
            CollectionAssert.IsEmpty(new Board(LevelParser.Parse(TestLevels.Deadlock)).ExitableArrows());
        }
    }
}
