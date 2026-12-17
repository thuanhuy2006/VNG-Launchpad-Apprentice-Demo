using MazeOut.Game;
using NUnit.Framework;

namespace MazeOut.PlayTests
{
    /// <summary>Gives the tests progress of their own, so that of whoever runs them stays as it is.</summary>
    [SetUpFixture]
    public class TestProgress
    {
        [OneTimeSetUp]
        public void UseOwnKey()
        {
            Progress.Key = "mazeout.level.test";
            Progress.Clear();
        }

        [OneTimeTearDown]
        public void Restore()
        {
            Progress.Clear();
            Progress.Key = Progress.DefaultKey;
        }
    }
}
