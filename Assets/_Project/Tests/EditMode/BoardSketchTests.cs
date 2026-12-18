using System;
using MazeOut.Core;
using MazeOut.Editor;
using NUnit.Framework;
using UnityEngine;

namespace MazeOut.Tests
{
    /// <summary>The hand-drawing part of the level generator window.</summary>
    public class BoardSketchTests
    {
        static BoardSketch Sketch(int width = 6, int height = 5) => new(new LevelRecipe { width = width, height = height });

        static string Draw(BoardSketch sketch, params (int x, int y)[] path)
        {
            sketch.StartArrow(new Cell(path[0].x, path[0].y));
            for (int i = 1; i < path.Length; i++) sketch.DragTo(new Cell(path[i].x, path[i].y));
            return sketch.FinishArrow();
        }

        [Test]
        public void Dragging_DrawsAnArrow_AndFillsInSkippedCells()
        {
            var sketch = Sketch();
            Assert.IsNull(Draw(sketch, (0, 0), (3, 0), (3, 2), (4, 3)));

            var arrow = sketch.Recipe.drawn[0];
            Assert.AreEqual((0, 0, "RRRUUE"), (arrow.x, arrow.y, arrow.moves));
        }

        [Test]
        public void DraggingBack_ShortensTheArrow()
        {
            var sketch = Sketch();
            Draw(sketch, (0, 0), (3, 0), (1, 0), (1, 1));
            Assert.AreEqual("RU", sketch.Recipe.drawn[0].moves);
        }

        [Test]
        public void Arrows_StopAtOtherArrows_AndAtGaps()
        {
            var sketch = Sketch();
            sketch.SetCell(new Cell(3, 2), false);
            Draw(sketch, (2, 0), (2, 1));
            Draw(sketch, (0, 0), (5, 0));
            Draw(sketch, (0, 2), (5, 2));

            Assert.AreEqual("R", sketch.Recipe.drawn[1].moves);
            Assert.AreEqual("RR", sketch.Recipe.drawn[2].moves);
        }

        [Test]
        public void WrongArrows_AreRefused_WithAReason()
        {
            var sketch = Sketch();
            StringAssert.Contains("two cells", Draw(sketch, (0, 0)));
            Assert.IsNull(Draw(sketch, (0, 0), (1, 0)));
            StringAssert.Contains("circle", Draw(sketch, (5, 0), (4, 0)));
            StringAssert.Contains("own body", Draw(sketch, (2, 1), (2, 3), (4, 3), (4, 2), (3, 2)));
            Assert.AreEqual(1, sketch.Recipe.drawn.Length);
        }

        [Test]
        public void RemovingCells_RemovesTheArrowsOnThem()
        {
            var sketch = Sketch();
            Draw(sketch, (0, 0), (2, 0));
            Draw(sketch, (0, 2), (2, 2));

            sketch.SetCell(new Cell(1, 0), false);
            Assert.AreEqual(1, sketch.Recipe.drawn.Length);
            Assert.AreEqual(29, sketch.Recipe.Board.Count);

            sketch.SetShape(sketch.Recipe.Board.Resized(2, 5));
            Assert.IsEmpty(sketch.Recipe.drawn);
            Assert.AreEqual(2, sketch.Recipe.width);
        }

        [Test]
        public void ClickingAnArrow_RemovesIt()
        {
            var sketch = Sketch();
            Draw(sketch, (0, 0), (2, 0));
            Assert.IsFalse(sketch.RemoveArrowAt(new Cell(0, 1)));
            Assert.IsTrue(sketch.RemoveArrowAt(new Cell(1, 0)));
            Assert.IsEmpty(sketch.Recipe.drawn);
        }

        [Test]
        public void Picture_BecomesAShape([Values] bool transparent)
        {
            // An L, four times as large as the board, with an empty border around it.
            var picture = new Texture2D(20, 24);
            var back = transparent ? Color.clear : Color.white;
            for (int x = 0; x < 20; x++)
                for (int y = 0; y < 24; y++)
                    picture.SetPixel(x, y, x >= 4 && x < 16 && y >= 4 && y < 20 && (x < 8 || y < 8) ? Color.red : back);

            CollectionAssert.AreEqual(new[] { "#..", "#..", "#..", "###" }, PictureShape.Read(picture, 3).ToRows());
            UnityEngine.Object.DestroyImmediate(picture);
        }

        [Test]
        public void TallPicture_StaysWithinTheLargestBoard()
        {
            var picture = new Texture2D(10, 100);
            for (int x = 0; x < 10; x++)
                for (int y = 0; y < 100; y++)
                    picture.SetPixel(x, y, x == 0 ? Color.white : Color.black);
            var shape = PictureShape.Read(picture, 20);
            Assert.AreEqual((4, LevelRecipe.MaxHeight), (shape.Width, shape.Height));
            UnityEngine.Object.DestroyImmediate(picture);
        }

        [Test]
        public void EmptyPicture_IsRefused()
        {
            var picture = new Texture2D(4, 4);
            for (int i = 0; i < 16; i++) picture.SetPixel(i % 4, i / 4, Color.white);
            Assert.Throws<ArgumentException>(() => PictureShape.Read(picture, 5));
            UnityEngine.Object.DestroyImmediate(picture);
        }
    }
}
