using System;
using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class LevelParserTests
    {
        [Test]
        public void Parse_ReadsHeaderAndArrows()
        {
            var level = LevelParser.Parse(TestLevels.Blocked);

            Assert.AreEqual((4, 3, 10, 2), (level.Width, level.Height, level.TimeSeconds, level.Arrows.Count));
            CollectionAssert.AreEqual(new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1) }, level.Arrows[0].Cells);
            Assert.AreEqual(Direction.Right, level.Arrows[0].Heading);
        }

        [Test]
        public void Parse_AcceptsCrlfCommentsAndBlankLines()
        {
            var level = LevelParser.Parse("# intro\r\nsize 4 3 # w h\r\n\r\ntime 10\r\narrow 0 0 UR\r\n");
            Assert.AreEqual(1, level.Arrows.Count);
        }

        [TestCase("size 2 2\ntime 10\narrow 0 0 RR", "line 3", TestName = "Parse_RejectsArrowOutsideBoard")]
        [TestCase("size 3 3\ntime 10\narrow 0 0 R\narrow 1 0 U", "line 4", TestName = "Parse_RejectsOverlap")]
        [TestCase("size 3 3\ntime 10\narrow 0 0 X", "line 3", TestName = "Parse_RejectsUnknownMove")]
        [TestCase("size 3 3\ntime 10\narrow 0 0", "line 3", TestName = "Parse_RejectsMissingMoves")]
        [TestCase("size 3 3\ntime 10\narrow 0 0 UURRDL", "line 3", TestName = "Parse_RejectsArrowAimedAtItself")]
        [TestCase("size 3 x", "line 1", TestName = "Parse_RejectsBadNumber")]
        [TestCase("arrow 0 0 R", "line 1", TestName = "Parse_RejectsArrowBeforeSize")]
        [TestCase("wall 0 0", "line 1", TestName = "Parse_RejectsUnknownLine")]
        [TestCase("size 3 3", "time", TestName = "Parse_RejectsMissingTime")]
        public void Parse_RejectsBadInput(string text, string expectedInMessage)
        {
            var error = Assert.Throws<FormatException>(() => LevelParser.Parse(text));
            StringAssert.Contains(expectedInMessage, error.Message);
        }

        [TestCase("Q", 0, 2, Direction.UpLeft)]
        [TestCase("E", 2, 2, Direction.UpRight)]
        [TestCase("Z", 0, 0, Direction.DownLeft)]
        [TestCase("C", 2, 0, Direction.DownRight)]
        [TestCase("RQ", 1, 2, Direction.UpLeft)]
        public void DiagonalMoves(string moves, int headX, int headY, Direction heading)
        {
            var arrow = LevelParser.Parse($"size 3 3\ntime 10\narrow 1 1 {moves}").Arrows[0];
            Assert.AreEqual(new Cell(headX, headY), arrow.Head);
            Assert.AreEqual(heading, arrow.Heading);
        }

        [TestCase("arrow 0 0 E\narrow 1 0 Q", 4, TestName = "Diagonal_CannotCrossAnotherArrow")]
        [TestCase("arrow 0 0 EDQ", 3, TestName = "Diagonal_CannotCrossItself")]
        [TestCase("arrow 0 1 ERDDQ", 3, TestName = "Diagonal_CannotPointAcrossItself")]
        public void DiagonalErrors(string arrows, int line)
        {
            var error = Assert.Throws<FormatException>(() => LevelParser.Parse("size 3 3\ntime 10\n" + arrows));
            StringAssert.Contains($"line {line}", error.Message);
            StringAssert.DoesNotContain("unknown move", error.Message);
        }
    }
}
