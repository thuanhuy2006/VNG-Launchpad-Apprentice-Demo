using System.Collections;
using MazeOut.Core;
using MazeOut.Game;
using MazeOut.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    /// <summary>Loading the scene again stands for closing the game and coming back.</summary>
    public class ProgressTests
    {
        GameController _game;

        [UnitySetUp]
        public IEnumerator StartNewGame()
        {
            Progress.Clear();
            yield return Reopen();
        }

        [TearDown]
        public void CleanUp() => Progress.Clear();

        IEnumerator Reopen()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            yield return null;
        }

        int ReleaseOne()
        {
            int id = _game.Board.ExitableArrows()[0];
            var head = _game.Board.Level.Arrows[id].Head;
            Assert.AreEqual(TapResult.Released, _game.TapCell(new Vector2(head.X, head.Y)));
            return id;
        }

        void Clear()
        {
            while (_game.Board.Remaining > 0) ReleaseOne();
        }

        [UnityTest]
        public IEnumerator HalfPlayedLevel_OpensAgain_WithAFullBoard()
        {
            Assert.AreEqual(1, _game.LevelNumber);
            _game.PlayLevel(3);
            int all = _game.Board.Remaining;
            ReleaseOne();

            yield return Reopen();
            Assert.AreEqual(3, _game.LevelNumber);
            Assert.AreEqual(all, _game.Board.Remaining);
        }

        [UnityTest]
        public IEnumerator ClearedLevel_ContinuesWithTheNext_EvenWithoutPressingTheButton()
        {
            Clear();
            yield return Reopen();
            Assert.AreEqual(2, _game.LevelNumber);
            Assert.AreEqual(LevelCatalog.Load(2).Arrows.Count, _game.Board.Remaining);
        }

        [UnityTest]
        public IEnumerator LastLevel_StartsOver()
        {
            _game.PlayLevel(LevelCatalog.Count);
            Clear();
            yield return Reopen();
            Assert.AreEqual(1, _game.LevelNumber);
        }

        [UnityTest]
        public IEnumerator ReplayingAClearedLevel_OpensThatLevelAgain()
        {
            Clear();
            _game.Restart();
            yield return Reopen();
            Assert.AreEqual(1, _game.LevelNumber);
        }

        [UnityTest]
        public IEnumerator BoardFromTheGenerator_LeavesTheProgressAlone()
        {
            _game.PlayLevel(2);
            _game.Load(TestLevels.Parse("6x4: 0 0 UU, 5 0 UU"));
            Clear();
            yield return Reopen();
            Assert.AreEqual(2, _game.LevelNumber);
        }

        [UnityTest]
        public IEnumerator ImpossibleSave_StartsFromTheFirstLevel([Values(-4, 99)] int level)
        {
            Progress.Save(level);
            yield return Reopen();
            Assert.AreEqual(1, _game.LevelNumber);
        }

        [Test]
        public void LevelAddedAfterTheLast_IsTheOneToContinueWith()
        {
            Progress.Save(6);
            Assert.AreEqual(Progress.NoLevel, Progress.LevelToOpen(5));
            Assert.AreEqual(6, Progress.LevelToOpen(6));
        }
    }
}
