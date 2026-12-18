using System.Collections;
using MazeOut.Core;
using MazeOut.Game;
using MazeOut.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MazeOut.PlayTests
{
    public class GameScreenTests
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

        [UnityTest]
        public IEnumerator Board_FitsOnScreen([Values("3x3: 0 0 RR", "20x28: 0 0 RR", "30x40: 0 0 RR", "6x40: 0 0 RR")] string board)
        {
            var level = TestLevels.Parse(board);
            _game.Load(level);
            yield return null;

            // Half a cell around the dots, where a tap still counts for the board.
            var min = _game.View.CellToScreen(new Vector2(-0.5f, -0.5f));
            var max = _game.View.CellToScreen(new Vector2(level.Width - 0.5f, level.Height - 0.5f));

            Assert.Greater(min.y, 0f);
            Assert.Greater(min.x, 0f);
            Assert.Less(max.x, Screen.width);
            Assert.Less(max.y, Screen.height);
        }

        [UnityTest]
        public IEnumerator FirstLevel_LoadsFromItsFile_AndCanBeCleared()
        {
            Assert.AreEqual(LevelCatalog.Load(1).Arrows.Count, _game.Board.Remaining);
            Assert.IsFalse(_screen.IsClearedShown);

            while (_game.Board.Remaining > 0)
            {
                var exits = _game.Board.ExitableArrows();
                Assert.IsNotEmpty(exits, "stuck");
                var head = _game.Board.Level.Arrows[exits[0]].Head;
                Assert.AreEqual(TapResult.Released, _game.TapScreen(_game.View.CellToScreen(new Vector2(head.X, head.Y))));
                yield return null;
            }

            yield return Wait.Until(() => _screen.IsClearedShown, 3f, "no message");
        }

        [UnityTest]
        public IEnumerator RestartButton_BringsBackEveryArrow()
        {
            int all = _game.Board.Remaining;
            _game.TapCell(CellOf(_game.Board.ExitableArrows()[0]));
            yield return null;
            Assert.AreEqual(all - 1, _game.Board.Remaining);

            _screen.RestartButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(all, _game.Board.Remaining);
            Assert.AreEqual(all, Object.FindObjectsByType<ArrowView>().Length);
            Assert.IsNull(Object.FindAnyObjectByType<Burst>(), "effects of the old board are still showing");
        }

        [UnityTest]
        public IEnumerator Screen_ShowsARestartIcon_AndNoTextWhilePlaying()
        {
            var icon = _screen.RestartButton.transform.Find("Icon");
            Assert.IsNotNull(icon, "no icon on the restart button");
            Assert.IsNotNull(icon.GetComponent<Image>().sprite);
            // The clock belongs to the HUD, which shares this canvas.
            Assert.IsEmpty(System.Array.FindAll(_screen.GetComponentsInChildren<TMP_Text>(),
                text => text.GetComponentInParent<HudView>() == null));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TapOnButton_DoesNotReachTheArrowBehindIt()
        {
            int all = _game.Board.Remaining;
            var target = _game.View.CellToScreen(CellOf(_game.Board.ExitableArrows()[0]));
            _screen.RestartButton.gameObject.SetActive(true);
            yield return null;
            _screen.RestartButton.transform.position = target;
            yield return null;

            Assert.AreEqual(TapResult.Ignored, _game.TapScreen(target));
            Assert.AreEqual(all, _game.Board.Remaining);
        }

        Vector2 CellOf(int id)
        {
            var head = _game.Board.Level.Arrows[id].Head;
            return new Vector2(head.X, head.Y);
        }
    }
}
