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
    public class DiagonalArrowTests
    {
        // Arrow 0 points up-right and its way out cuts across the body of arrow 1.
        const string Crossed = "4x4: 0 0 E, 1 2 C";

        GameController _game;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _game.Load(TestLevels.Parse(Crossed));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BlockedByACrossingBody_StopsBeforeIt()
        {
            var arrow = _game.View.Get(0);
            float farthest = 0f;

            Assert.AreEqual(TapResult.Blocked, _game.TapCell(new Vector2(0.5f, 0.5f)));
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                farthest = Mathf.Max(farthest, arrow.Travel);
            }

            Assert.Greater(farthest, 0.2f, "never moved");
            Assert.Less(farthest, 0.7071f, "went through the crossing body");
            Assert.AreEqual(0f, arrow.Travel);
        }

        [UnityTest]
        public IEnumerator FreeDiagonalArrow_FliesAlongItsLine_AndDisappears()
        {
            var head = _game.View.Get(1).transform.Find("Head").GetComponent<LineRenderer>();

            Assert.AreEqual(TapResult.Released, _game.TapCell(new Vector2(1.5f, 1.5f)));
            yield return new WaitForSeconds(0.2f);

            Vector2 tip = head.GetPosition(1);
            Assert.Greater(tip.x, 2.5f);
            Assert.AreEqual(3f, tip.x + tip.y, 0.001f, "left the diagonal");

            yield return new WaitForSeconds(2f);
            Assert.IsNull(_game.View.Get(1));
        }

        [UnityTest]
        public IEnumerator DistanceOffScreen_CarriesEveryHeadingPastTheEdge()
        {
            foreach (var (moves, x, y) in new[] { ("U", 0, 1), ("D", 0, -1), ("L", -1, 0), ("R", 1, 0), ("Q", -1, 1), ("E", 1, 1), ("Z", -1, -1), ("C", 1, -1) })
            {
                _game.Load(TestLevels.Parse($"3x3: 1 1 {moves}"));
                var arrow = _game.Board.Level.Arrows[0];
                var way = new Vector2(x, y).normalized;
                var start = new Vector2(arrow.Head.X, arrow.Head.Y);
                float distance = _game.View.DistanceOffScreen(arrow);

                Assert.IsFalse(OnScreen(start + way * distance), $"{moves} stops on screen");
                Assert.IsTrue(OnScreen(start + way * (distance - 1.05f)), $"{moves} travels too far");
            }
            yield return null;
        }

        bool OnScreen(Vector2 cell)
        {
            var at = _game.View.CellToScreen(cell);
            return at.x >= 0 && at.y >= 0 && at.x <= Camera.main.pixelWidth && at.y <= Camera.main.pixelHeight;
        }
    }
}
