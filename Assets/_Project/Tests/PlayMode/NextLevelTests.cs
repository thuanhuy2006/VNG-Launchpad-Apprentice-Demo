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
    public class NextLevelTests
    {
        GameController _game;
        GameScreen _screen;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _screen = Object.FindAnyObjectByType<GameScreen>();
            yield return null;
        }

        bool IsNextShown => _screen.NextButton.gameObject.activeInHierarchy;

        void Clear()
        {
            while (_game.Board.Remaining > 0)
            {
                var head = _game.Board.Level.Arrows[_game.Board.ExitableArrows()[0]].Head;
                Assert.AreEqual(TapResult.Released, _game.TapCell(new Vector2(head.X, head.Y)));
            }
        }

        [UnityTest]
        public IEnumerator NextButton_AppearsOnceCleared_AndOpensTheNextLevel()
        {
            Assert.AreEqual(1, _game.LevelNumber);
            Assert.IsFalse(IsNextShown, "shown before the board is clear");

            Clear();
            yield return null;
            Assert.IsTrue(IsNextShown);

            _screen.NextButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, _game.LevelNumber);
            Assert.AreEqual(LevelCatalog.Load(2).Arrows.Count, _game.Board.Remaining);
            Assert.IsFalse(IsNextShown);
            Assert.IsFalse(_screen.IsClearedShown);
        }

        [UnityTest]
        public IEnumerator EveryLevelLeadsToTheNext_AndTheLastHidesTheButton()
        {
            for (int number = 1; number < LevelCatalog.Count; number++)
            {
                Assert.AreEqual(number, _game.LevelNumber);
                Clear();
                Assert.IsTrue(IsNextShown, $"no way on from level {number}");
                _screen.NextButton.onClick.Invoke();
                yield return null;
            }

            Clear();
            yield return null;
            Assert.IsTrue(_screen.IsClearedShown);
            Assert.IsFalse(IsNextShown);
        }

        [UnityTest]
        public IEnumerator NextButton_CoversNeitherTheMessageNorRestart()
        {
            Clear();
            yield return null;
            var next = ScreenRect(_screen.NextButton);
            Assert.IsFalse(next.Overlaps(ScreenRect(_screen.transform.Find("Cleared"))), "covers the message");
            Assert.IsFalse(next.Overlaps(ScreenRect(_screen.RestartButton)), "covers the restart button");
        }

        static Rect ScreenRect(Component part)
        {
            var corners = new Vector3[4];
            part.GetComponent<RectTransform>().GetWorldCorners(corners);
            return new Rect(corners[0], corners[2] - corners[0]);
        }

        [UnityTest]
        public IEnumerator Restart_StaysOnTheSameLevel()
        {
            _game.PlayLevel(2);
            Clear();
            _screen.RestartButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, _game.LevelNumber);
            Assert.IsFalse(IsNextShown);

            Clear();
            Assert.IsTrue(IsNextShown);
        }

        [UnityTest]
        public IEnumerator BoardFromTheGenerator_HasNoNextLevel()
        {
            _game.Load(TestLevels.Parse("3x3: 0 0 RR"));
            Clear();
            yield return null;
            Assert.IsTrue(_screen.IsClearedShown);
            Assert.IsFalse(IsNextShown);
        }
    }
}
