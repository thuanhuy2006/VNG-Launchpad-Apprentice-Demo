using System.Collections;
using MazeOut.Game;
using MazeOut.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    public class FireworksTests
    {
        GameController _game;
        GameScreen _screen;
        Fireworks _fireworks;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _screen = Object.FindAnyObjectByType<GameScreen>();
            _fireworks = Object.FindAnyObjectByType<Fireworks>();
            _game.Load(TestLevels.Parse("6x4: 0 0 UU, 5 0 UU"));
            yield return null;
        }

        bool IsFlying => _fireworks.GetComponentInChildren<LineRenderer>() != null;

        bool HasBurst => _fireworks.GetComponentInChildren<Burst>() != null;

        void Tap(int x) => _game.TapCell(new Vector2(x, 1));

        [UnityTest]
        public IEnumerator Rockets_FlyOnlyOnceTheBoardIsClear()
        {
            Tap(0);
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(IsFlying);

            Tap(5);
            yield return Wait.Until(() => IsFlying, 1f, "no rocket");
            Assert.IsFalse(_screen.IsClearedShown, "the message came before the fireworks");
            yield return Wait.Until(() => HasBurst, 2f, "no rocket burst");
            yield return Wait.Until(() => _screen.IsClearedShown, 2f, "no message");
        }

        [UnityTest]
        public IEnumerator Show_CleansUpAfterItself()
        {
            Tap(0);
            Tap(5);
            yield return Wait.Until(() => HasBurst, 3f, "no rocket burst");
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(0, _fireworks.transform.childCount);
        }

        [UnityTest]
        public IEnumerator Restart_StopsTheShow_AndTheMessageStaysAway()
        {
            Tap(0);
            Tap(5);
            yield return Wait.Until(() => HasBurst, 3f, "no rocket burst");

            _game.Restart();
            yield return null;
            Assert.AreEqual(0, _fireworks.transform.childCount);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, _fireworks.transform.childCount);
            Assert.IsFalse(_screen.IsClearedShown);
        }
    }
}
