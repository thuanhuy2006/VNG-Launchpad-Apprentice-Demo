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
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _screen = Object.FindAnyObjectByType<GameScreen>();
            yield return null;
        }

        bool IsNextShown => _screen.NextButton.gameObject.activeInHierarchy;
        bool IsRestartShown => _screen.RestartButton.gameObject.activeInHierarchy;

        IEnumerator NextShown() => Wait.Until(() => IsNextShown, 3f, $"no way on from level {_game.LevelNumber}");

        IEnumerator RestartShown() => Wait.Until(() => IsRestartShown, 4f, "no way to play again");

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
            yield return NextShown();

            _screen.NextButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, _game.LevelNumber);
            Assert.AreEqual(LevelCatalog.Load(2).Arrows.Count, _game.Board.Remaining);
            Assert.IsFalse(IsNextShown);
            Assert.IsFalse(_screen.IsClearedShown);
        }

        [UnityTest]
        public IEnumerator RestartButton_IsHiddenWhilePlaying_AndComesBackASecondAfterTheNextButton()
        {
            Assert.IsFalse(IsRestartShown, "shown at the start");
            var head = _game.Board.Level.Arrows[_game.Board.ExitableArrows()[0]].Head;
            _game.TapCell(new Vector2(head.X, head.Y));
            yield return null;
            Assert.IsFalse(IsRestartShown, "shown while playing");

            Clear();
            yield return NextShown();
            float shownAt = Time.time;
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(IsRestartShown, "came together with the next button");
            var next = ScreenRect(_screen.NextButton).center;

            yield return RestartShown();
            Assert.AreEqual(1f, Time.time - shownAt, 0.25f);
            yield return null;
            Assert.Less(Vector2.Distance(next, ScreenRect(_screen.NextButton).center), 1f, "the next button moved away from the finger");

            _screen.RestartButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(IsRestartShown, "still there after restarting");
            Assert.IsFalse(IsNextShown);
        }

        [UnityTest]
        public IEnumerator LastLevel_ShowsOnlyRestart()
        {
            _game.PlayLevel(LevelCatalog.Count);
            Clear();
            yield return RestartShown();
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(IsNextShown);
            Assert.AreEqual(Screen.width * 0.5f, ScreenRect(_screen.RestartButton).center.x, 1f);
        }

        [UnityTest]
        public IEnumerator EveryLevelLeadsToTheNext_AndTheLastHidesTheButton()
        {
            for (int number = 1; number < LevelCatalog.Count; number++)
            {
                Assert.AreEqual(number, _game.LevelNumber);
                Clear();
                yield return NextShown();
                _screen.NextButton.onClick.Invoke();
                yield return null;
            }

            Clear();
            yield return Wait.Until(() => _screen.IsClearedShown, 3f, "no message");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(IsNextShown);
        }

        [UnityTest]
        public IEnumerator NextButton_IsBigInTheMiddle_WithRestartBelow()
        {
            Clear();
            yield return RestartShown();
            yield return new WaitForSeconds(0.6f);
            var next = ScreenRect(_screen.NextButton);
            Assert.IsFalse(next.Overlaps(ScreenRect(_screen.transform.Find("Cleared"))), "covers the message");
            var restart = ScreenRect(_screen.RestartButton);
            Assert.IsFalse(next.Overlaps(restart), "covers the restart button");
            Assert.AreEqual(Screen.width * 0.5f, next.center.x, 1f);
            Assert.AreEqual(Screen.width * 0.5f, restart.center.x, 1f);
            Assert.Greater(next.width, restart.width * 1.3f, "not the bigger one");
            Assert.Less(restart.yMax, next.yMin, "not below");
            Assert.Greater(restart.yMin, 0f, "off the screen");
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
            yield return NextShown();
        }

        [UnityTest]
        public IEnumerator BoardFromTheGenerator_HasNoNextLevel()
        {
            _game.Load(TestLevels.Parse("3x3: 0 0 RR"));
            Clear();
            yield return Wait.Until(() => _screen.IsClearedShown, 3f, "no message");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(IsNextShown);
        }
    }
}
