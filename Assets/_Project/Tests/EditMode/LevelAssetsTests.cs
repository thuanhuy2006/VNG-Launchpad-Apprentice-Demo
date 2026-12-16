using MazeOut.Core;
using MazeOut.Game;
using NUnit.Framework;

namespace MazeOut.Tests
{
    public class LevelAssetsTests
    {
        [Test]
        public void EveryLevelFile_IsValidAndSolvable()
        {
            Assert.Greater(LevelCatalog.Count, 0);
            for (int number = 1; number <= LevelCatalog.Count; number++)
                Assert.IsTrue(LevelSolver.Solve(LevelCatalog.Load(number)).Solvable, $"level {number}");
        }
    }
}
