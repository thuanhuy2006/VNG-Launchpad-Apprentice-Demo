using System.Collections.Generic;
using System.Linq;
using MazeOut.Core;
using NUnit.Framework;
using UnityEngine;

namespace MazeOut.Tests
{
    public class PortalGeneratorTests
    {
        static LevelRecipe Recipe(int portals, int sharedExits = 30, int diagonals = 25) => new()
        {
            width = 8, height = 10, arrows = 16, difficulty = 40, complexity = 40, diagonals = diagonals,
            portals = portals, sharedExits = sharedExits
        };

        static List<LevelData> Boards(LevelRecipe recipe, int seeds)
        {
            var boards = new List<LevelData>();
            for (int seed = 1; seed <= seeds; seed++)
            {
                recipe.seed = seed;
                var data = LevelGenerator.Generate(recipe);
                if (data != null) boards.Add(data);
            }
            return boards;
        }

        [Test]
        public void PortalBoards_AreSolvable_AndFullAroundThePortals([Values(1, 3, 5)] int portals)
        {
            var boards = Boards(Recipe(portals), 30);
            Assert.Greater(boards.Count, 10, "too many attempts failed");
            foreach (var data in boards)
            {
                var level = LevelFactory.Create(data);
                CollectionAssert.Contains(data.mechanics, Mechanics.Portals);
                Assert.AreEqual(portals, level.Portals.Count(portal => !portal.IsExit), $"seed {data.recipe.seed}");
                Assert.IsTrue(LevelSolver.Solve(level).Solvable, $"seed {data.recipe.seed}");

                int covered = level.Arrows.Sum(arrow => arrow.Cells.Count) + level.Portals.Count;
                Assert.AreEqual(level.Shape.Count, covered, $"seed {data.recipe.seed}: every cell holds an arrow or a portal");
            }
        }

        [Test]
        public void EveryEntrance_HasExactlyTheUsesItsArrowsNeed()
        {
            foreach (var data in Boards(Recipe(4), 15))
            {
                var level = LevelFactory.Create(data);
                var board = new Board(level);
                foreach (int id in LevelSolver.Solve(level).Order) board.Remove(id);
                foreach (var portal in level.Portals.Where(portal => !portal.IsExit))
                {
                    Assert.Greater(portal.Uses, 0);
                    Assert.AreEqual(0, board.UsesLeft(portal.Id), $"seed {data.recipe.seed}: entrance {portal.Cell}");
                }
            }
        }

        [Test]
        public void SharedExits_LetSeveralEntrancesLeadToOneExit()
        {
            var always = Boards(Recipe(4, sharedExits: 100), 10).Select(LevelFactory.Create).ToList();
            var never = Boards(Recipe(4, sharedExits: 0), 10).Select(LevelFactory.Create).ToList();

            Assert.IsTrue(always.All(level => level.Portals.Count(portal => portal.IsExit) == 1));
            Assert.IsTrue(never.All(level => level.Portals.Count(portal => portal.IsExit) == 4));
        }

        [Test]
        public void SameRecipeAndSeed_GiveTheSamePortals()
        {
            var recipe = Recipe(3);
            recipe.seed = 7;
            Assert.AreEqual(JsonUtility.ToJson(LevelGenerator.Generate(recipe)), JsonUtility.ToJson(LevelGenerator.Generate(recipe.Clone())));
        }

        [Test]
        public void NoPortals_LeavesTheBoardWithout()
        {
            var data = Boards(Recipe(0), 3)[0];
            Assert.IsEmpty(data.portals);
            CollectionAssert.DoesNotContain(data.mechanics, Mechanics.Portals);
        }
    }
}
