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
    /// <summary>Holding an arrow shows where it would go. It only moves once the finger lifts.</summary>
    public class AimTests
    {
        static readonly Vector2 OnArrow0 = new(0, 0.5f);
        static readonly Vector2 OnArrow1 = new(3, 1);
        static readonly Vector2 FarAway = new(1.8f, -1.5f);

        GameController _game;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _game.Load(TestLevels.Parse(TestLevels.Blocked));
            yield return null;
        }

        Vector2 Screen(Vector2 cell) => _game.View.CellToScreen(cell);

        [UnityTest]
        public IEnumerator Holding_ShowsTheWayOut_WithoutMoving([Values(0, 1)] int id)
        {
            var arrow = _game.View.Get(id);
            Assert.IsFalse(arrow.IsAiming);

            _game.Press(Screen(id == 0 ? OnArrow0 : OnArrow1));
            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(arrow.IsAiming);
            Assert.AreEqual(0f, arrow.Travel);
            Assert.AreEqual(2, _game.Board.Remaining);

            // A straight line from the head to beyond the screen, also when something is in the way.
            var ray = arrow.transform.Find("Aim").GetComponent<LineRenderer>();
            var head = _game.Board.Level.Arrows[id].Head;
            Assert.AreEqual(new Vector3(head.X, head.Y), ray.GetPosition(0));
            var end = Screen(ray.GetPosition(1));
            Assert.IsFalse(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height).Contains(end), "ends on the screen");
            Assert.Less(ray.sortingOrder, arrow.GetComponent<LineRenderer>().sortingOrder, "covers the arrows");
        }

        [UnityTest]
        public IEnumerator LettingGo_SendsTheArrow_AndHidesTheRay([Values(0, 1)] int id)
        {
            var arrow = _game.View.Get(id);
            _game.Press(Screen(id == 0 ? OnArrow0 : OnArrow1));
            yield return null;

            Assert.AreEqual(id == 0 ? TapResult.Blocked : TapResult.Released, _game.Release());
            Assert.IsFalse(arrow.IsAiming);
            Assert.AreEqual(TapResult.Ignored, _game.Release(), "one press, one move");
        }

        [UnityTest]
        public IEnumerator SlidingOff_Cancels_AndSlidingBackAimsAgain()
        {
            var arrow = _game.View.Get(1);
            _game.Press(Screen(OnArrow1));
            _game.Drag(Screen(FarAway));
            Assert.IsFalse(arrow.IsAiming);

            _game.Drag(Screen(OnArrow1));
            Assert.IsTrue(arrow.IsAiming);

            _game.Drag(Screen(FarAway));
            Assert.AreEqual(TapResult.Ignored, _game.Release());
            Assert.AreEqual(2, _game.Board.Remaining);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShakyFinger_StaysOnTheSameArrow()
        {
            // Closer to the other arrow, but still next to the one that was pressed.
            _game.Load(TestLevels.Parse(TestLevels.Adjacent));
            yield return null;
            _game.Press(Screen(new Vector2(2, 1.4f)));
            _game.Drag(Screen(new Vector2(1.3f, 1.2f)));
            Assert.IsTrue(_game.View.Get(1).IsAiming);
            Assert.IsFalse(_game.View.Get(0).IsAiming);
            Assert.AreEqual(TapResult.Released, _game.Release());
            Assert.IsFalse(_game.Board.Contains(1));
        }

        [UnityTest]
        public IEnumerator PressOnEmptySpace_OrRestartWhileHolding_DoesNothing()
        {
            _game.Press(Screen(FarAway));
            _game.Drag(Screen(OnArrow1));
            Assert.IsFalse(_game.View.Get(1).IsAiming);
            Assert.AreEqual(TapResult.Ignored, _game.Release());

            _game.Press(Screen(OnArrow1));
            _game.Restart();
            yield return null;
            Assert.AreEqual(TapResult.Ignored, _game.Release());
            Assert.AreEqual(2, _game.Board.Remaining);
        }
    }
}
