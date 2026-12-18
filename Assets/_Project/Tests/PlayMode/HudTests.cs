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
    public class HudTests
    {
        // Arrow 0 runs into arrow 1 on its way out.
        const string Blocked = "4x3: 0 0 UR, 3 0 UU";
        const string Open = "3x3: 0 0 RR";

        GameController _game;
        GameScreen _screen;
        HudView _hud;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _screen = Object.FindAnyObjectByType<GameScreen>();
            _hud = Object.FindAnyObjectByType<HudView>();
            Assert.IsNotNull(_hud, "Main.unity has no HUD: run MazeOut > Build HUD.");
            Assert.IsNotNull(_screen.LostMessage, "the GameScreen has no lost message: run MazeOut > Build HUD.");
            yield return null;
        }

        static Level Timed(string board, int seconds)
        {
            var data = TestLevels.Data(board);
            data.timeSeconds = seconds;
            return LevelFactory.Create(data);
        }

        Vector2 OnArrow(int id)
        {
            var head = _game.Board.Level.Arrows[id].Head;
            return new Vector2(head.X, head.Y);
        }

        [Test]
        public void Clock_ShowsMinutesAndSeconds()
        {
            Assert.AreEqual("3:00", HudView.Clock(180));
            Assert.AreEqual("1:05", HudView.Clock(65));
            Assert.AreEqual("0:09", HudView.Clock(9));
            Assert.AreEqual("0:00", HudView.Clock(-2));
        }

        [UnityTest]
        public IEnumerator NewBoard_ShowsItsTime_AndThreeHearts()
        {
            _game.Load(Timed(Open, 90));
            yield return null;
            yield return null;

            Assert.AreEqual("1:30", _hud.TimeText);
            Assert.AreEqual(Round.StartingLives, _hud.HeartsShown);
        }

        [UnityTest]
        public IEnumerator EveryBlockedArrow_CostsAHeart_AndTheLastOneEndsTheTry()
        {
            _game.Load(TestLevels.Parse(Blocked));
            yield return null;

            for (int lives = Round.StartingLives - 1; lives >= 0; lives--)
            {
                Assert.AreEqual(TapResult.Blocked, _game.TapCell(OnArrow(0)));
                yield return null;
                Assert.AreEqual(lives, _game.Round.Lives);
                Assert.AreEqual(lives, _hud.HeartsShown);
                yield return Wait.Until(() => !_game.View.Get(0).IsBusy, 3f, "the arrow never came back");
            }

            Assert.AreEqual(RoundState.OutOfLives, _game.Round.State);
            Assert.AreEqual(TapResult.Ignored, _game.TapCell(OnArrow(1)), "a tap counted after the try was lost");
            yield return Wait.Until(() => _screen.IsLostShown, 3f, "no message");
            Assert.AreEqual("Out of Lives!", _screen.LostMessage.text);
            Assert.IsFalse(_screen.IsClearedShown);
            yield return Wait.Until(() => _screen.RestartButton.gameObject.activeInHierarchy, 3f, "no restart button");

            _screen.RestartButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(_game.IsPlaying);
            Assert.AreEqual(Round.StartingLives, _hud.HeartsShown);
            Assert.IsFalse(_screen.IsLostShown);
            Assert.IsFalse(_screen.RestartButton.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator RunningOutOfTime_EndsTheTry()
        {
            _game.Load(Timed(Open, 1));
            yield return Wait.Until(() => !_game.IsPlaying, 3f, "the clock never ran out");

            Assert.AreEqual(RoundState.OutOfTime, _game.Round.State);
            yield return null;
            Assert.AreEqual("0:00", _hud.TimeText);
            Assert.AreEqual(TapResult.Ignored, _game.TapCell(OnArrow(0)), "a tap counted after the time ran out");
            yield return Wait.Until(() => _screen.IsLostShown, 3f, "no message");
            Assert.AreEqual("Time's Up!", _screen.LostMessage.text);
        }

        [UnityTest]
        public IEnumerator ClearingTheBoard_StopsTheClock()
        {
            _game.Load(Timed(Open, 5));
            yield return null;
            Assert.AreEqual(TapResult.Released, _game.TapCell(OnArrow(0)));
            float left = _game.Round.TimeLeft;
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(RoundState.Won, _game.Round.State);
            Assert.AreEqual(left, _game.Round.TimeLeft);
        }

        [UnityTest]
        public IEnumerator Clock_BlinksNearTheEnd_AndNotBefore()
        {
            _game.Load(Timed(Open, 60));
            yield return null;
            float lowest = 1f;
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                yield return null;
                lowest = Mathf.Min(lowest, _hud.TimeAlpha);
            }
            Assert.AreEqual(1f, lowest, "blinks with a minute left");

            _game.Round.Tick(52f);
            float highest = 0f;
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                yield return null;
                lowest = Mathf.Min(lowest, _hud.TimeAlpha);
                highest = Mathf.Max(highest, _hud.TimeAlpha);
            }
            Assert.Less(lowest, 0.5f, "never fades");
            Assert.Greater(highest, 0.9f, "never comes back");
        }

        [UnityTest]
        public IEnumerator LevelFile_ShowsItsNumber_AndATestBoardDoesNot()
        {
            _game.PlayLevel(2);
            yield return null;
            Assert.AreEqual("Level 2", _hud.LevelText);
            Assert.IsTrue(_hud.HomeButton.gameObject.activeSelf);

            _game.Load(TestLevels.Parse(Open));
            yield return null;
            Assert.AreEqual("", _hud.LevelText);
            Assert.IsFalse(_hud.HomeButton.gameObject.activeSelf, "home from a board that is not a level");
        }

        [UnityTest]
        public IEnumerator LostMessages_FitOnTheScreen()
        {
            var lost = _screen.LostMessage;
            // The canvas is 1080 wide; leave the same 40 at each side as the clock and the hearts.
            float room = ((RectTransform)lost.canvas.rootCanvas.transform).rect.width - 80f;
            foreach (string words in new[] { "Out of Lives!", "Time's Up!" })
            {
                lost.gameObject.SetActive(true);
                lost.text = words;
                lost.ForceMeshUpdate();
                yield return null;
                Assert.LessOrEqual(lost.textBounds.size.x, room, words);
            }
            lost.gameObject.SetActive(false);
        }
    }
}
