using System;
using System.Linq;
using MazeOut.Core;
using MazeOut.Game;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class BoardShapeTests
    {
        [Test]
        public void Rows_ReadFromTopToBottom()
        {
            var shape = BoardShape.Parse(new[] { "##.", "###" }, 3, 2);

            Assert.AreEqual(5, shape.Count);
            Assert.IsFalse(shape.Contains(new Cell(2, 1)));
            Assert.IsTrue(shape.Contains(new Cell(2, 0)));
            Assert.IsFalse(shape.Contains(new Cell(3, 0)), "outside the board");
            CollectionAssert.AreEqual(new[] { "##.", "###" }, shape.ToRows());
        }

        [Test]
        public void NoRows_MeansTheWholeBoard()
        {
            Assert.AreEqual(6, BoardShape.Parse(Array.Empty<string>(), 3, 2).Count);
            Assert.AreEqual(6, BoardShape.Parse(null, 3, 2).Count);
            Assert.IsEmpty(BoardShape.Full(3, 2).ToRows());
        }

        [TestCase("###", "2 rows")]
        [TestCase("##/###", "3 letters")]
        [TestCase("#x#/###", "'x'")]
        public void BadRows_SayWhatIsWrong(string rows, string expected)
        {
            var error = Assert.Throws<FormatException>(() => BoardShape.Parse(rows.Split('/'), 3, 2));
            StringAssert.Contains(expected, error.Message);
        }

        [Test]
        public void Resizing_KeepsCellsInPlace()
        {
            var shape = BoardShape.Parse(new[] { "#..", "##." }, 3, 2);
            CollectionAssert.AreEqual(new[] { "....", "#...", "##.." }, shape.Resized(4, 3).ToRows());
            Assert.AreEqual(12, BoardShape.Full(3, 2).Resized(4, 3).Count, "a full board stays full");
        }

        [Test]
        public void EveryPreset_FitsItsBoard([ValueSource(nameof(PresetNames))] string name, [Values(7, 12, 30)] int width)
        {
            int height = width * 4 / 3;
            var shape = ShapePresets.All.First(preset => preset.Name == name).Build(width, height);
            var cells = shape.Cells().ToList();

            Assert.That(shape.Count, Is.InRange(width * height / 4, width * height - 1));
            Assert.AreEqual((0, width - 1), (cells.Min(c => c.X), cells.Max(c => c.X)), "does not span the width");
            Assert.AreEqual((0, height - 1), (cells.Min(c => c.Y), cells.Max(c => c.Y)), "does not span the height");
        }

        static string[] PresetNames => ShapePresets.All.Select(preset => preset.Name).ToArray();

        [Test]
        public void Level_KnowsItsShape_AndRejectsArrowsOutsideIt()
        {
            var data = TestLevels.Data("3x3: 0 0 RR");
            data.shape = new[] { "...", "#..", "###" };
            Assert.AreEqual(4, LevelFactory.Create(LevelJson.Read(LevelJson.Write(data))).Shape.Count);

            data.shape = new[] { "###", "###", "##." };
            StringAssert.Contains("leaves the board", Assert.Throws<FormatException>(() => LevelFactory.Create(data)).Message);
        }

        [Test]
        public void Arrows_FlyAcrossGaps_ButNotThroughArrowsBeyondThem()
        {
            var data = TestLevels.Data("5x2: 0 0 R, 4 0 U, 0 1 R");
            data.shape = new[] { "##..#", "##..#" };
            var board = new Board(LevelFactory.Create(data));

            Assert.AreEqual(1, board.BlockerOf(0));
            board.Remove(1);
            Assert.IsTrue(board.CanExit(0));
        }
    }
}
