using System.Collections;
using MazeOut.Core;
using MazeOut.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    /// <summary>Needs the screen in Main.unity: MazeOut > Build Start Screen.</summary>
    public class StartScreenTests
    {
        GameController _game;
        StartScreen _start;

        [UnitySetUp]
        public IEnumerator StartNewGame()
        {
            StartScreen.ShowOnLaunch = true;
            Progress.Clear();
            yield return Reopen();
        }

        [TearDown]
        public void CleanUp()
        {
            StartScreen.ShowOnLaunch = false;
            Progress.Clear();
        }

        IEnumerator Reopen()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _start = Object.FindAnyObjectByType<StartScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(_start, "Main.unity has no start screen: MazeOut > Build Start Screen");
            // The screen waits a frame for the game to pick its level.
            yield return null;
            yield return null;
        }

        Vector2 FreeArrowOnScreen()
        {
            var head = _game.Board.Level.Arrows[_game.Board.ExitableArrows()[0]].Head;
            return _game.View.CellToScreen(new Vector2(head.X, head.Y));
        }

        [UnityTest]
        public IEnumerator Shows_OnLaunch_AndKeepsTapsOffTheBoard()
        {
            Assert.IsTrue(_start.IsShown);
            int all = _game.Board.Remaining;
            Assert.AreEqual(TapResult.Ignored, _game.TapScreen(FreeArrowOnScreen()));
            Assert.AreEqual(all, _game.Board.Remaining);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayButton_GoesAway_AndTheBoardTakesTaps()
        {
            _start.PlayButton.onClick.Invoke();
            yield return Wait.Until(() => !_start.IsShown, 2f, "the start screen stays");
            Assert.AreEqual(1, _game.LevelNumber);
            Assert.AreEqual(TapResult.Released, _game.TapScreen(FreeArrowOnScreen()));
        }

        [UnityTest]
        public IEnumerator HomeButton_BringsTheScreenBack_AndTheClockWaits()
        {
            _start.PlayButton.onClick.Invoke();
            yield return Wait.Until(() => !_start.IsShown, 2f, "the start screen stays");
            Assert.AreEqual(TapResult.Released, _game.TapScreen(FreeArrowOnScreen()));
            int left = _game.Board.Remaining;

            var hud = Object.FindAnyObjectByType<HudView>();
            hud.HomeButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(_start.IsShown);
            float time = _game.Round.TimeLeft;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(time, _game.Round.TimeLeft, "the clock ran under the start screen");

            // Play goes back to the same board.
            _start.PlayButton.onClick.Invoke();
            yield return Wait.Until(() => !_start.IsShown, 2f, "the start screen stays");
            Assert.AreEqual(left, _game.Board.Remaining);
            Assert.AreEqual(1, _game.LevelNumber);
        }

        [UnityTest]
        public IEnumerator AfterAWin_PlayOpensTheNextLevel()
        {
            if (LevelCatalog.Count < 2) Assert.Ignore("needs two levels");
            _start.PlayButton.onClick.Invoke();
            yield return Wait.Until(() => !_start.IsShown, 2f, "the start screen stays");
            while (_game.Board.Remaining > 0)
            {
                var head = _game.Board.Level.Arrows[_game.Board.ExitableArrows()[0]].Head;
                _game.TapCell(new Vector2(head.X, head.Y));
            }

            _start.Show();
            yield return null;
            Assert.AreEqual("Level 2", _start.LevelLabel.text);
            _start.PlayButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, _game.LevelNumber);
            Assert.IsTrue(_game.IsPlaying);
        }

        [UnityTest]
        public IEnumerator NewGame_OpensOnlyTheFirstLevel()
        {
            Assert.AreEqual("Level 1", _start.LevelLabel.text);
            Assert.AreEqual(LevelCatalog.Count, _start.LevelButtons.Count);
            Assert.IsTrue(_start.LevelButtons[0].interactable);
            for (int i = 1; i < _start.LevelButtons.Count; i++)
                Assert.IsFalse(_start.LevelButtons[i].interactable, $"level {i + 1} is open");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReachedLevels_CanBePlayedAgain()
        {
            Progress.Save(3);
            yield return Reopen();
            Assert.AreEqual("Level 3", _start.LevelLabel.text);
            Assert.IsTrue(_start.LevelButtons[2].interactable);
            if (_start.LevelButtons.Count > 3) Assert.IsFalse(_start.LevelButtons[3].interactable);

            _start.LevelButtons[1].onClick.Invoke();
            yield return Wait.Until(() => !_start.IsShown, 2f, "the start screen stays");
            Assert.AreEqual(2, _game.LevelNumber);

            // Replaying an earlier level keeps the later ones open.
            yield return Reopen();
            Assert.AreEqual("Level 2", _start.LevelLabel.text);
            Assert.IsTrue(_start.LevelButtons[2].interactable);
        }
    }
}
