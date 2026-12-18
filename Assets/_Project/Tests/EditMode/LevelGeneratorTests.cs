using System;
using System.Collections.Generic;
using System.Linq;
using MazeOut.Core;
using MazeOut.Game;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class LevelGeneratorTests
    {
        static LevelRecipe Recipe(int width = 7, int height = 9, int arrows = 10, int difficulty = 30, int complexity = 40, int diagonals = 25) =>
            new() { width = width, height = height, arrows = arrows, difficulty = difficulty, complexity = complexity, diagonals = diagonals };

        static IEnumerable<LevelData> Boards(LevelRecipe recipe, int count)
        {
            for (int seed = 1; seed <= count; seed++)
            {
                recipe.seed = seed;
                var data = LevelGenerator.Generate(recipe);
                if (data != null) yield return data;
            }
        }

        [Test]
        public void EveryBoard_IsFullSolvable_AndHasTheAskedNumberOfArrows(
            [Values(5, 10, 20)] int arrows, [Values(0, 100)] int difficulty, [Values(0, 50, 100)] int diagonals)
        {
            int size = arrows == 5 ? 6 : arrows == 10 ? 8 : 11;
            int made = 0;
            foreach (var data in Boards(Recipe(size, size, arrows, difficulty, 50, diagonals), 25))
            {
                var level = LevelFactory.Create(data);
                Assert.AreEqual(arrows, level.Arrows.Count);
                Assert.IsTrue(LevelSolver.Solve(level).Solvable, $"seed {data.recipe.seed}");
                AssertFull(level);
                made++;
            }
            Assert.Greater(made, 22, "too many attempts failed");
        }

        [TestCase(14, 20, 40)]
        [TestCase(30, 40, 150)]
        public void LargeBoards_AreSolvable_AndFull(int width, int height, int arrows)
        {
            var levels = Boards(Recipe(width, height, arrows, 50, 50, 25), 2).Select(LevelFactory.Create).ToList();
            Assert.AreEqual(2, levels.Count, "some boards failed");
            foreach (var level in levels)
            {
                Assert.AreEqual(arrows, level.Arrows.Count);
                Assert.IsTrue(LevelSolver.Solve(level).Solvable);
                AssertFull(level);
            }
        }

        static void AssertFull(Level level) =>
            Assert.AreEqual(level.Width * level.Height, level.Arrows.Sum(arrow => arrow.Cells.Count), "some cells are empty");

        [Test]
        public void SameRecipe_SameBoard_OtherSeed_OtherBoard()
        {
            var recipe = Recipe();
            string first = LevelJson.Write(LevelGenerator.Generate(recipe));
            Assert.AreEqual(first, LevelJson.Write(LevelGenerator.Generate(recipe.Clone())));

            recipe.seed++;
            var other = LevelGenerator.Generate(recipe);
            other.recipe.seed--;
            Assert.AreNotEqual(first, LevelJson.Write(other));
        }

        [Test]
        public void MoreDifficulty_MakesLongerChains_AndFewerWins()
        {
            (double layers, double wins) Average(int difficulty)
            {
                var levels = Boards(Recipe(10, 12, 18, difficulty), 40).Select(LevelFactory.Create).ToList();
                return (levels.Average(l => LevelSolver.Solve(l).LayerSizes.Count),
                        levels.Average(l => DifficultyMeter.WinRate(l, 0.25, 200, 1)));
            }

            var easy = Average(0);
            var hard = Average(100);
            Assert.Less(easy.layers, 3);
            Assert.AreEqual(18, hard.layers, 0.1);
            Assert.Less(hard.wins, easy.wins - 0.1);
        }

        [TestCase(5, 6, 5)]
        [TestCase(9, 12, 16)]
        [TestCase(14, 19, 40)]
        public void FullDifficulty_LetsOnlyOneArrowLeaveAtATime(int width, int height, int arrows)
        {
            foreach (int complexity in new[] { 0, 100 })
                foreach (int diagonals in new[] { 0, 30 })
                {
                    var found = LevelGenerator.Search(Recipe(width, height, arrows, 100, complexity, diagonals), 10, 2);
                    Assert.AreEqual(2, found.Count);
                    foreach (var candidate in found)
                        CollectionAssert.AreEqual(Enumerable.Repeat(1, arrows), candidate.Report.LayerSizes, $"complexity {complexity}, diagonals {diagonals}");
                }
        }

        [Test]
        public void Difficulty_FollowsItsTarget([Values(0, 25, 50, 75, 100)] int difficulty)
        {
            var recipe = Recipe(11, 15, 24, difficulty);
            foreach (var level in Boards(recipe, 10).Select(LevelFactory.Create))
                Assert.AreEqual(recipe.TargetRounds, LevelSolver.Solve(level).LayerSizes.Count, 1);
        }

        [Test]
        public void MoreComplexity_MakesMoreBends()
        {
            double Bends(int complexity) => Boards(Recipe(complexity: complexity, diagonals: 0), 60)
                .SelectMany(data => data.arrows)
                .Average(arrow => (double)Enumerable.Range(1, arrow.moves.Length - 1).Count(i => arrow.moves[i] != arrow.moves[i - 1]));

            Assert.Greater(Bends(100), Bends(0) * 2);
        }

        [Test]
        public void Diagonals_FollowTheirSlider()
        {
            double Share(int diagonals)
            {
                var moves = Boards(Recipe(diagonals: diagonals), 60).SelectMany(data => data.arrows).SelectMany(arrow => arrow.moves).ToList();
                return moves.Count(move => "QEZC".IndexOf(move) >= 0) / (double)moves.Count;
            }

            Assert.AreEqual(0, Share(0));
            // Full boards need straight moves too, so the real share stays below the slider.
            Assert.Greater(Share(50), 0.1);
            Assert.Greater(Share(100), Share(50) + 0.05);
        }

        [Test]
        public void Search_ReturnsTheBestFirst_AndEachBoardCanBeMadeAgain()
        {
            var found = LevelGenerator.Search(Recipe(arrows: 12, difficulty: 50), 200, 3);

            Assert.AreEqual(3, found.Count);
            CollectionAssert.IsOrdered(found.Select(c => c.Error));
            foreach (var candidate in found)
                Assert.AreEqual(LevelJson.Write(candidate.Data), LevelJson.Write(LevelGenerator.Generate(candidate.Data.recipe)));
        }

        // Guards against targets that contradict each other, which makes the search settle for odd boards.
        [TestCase(5, 6, 5, 0)]
        [TestCase(7, 9, 11, 35)]
        [TestCase(10, 12, 22, 85)]
        [TestCase(14, 19, 40, 50)]
        public void Search_ComesCloseToItsTargets(int width, int height, int arrows, int difficulty)
        {
            var recipe = Recipe(width, height, arrows, difficulty, 50, 20);
            Assert.LessOrEqual(LevelGenerator.Search(recipe, 10, 1)[0].Error, 1);
        }

        [Test]
        public void Search_CanBeCancelled()
        {
            int calls = 0;
            LevelGenerator.Search(Recipe(), 200, 20, progress => ++calls < 5);
            Assert.AreEqual(5, calls);
        }

        [Test]
        public void BadRecipe_NamesTheWrongSetting()
        {
            void Rejects(string name, LevelRecipe recipe) =>
                StringAssert.Contains(name, Assert.Throws<ArgumentException>(() => LevelGenerator.Generate(recipe)).Message);

            Rejects("complexity", Recipe(complexity: 101));
            Rejects("arrows", Recipe(width: 4, height: 4, arrows: 30));
            Rejects("arrows", Recipe(width: 14, height: 19, arrows: 10));
            Rejects("width", Recipe(width: 0));
        }
    }
}
