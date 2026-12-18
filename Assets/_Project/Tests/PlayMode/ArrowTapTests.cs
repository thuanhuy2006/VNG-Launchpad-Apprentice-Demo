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
    public class ArrowTapTests
    {
        // Arrow 0 points right and is blocked by arrow 1, one empty cell away.
        const string Blocked = "4x3: 0 0 UR, 3 0 UU";
        static readonly Vector2 OnArrow0 = new(0, 0.5f);
        static readonly Vector2 OnArrow1 = new(3, 1);

        GameController _game;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _game.Load(TestLevels.Parse(Blocked));
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreeArrow_SlidesOut_AndDisappears()
        {
            var arrow = _game.View.Get(1);

            Assert.AreEqual(TapResult.Released, _game.TapCell(OnArrow1));
            yield return new WaitForSeconds(0.2f);

            Assert.Greater(arrow.Travel, 0.5f);
            Assert.AreEqual(arrow.SuccessColor, arrow.CurrentColor);

            yield return new WaitForSeconds(2f);
            Assert.IsNull(_game.View.Get(1));
        }

        [UnityTest]
        public IEnumerator BlockedArrow_FlashesRed_ThenReturnsToNormal()
        {
            var arrow = _game.View.Get(0);
            float redness = 0f, farthest = 0f;

            Assert.AreEqual(TapResult.Blocked, _game.TapCell(OnArrow0));
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                redness = Mathf.Max(redness, Mathf.InverseLerp(arrow.NormalColor.r, arrow.BlockedColor.r, arrow.CurrentColor.r));
                farthest = Mathf.Max(farthest, arrow.Travel);
            }

            Assert.Greater(redness, 0.8f, "never turned red");
            Assert.Less(farthest, 2f, "went through the blocker");
            Assert.AreEqual(arrow.NormalColor, arrow.CurrentColor);
            Assert.AreEqual(0f, arrow.Travel);
            Assert.IsFalse(arrow.IsBusy);
            Assert.IsTrue(_game.Board.Contains(0));
        }

        [UnityTest]
        public IEnumerator FreeArrow_CelebratesWithABurst_ThatCleansItselfUp()
        {
            var success = _game.View.Get(1).SuccessColor;

            _game.TapCell(OnArrow1);
            yield return new WaitForSeconds(0.15f);

            var burst = Object.FindAnyObjectByType<Burst>();
            Assert.IsNotNull(burst);
            Assert.AreEqual(success, burst.Color);

            yield return new WaitForSeconds(1.5f);
            Assert.IsNull(Object.FindAnyObjectByType<Burst>());
        }

        [UnityTest]
        public IEnumerator BlockedArrow_HitsTheBlocker_WhichFlinchesAndSettles()
        {
            var arrow = _game.View.Get(0);
            var blocker = _game.View.Get(1);
            var cameraAtRest = Camera.main.transform.position;
            float flinch = 0f;
            Burst burst = null;

            _game.TapCell(OnArrow0);
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                flinch = Mathf.Max(flinch, blocker.transform.localPosition.magnitude);
                if (burst == null) burst = Object.FindAnyObjectByType<Burst>();
                if (burst != null) Assert.AreEqual(arrow.BlockedColor, burst.Color);
            }

            Assert.Greater(flinch, 0.03f, "the blocker never moved");
            Assert.AreEqual(Vector3.zero, blocker.transform.localPosition);
            Assert.AreEqual(blocker.NormalColor, blocker.CurrentColor);
            Assert.AreEqual(Vector3.zero, arrow.transform.localPosition);
            Assert.AreEqual(cameraAtRest, Camera.main.transform.position);
        }

        [UnityTest]
        public IEnumerator Blocker_CanLeave_WhileItIsFlinching()
        {
            var blocker = _game.View.Get(1);
            _game.TapCell(OnArrow0);
            for (float t = 0; t < 1f && blocker.transform.localPosition == Vector3.zero; t += Time.deltaTime) yield return null;
            Assert.AreNotEqual(Vector3.zero, blocker.transform.localPosition);

            Assert.AreEqual(TapResult.Released, _game.TapCell(OnArrow1));
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(blocker.SuccessColor, blocker.CurrentColor);
            Assert.AreEqual(Vector3.zero, blocker.transform.localPosition);

            yield return new WaitForSeconds(2f);
            Assert.IsNull(_game.View.Get(1));
        }

        [UnityTest]
        public IEnumerator ArrowBehind_CanLeave_WhileTheFirstIsStillMoving()
        {
            Assert.AreEqual(TapResult.Released, _game.TapCell(OnArrow1));
            Assert.AreEqual(TapResult.Released, _game.TapCell(OnArrow0));
            Assert.AreEqual(0, _game.Board.Remaining);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TapWhileFlashing_IsIgnored()
        {
            Assert.AreEqual(TapResult.Blocked, _game.TapCell(OnArrow0));
            yield return null;
            Assert.AreEqual(TapResult.Ignored, _game.TapCell(OnArrow0));
        }

        [UnityTest]
        public IEnumerator TapOnEmptySpace_DoesNothing()
        {
            Assert.AreEqual(TapResult.Ignored, _game.TapCell(new Vector2(1.5f, 0)));
            Assert.AreEqual(2, _game.Board.Remaining);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ScreenPosition_MapsBackToTheSameCell()
        {
            var cell = _game.View.ScreenToCell(_game.View.CellToScreen(new Vector2(3, 2)));
            Assert.That(Vector2.Distance(cell, new Vector2(3, 2)), Is.LessThan(0.01f));
            yield return null;
        }
    }
}
