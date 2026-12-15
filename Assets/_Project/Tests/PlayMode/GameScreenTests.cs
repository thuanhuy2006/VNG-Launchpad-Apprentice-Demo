using System.Collections;
using MazeOut.Core;
using MazeOut.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    public class GameScreenTests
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

        [UnityTest]
        public IEnumerator TestBoard_HasTenArrows_AndCanBeCleared()
        {
            Assert.AreEqual(10, _game.Board.Remaining);
            Assert.AreEqual("Arrows left: 10", _screen.ArrowsLeftText);
            Assert.IsFalse(_screen.IsClearedShown);

            while (_game.Board.Remaining > 0)
            {
                var exits = _game.Board.ExitableArrows();
                Assert.IsNotEmpty(exits, "stuck");
                var head = _game.Board.Level.Arrows[exits[0]].Head;
                Assert.AreEqual(TapResult.Released, _game.TapScreen(_game.View.CellToScreen(new Vector2(head.X, head.Y))));
                yield return null;
            }

            Assert.AreEqual("Arrows left: 0", _screen.ArrowsLeftText);
            Assert.IsTrue(_screen.IsClearedShown);
        }

        [UnityTest]
        public IEnumerator RestartButton_BringsBackEveryArrow()
        {
            _game.TapCell(CellOf(_game.Board.ExitableArrows()[0]));
            yield return null;
            Assert.AreEqual("Arrows left: 9", _screen.ArrowsLeftText);

            _screen.RestartButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(10, _game.Board.Remaining);
            Assert.AreEqual("Arrows left: 10", _screen.ArrowsLeftText);
            Assert.AreEqual(10, Object.FindObjectsByType<ArrowView>().Length);
        }

        [UnityTest]
        public IEnumerator TapOnButton_DoesNotReachTheArrowBehindIt()
        {
            var target = _game.View.CellToScreen(CellOf(_game.Board.ExitableArrows()[0]));
            _screen.RestartButton.transform.position = target;
            yield return null;

            Assert.AreEqual(TapResult.Ignored, _game.TapScreen(target));
            Assert.AreEqual(10, _game.Board.Remaining);
        }

        Vector2 CellOf(int id)
        {
            var head = _game.Board.Level.Arrows[id].Head;
            return new Vector2(head.X, head.Y);
        }
    }
}
