using System.Collections;
using MazeOut.Core;
using MazeOut.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    public class ArrowTapTests
    {
        // Arrow 0 points right and is blocked by arrow 1, one empty cell away.
        const string Blocked = "size 4 3\ntime 10\narrow 0 0 UR\narrow 3 0 UU\n";
        static readonly Vector2 OnArrow0 = new(0, 0.5f);
        static readonly Vector2 OnArrow1 = new(3, 1);

        GameController _game;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _game.Load(Blocked);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreeArrow_SlidesOut_AndDisappears()
        {
            var arrow = _game.View.Get(1);

            Assert.AreEqual(TapResult.Released, _game.TapCell(OnArrow1));
            yield return new WaitForSeconds(0.1f);

            Assert.Greater(arrow.Travel, 0.5f);
            Assert.AreEqual(arrow.NormalColor, arrow.CurrentColor);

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
            Assert.Less(farthest, 1.5f, "went through the blocker");
            Assert.AreEqual(arrow.NormalColor, arrow.CurrentColor);
            Assert.AreEqual(0f, arrow.Travel);
            Assert.IsFalse(arrow.IsBusy);
            Assert.IsTrue(_game.Board.Contains(0));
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
