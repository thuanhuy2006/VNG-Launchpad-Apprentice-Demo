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
    public class PortalPlayTests
    {
        // Arrow 0 flies right into the entrance at (3,3), out of the exit at (5,1) going up, and hits arrow 1.
        const string Level = "7x7: 0 3 R, 5 5 U | 3 3 L > 5 1 U x1";
        const int Exit = 0, Entrance = 1;

        GameController _game;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _game.Load(TestLevels.Parse(Level));
            yield return null;
        }

        [Test]
        public void Portals_AndTheLineBetweenThem_AreDrawn()
        {
            Assert.AreEqual(2, _game.View.PortalCount);
            Assert.AreEqual(1, _game.View.LinkCount);
            Assert.Greater(_game.View.GetLink(Entrance).ChevronCount, 0);

            var entrance = _game.View.GetPortal(Entrance);
            Assert.AreEqual(1, entrance.UsesShown);
            Assert.AreEqual(new Vector3(3, 3), entrance.transform.localPosition);
            Assert.AreEqual(90f, entrance.transform.Find("Body").localEulerAngles.z, 0.01f, "mouth turned to the left");
            Assert.AreEqual(0f, _game.View.GetPortal(Exit).transform.Find("Body").localEulerAngles.z, 0.01f, "exit opens upwards");
        }

        [Test]
        public void AimingThroughAPortal_BreaksTheRayInTwo()
        {
            _game.Press(_game.View.CellToScreen(new Vector2(1, 3)));

            Assert.IsTrue(_game.View.Get(0).IsAiming);
            Assert.AreEqual(2, _game.View.Get(0).AimPieces);
            _game.Release();
        }

        [UnityTest]
        public IEnumerator BlockedBehindTheExit_KeepsTheUse()
        {
            Assert.AreEqual(TapResult.Blocked, _game.TapCell(new Vector2(1, 3)));
            yield return new WaitForSeconds(1f);

            Assert.AreEqual(1, _game.View.GetPortal(Entrance).UsesShown);
            Assert.AreEqual(0f, _game.View.Get(0).Travel);
        }

        [UnityTest]
        public IEnumerator LeavingThroughAPortal_UsesItUp()
        {
            Assert.AreEqual(TapResult.Released, _game.TapCell(new Vector2(5, 6)));
            Assert.AreEqual(TapResult.Released, _game.TapCell(new Vector2(1, 3)));
            var arrow = _game.View.Get(0);

            Assert.AreEqual(0, _game.View.GetPortal(Entrance).UsesShown);
            Assert.IsTrue(_game.View.GetPortal(Entrance).IsUsedUp);

            int mostPieces = 0;
            for (float t = 0; t < 3f && arrow != null; t += Time.deltaTime)
            {
                mostPieces = Mathf.Max(mostPieces, arrow.BodyPieces);
                yield return null;
            }
            Assert.AreEqual(2, mostPieces, "half in the entrance, half out of the exit");
            Assert.IsNull(_game.View.Get(0));
            // The second piece of body went with the arrow; once a copy of the whole arrow was left behind.
            Assert.IsEmpty(Object.FindObjectsByType<ArrowView>(), "something of an arrow is left on the board");
        }
    }
}
