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
    public class ComboTests
    {
        // Arrows 0 to 2 are free. Arrow 3 is blocked by arrow 4.
        const string Board = "6x4: 0 0 UU, 1 0 UU, 2 0 UU, 3 0 R, 5 0 UU";
        static readonly Vector2 OnBlocked = new(3.5f, 0);

        GameController _game;
        ComboView _view;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _view = Object.FindAnyObjectByType<ComboView>();
            _game.Load(TestLevels.Parse(Board));
            yield return null;
        }

        void TapFree(int id) => Assert.AreEqual(TapResult.Released, _game.TapCell(new Vector2(id, 1)));

        [UnityTest]
        public IEnumerator QuickTaps_ShowTheCounter_FromTheSecondOne()
        {
            TapFree(0);
            yield return null;
            Assert.IsFalse(_view.IsShown, "one arrow is not a combo");

            TapFree(1);
            yield return null;
            Assert.IsTrue(_view.IsShown);
            Assert.AreEqual("x2", _view.Text);

            TapFree(2);
            yield return null;
            Assert.AreEqual("x3", _view.Text);
        }

        [UnityTest]
        public IEnumerator BlockedTap_EndsTheCombo()
        {
            TapFree(0);
            TapFree(1);
            yield return null;
            Assert.AreEqual(TapResult.Blocked, _game.TapCell(OnBlocked));
            Assert.AreEqual(0, _game.Combo.Count);

            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(_view.IsShown);
        }

        [UnityTest]
        public IEnumerator Waiting_EndsTheCombo()
        {
            TapFree(0);
            TapFree(1);
            yield return new WaitForSeconds(_game.ComboWindow + 0.6f);
            Assert.AreEqual(0, _game.Combo.Count);
            Assert.IsFalse(_view.IsShown);
        }

        [UnityTest]
        public IEnumerator EmptyTap_KeepsTheCombo_RestartEndsIt()
        {
            TapFree(0);
            TapFree(1);
            Assert.AreEqual(TapResult.Ignored, _game.TapCell(new Vector2(0, 1)));
            Assert.AreEqual(2, _game.Combo.Count);

            _game.Restart();
            Assert.AreEqual(0, _game.Combo.Count);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bursts_GrowWithTheCombo()
        {
            TapFree(0);
            float first = Object.FindAnyObjectByType<Burst>().Strength;
            TapFree(1);
            TapFree(2);
            float best = 0f;
            foreach (var burst in Object.FindObjectsByType<Burst>()) best = Mathf.Max(best, burst.Strength);
            Assert.AreEqual(1f, first);
            Assert.Greater(best, 1.1f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Counter_DoesNotStealTaps()
        {
            TapFree(0);
            TapFree(1);
            yield return null;
            // Put a free arrow right behind the counter.
            _view.transform.position = _game.View.CellToScreen(new Vector2(2, 1));
            yield return null;
            Assert.AreEqual(TapResult.Released, _game.TapScreen(_game.View.CellToScreen(new Vector2(2, 1))));
        }
    }
}
