using System;
using MazeOut.Core;
using MazeOut.Game;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class LevelFactoryTests
    {
        const string Json = @"{
            ""width"": 4, ""height"": 3, ""timeSeconds"": 10,
            ""arrows"": [ { ""x"": 0, ""y"": 0, ""moves"": ""UR"" }, { ""x"": 3, ""y"": 0, ""moves"": ""UU"" } ]
        }";

        [Test]
        public void HandWrittenJson_BecomesALevel()
        {
            var level = LevelFactory.Create(LevelJson.Read(Json));

            Assert.AreEqual((4, 3, 10, 2), (level.Width, level.Height, level.TimeSeconds, level.Arrows.Count));
            CollectionAssert.AreEqual(new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1) }, level.Arrows[0].Cells);
            Assert.AreEqual(Direction.Right, level.Arrows[0].Heading);
        }

        [Test]
        public void HandWrittenJson_HasNoRecipe() => Assert.IsNull(LevelJson.Read(Json).recipe);

        [Test]
        public void WrittenJson_ReadsBackTheSame()
        {
            var data = TestLevels.Data(TestLevels.DiagonalGap);
            data.recipe = new LevelRecipe { difficulty = 70, seed = 42 };

            var copy = LevelJson.Read(LevelJson.Write(data));

            Assert.AreEqual(LevelJson.Write(data), LevelJson.Write(copy));
            Assert.AreEqual((70, 42), (copy.recipe.difficulty, copy.recipe.seed));
            Assert.AreEqual("E", copy.arrows[0].moves);
        }

        [TestCase("", "empty")]
        [TestCase("{ \"width\": 4,", "JSON")]
        [TestCase("{ \"width\": 4, \"height\": 3, \"timeSeconds\": 10 }", "arrows")]
        [TestCase("{ \"width\": 4, \"height\": 3, \"arrows\": [ { \"x\": 0, \"y\": 0, \"moves\": \"R\" } ] }", "timeSeconds")]
        [TestCase("{ \"timeSeconds\": 10 }", "width")]
        [TestCase("{ \"width\": 4, \"height\": 3, \"timeSeconds\": 10, \"arrows\": [ { \"x\": 0, \"y\": 0 } ] }", "moves")]
        [TestCase("{ \"width\": 4, \"height\": 3, \"timeSeconds\": 10, \"mechanics\": [ \"bomb\" ], \"arrows\": [ { \"x\": 0, \"y\": 0, \"moves\": \"R\" } ] }", "bomb")]
        public void BrokenJson_SaysWhatIsWrong(string json, string expected)
        {
            var error = Assert.Throws<FormatException>(() => LevelFactory.Create(LevelJson.Read(json)));
            StringAssert.Contains(expected, error.Message);
        }

        [TestCase("2x2: 0 0 RR", "arrow 1", "leaves the board", TestName = "Rejects_OutsideBoard")]
        [TestCase("3x3: 0 0 R, 1 0 U", "arrow 2", "already occupied", TestName = "Rejects_Overlap")]
        [TestCase("3x3: 0 0 X", "arrow 1", "unknown move 'X'", TestName = "Rejects_UnknownMove")]
        [TestCase("3x3: 0 0 UURRDL", "arrow 1", "own body", TestName = "Rejects_ArrowAimedAtItself")]
        [TestCase("3x3: 0 0 E, 1 0 Q", "arrow 2", "crosses", TestName = "Rejects_CrossingAnotherArrow")]
        [TestCase("3x3: 0 0 EDQ", "arrow 1", "crosses", TestName = "Rejects_CrossingItself")]
        [TestCase("3x3: 0 1 ERDDQ", "arrow 1", "own body", TestName = "Rejects_PointingAcrossItself")]
        public void BadArrows(string board, string arrow, string expected)
        {
            var error = Assert.Throws<FormatException>(() => TestLevels.Parse(board));
            StringAssert.Contains(arrow, error.Message);
            StringAssert.Contains(expected, error.Message);
        }

        [TestCase("Q", 0, 2, Direction.UpLeft)]
        [TestCase("E", 2, 2, Direction.UpRight)]
        [TestCase("Z", 0, 0, Direction.DownLeft)]
        [TestCase("C", 2, 0, Direction.DownRight)]
        [TestCase("RQ", 1, 2, Direction.UpLeft)]
        public void DiagonalMoves(string moves, int headX, int headY, Direction heading)
        {
            var arrow = TestLevels.Parse($"3x3: 1 1 {moves}").Arrows[0];
            Assert.AreEqual(new Cell(headX, headY), arrow.Head);
            Assert.AreEqual(heading, arrow.Heading);
        }

        [Test]
        public void UnsavedBoard_CanBePlayedOnce()
        {
            LevelPreview.Set(TestLevels.Data(TestLevels.DiagonalGap));
            Assert.AreEqual(3, LevelPreview.Take().Arrows.Count);
            Assert.IsNull(LevelPreview.Take());
        }
    }
}
