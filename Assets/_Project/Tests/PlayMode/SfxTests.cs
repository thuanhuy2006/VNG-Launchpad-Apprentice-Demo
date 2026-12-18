using System.Collections;
using System.Linq;
using MazeOut.Core;
using MazeOut.Game;
using MazeOut.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    public class SfxTests
    {
        // Arrows 0 to 2 are free. Arrow 3 is blocked by arrow 4.
        const string Board = "6x4: 0 0 UU, 1 0 UU, 2 0 UU, 3 0 R, 5 0 UU";
        static readonly Vector2 OnBlocked = new(3.5f, 0);

        GameController _game;
        Sfx _sfx;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _sfx = Object.FindAnyObjectByType<Sfx>();
            _game.Load(TestLevels.Parse(Board));
            yield return null;
        }

        AudioSource[] Playing(AudioClip clip) =>
            _sfx.GetComponents<AudioSource>().Where(s => s.isPlaying && s.clip == clip).ToArray();

        [UnityTest]
        public IEnumerator ComboNotes_Rise_AndRingTogether()
        {
            for (int id = 0; id < 3; id++) Assert.AreEqual(TapResult.Released, _game.TapCell(new Vector2(id, 1)));
            yield return null;

            var pitches = Playing(_sfx.ReleaseClip).Select(s => s.pitch).OrderBy(p => p).ToArray();
            Assert.AreEqual(3, pitches.Length, "a new note cut off the one before");
            Assert.AreEqual(1f, pitches[0], 1e-4f);
            Assert.Greater(pitches[1], pitches[0]);
            Assert.Greater(pitches[2], pitches[1]);
        }

        [UnityTest]
        public IEnumerator BlockedArrow_Knocks_AndTheNextNoteStartsLowAgain()
        {
            _game.TapCell(new Vector2(0, 1));
            _game.TapCell(new Vector2(1, 1));
            Assert.AreEqual(TapResult.Blocked, _game.TapCell(OnBlocked));

            bool knocked = false;
            for (float t = 0; t < 0.5f && !knocked; t += Time.deltaTime)
            {
                yield return null;
                knocked = Playing(_sfx.BlockedClip).Length == 1;
            }
            Assert.IsTrue(knocked, "no sound on impact");

            yield return new WaitForSeconds(1f);
            _game.TapCell(new Vector2(2, 1));
            yield return null;
            Assert.AreEqual(1f, Playing(_sfx.ReleaseClip).Single().pitch, 1e-4f);
        }

        [UnityTest]
        public IEnumerator ClearingTheBoard_PopsFireworks_AndPlaysTheTuneToTheEnd()
        {
            _game.Load(TestLevels.Parse("6x4: 0 0 UU, 5 0 UU"));
            yield return null;
            _game.TapCell(new Vector2(0, 1));
            yield return new WaitForSeconds(1.2f);
            Assert.IsEmpty(Playing(_sfx.WinClip), "played before the board is clear");
            Assert.IsEmpty(Playing(_sfx.FireworkClip));

            _game.TapCell(new Vector2(5, 1));
            yield return Wait.Until(() => Playing(_sfx.FireworkClip).Length > 0, 3f, "silent fireworks");
            yield return Wait.Until(() => Playing(_sfx.WinClip).Length == 1, 3f, "no tune");
            // All rockets have burst by now, each on a voice of its own.
            yield return new WaitForSeconds(_sfx.WinClip.length - 0.4f);
            Assert.AreEqual(1, Playing(_sfx.WinClip).Length, "the fireworks cut off the tune");
        }

        [Test]
        public void Pitch_RisesToTheTop_ThenMovesUpAndDownWithoutRepeatingANote()
        {
            for (int combo = 2; combo <= Sfx.HighestNote; combo++)
                Assert.Greater(Sfx.PitchOf(combo), Sfx.PitchOf(combo - 1));
            float top = Sfx.PitchOf(Sfx.HighestNote);
            for (int combo = Sfx.HighestNote + 1; combo <= 60; combo++)
            {
                Assert.AreNotEqual(Sfx.PitchOf(combo - 1), Sfx.PitchOf(combo), $"x{combo} repeats the note before");
                Assert.That(Sfx.PitchOf(combo), Is.InRange(1.4f, top));
            }
            // Unity clamps the pitch of an AudioSource to 3.
            Assert.LessOrEqual(top, 3f);
        }
    }
}
