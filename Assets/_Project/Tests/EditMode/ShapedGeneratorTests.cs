using System;
using System.Linq;
using MazeOut.Core;
using NUnit.Framework;

namespace MazeOut.Tests
{
    /// <summary>Boards with a custom shape, and boards where some arrows were drawn by hand.</summary>
    public class ShapedGeneratorTests
    {
        static LevelRecipe Recipe(int width, int height, int diagonals = 0) =>
            new() { width = width, height = height, difficulty = 50, complexity = 50, diagonals = diagonals };

        static ArrowData Arrow(int x, int y, string moves) => new() { x = x, y = y, moves = moves };

        static int CountGoodBoards(LevelRecipe recipe, int seeds)
        {
            int made = 0;
            for (recipe.seed = 1; recipe.seed <= seeds; recipe.seed++)
            {
                var data = LevelGenerator.Generate(recipe);
                if (data == null) continue;
                // Also checks that no arrow leaves the shape.
                var level = LevelFactory.Create(data);
                Assert.IsTrue(LevelSolver.Solve(level).Solvable, $"seed {recipe.seed}");
                Assert.AreEqual(recipe.arrows, level.Arrows.Count);
                Assert.AreEqual(recipe.Board.Count, level.Arrows.Sum(arrow => arrow.Cells.Count), "some cells are empty");
                made++;
            }
            return made;
        }

        [Test]
        public void EveryPreset_GetsFilled([ValueSource(nameof(PresetNames))] string name, [Values(0, 30)] int diagonals)
        {
            var recipe = Recipe(13, 17, diagonals);
            recipe.shape = ShapePresets.All.First(preset => preset.Name == name).Build(13, 17).ToRows();
            recipe.arrows = (recipe.MinArrows + recipe.MaxArrows) / 2;

            Assert.GreaterOrEqual(CountGoodBoards(recipe, 20), 18, "too many attempts failed");
        }

        static string[] PresetNames => ShapePresets.All.Select(preset => preset.Name).ToArray();

        [Test]
        public void SeparateIslands_EachGetTheirOwnArrows()
        {
            var recipe = Recipe(9, 8);
            recipe.shape = new[] { "###...###", "###...###", ".........", "...###...", "...###...", ".........", "###...###", "###...###" };
            recipe.arrows = 6;
            Assert.GreaterOrEqual(CountGoodBoards(recipe, 20), 18);
        }

        [Test]
        public void DrawnArrows_StayExactlyAsDrawn()
        {
            var recipe = Recipe(9, 11);
            recipe.drawn = new[] { Arrow(4, 4, "UUU"), Arrow(0, 0, "RRRRU"), Arrow(7, 8, "LDDR") };
            recipe.arrows = 16;

            Assert.GreaterOrEqual(CountGoodBoards(recipe, 20), 18);
            recipe.seed = 1;
            var arrows = LevelGenerator.Generate(recipe).arrows;
            for (int i = 0; i < recipe.drawn.Length; i++)
                Assert.AreEqual((recipe.drawn[i].x, recipe.drawn[i].y, recipe.drawn[i].moves), (arrows[i].x, arrows[i].y, arrows[i].moves));
        }

        [Test]
        public void FullDifficulty_AlsoWorksOnShapes_AndAroundDrawnArrows()
        {
            var recipe = Recipe(13, 15);
            recipe.difficulty = 100;
            recipe.shape = ShapePresets.All.First(preset => preset.Name == "Heart").Build(13, 15).ToRows();
            recipe.drawn = new[] { Arrow(4, 6, "UUUURRRRDDDD"), Arrow(6, 2, "UUUU") };
            recipe.arrows = 20;

            var best = LevelGenerator.Search(recipe, 10, 1)[0];
            Assert.AreEqual(20, best.Report.LayerSizes.Count);
            Assert.AreEqual("UUUURRRRDDDD", best.Data.arrows[0].moves);
        }

        [Test]
        public void GrowingDrawnArrows_OnlyAddsToTheirTails()
        {
            var recipe = Recipe(8, 8);
            recipe.drawn = new[] { Arrow(4, 4, "U"), Arrow(1, 1, "RR") };
            recipe.growDrawn = true;
            recipe.arrows = 9;
            int longer = 0;
            for (recipe.seed = 1; recipe.seed <= 20; recipe.seed++)
            {
                var data = LevelGenerator.Generate(recipe);
                Assert.IsNotNull(data);
                var level = LevelFactory.Create(data);
                for (int i = 0; i < 2; i++)
                {
                    var drawn = recipe.drawn[i];
                    StringAssert.EndsWith(drawn.moves, data.arrows[i].moves);
                    var cells = level.Arrows[i].Cells;
                    Assert.AreEqual(new Cell(drawn.x, drawn.y), cells[cells.Count - 1 - drawn.moves.Length]);
                    if (cells.Count > drawn.moves.Length + 1) longer++;
                }
            }
            Assert.Greater(longer, 10);
            Assert.AreEqual(20, CountGoodBoards(recipe, 20));
        }

        [Test]
        public void FullyDrawnBoard_IsUsedAsItIs()
        {
            var recipe = Recipe(3, 3);
            recipe.drawn = new[] { Arrow(0, 0, "RR"), Arrow(0, 1, "RR"), Arrow(0, 2, "RR") };
            recipe.arrows = 3;
            Assert.AreEqual((3, 3), (recipe.MinArrows, recipe.MaxArrows));
            Assert.AreEqual(1, CountGoodBoards(recipe, 1));
        }

        [Test]
        public void SameShapeAndSeed_GiveTheSameBoard()
        {
            var recipe = Recipe(9, 9, 20);
            recipe.shape = ShapePresets.All[0].Build(9, 9).ToRows();
            recipe.drawn = new[] { Arrow(4, 4, "UU") };
            recipe.arrows = 10;
            string Moves() => string.Join(" ", LevelGenerator.Generate(recipe.Clone()).arrows.Select(a => $"{a.x},{a.y}{a.moves}"));
            Assert.AreEqual(Moves(), Moves());
        }

        [Test]
        public void ImpossibleRequests_SayWhy()
        {
            void Rejects(string expected, LevelRecipe recipe)
            {
                var error = Assert.Catch(() => LevelGenerator.Generate(recipe));
                Assert.That(error, Is.InstanceOf<ArgumentException>().Or.InstanceOf<FormatException>());
                StringAssert.Contains(expected, error.Message);
            }

            var lonely = Recipe(4, 3);
            lonely.shape = new[] { "##.#", "##..", "##.." };
            lonely.arrows = 2;
            Rejects("(3,2)", lonely);

            var circle = Recipe(6, 4);
            circle.drawn = new[] { Arrow(0, 0, "R"), Arrow(5, 0, "L") };
            circle.arrows = 5;
            Rejects("circle", circle);

            var overlap = Recipe(6, 4);
            overlap.drawn = new[] { Arrow(0, 0, "R"), Arrow(1, 0, "U") };
            overlap.arrows = 5;
            Rejects("already occupied", overlap);

            var empty = Recipe(3, 3);
            empty.shape = new[] { "...", "...", "..." };
            Rejects("shape", empty);
        }

        // Straight moves alternate between the two colours of a chessboard, so each arrow evens out at most one cell.
        [Test]
        public void FewestArrows_FollowsTheChessboardRule()
        {
            var recipe = Recipe(7, 7);
            recipe.shape = new[] { "...#...", "..###..", ".#####.", "#######", ".#####.", "..###..", "...#..." };
            Assert.AreEqual(7, recipe.MinArrows);
            recipe.diagonals = 30;
            Assert.AreEqual(3, recipe.MinArrows);
        }

        [Test]
        public void ShapeThatCannotBeFilled_NamesTheLeftoverCells_AndStopsEarly()
        {
            // One arrow covers two of the four arms at most, and the other two are single cells.
            var recipe = Recipe(3, 3);
            recipe.shape = new[] { ".#.", "###", ".#." };
            recipe.arrows = recipe.MinArrows;
            int calls = 0;
            Assert.IsEmpty(LevelGenerator.Search(recipe, 500, 3, _ => ++calls > 0));
            Assert.Less(calls, 100);
            Assert.IsNotEmpty(LevelGenerator.FindHoles(recipe));
        }
    }
}
