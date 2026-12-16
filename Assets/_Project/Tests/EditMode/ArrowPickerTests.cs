using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class ArrowPickerTests
    {
        [TestCase(0f, 0.5f, 0, TestName = "Pick_BetweenTwoCellsOfOneArrow")]
        [TestCase(1.4f, 1f, 0, TestName = "Pick_TakesTheNearerArrow")]
        [TestCase(1.5f, 1f, -1, TestName = "Pick_IgnoresTapExactlyBetweenArrows")]
        [TestCase(-0.7f, 0f, -1, TestName = "Pick_IgnoresFarTap")]
        public void Pick(float x, float y, int expected)
        {
            var board = new Board(LevelParser.Parse(TestLevels.Adjacent));
            Assert.AreEqual(expected, ArrowPicker.Pick(board, x, y));
        }

        [Test]
        public void Pick_IgnoresRemovedArrow()
        {
            var board = new Board(LevelParser.Parse(TestLevels.Adjacent));
            board.Remove(1);
            Assert.AreEqual(-1, ArrowPicker.Pick(board, 2f, 0f));
        }

        [TestCase(1.5f, 1.5f, 0)]
        [TestCase(1.3f, 0.8f, 0)]
        [TestCase(2f, 0f, -1)]
        public void Pick_MeasuresToTheDiagonalLine(float x, float y, int expected)
        {
            var board = new Board(LevelParser.Parse("size 3 3\ntime 10\narrow 0 0 EE"));
            Assert.AreEqual(expected, ArrowPicker.Pick(board, x, y));
        }
    }
}
