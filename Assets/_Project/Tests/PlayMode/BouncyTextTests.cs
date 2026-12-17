using System.Collections;
using System.Collections.Generic;
using MazeOut.Game;
using MazeOut.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    public class BouncyTextTests
    {
        GameController _game;
        GameScreen _screen;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _screen = Object.FindAnyObjectByType<GameScreen>();
            _game.Load(TestLevels.Parse("3x3: 0 0 RR"));
            yield return null;
        }

        static float HeightOf(TMP_Text text, int letter)
        {
            var character = text.textInfo.characterInfo[letter];
            var vertices = text.textInfo.meshInfo[character.materialReferenceIndex].vertices;
            return vertices[character.vertexIndex + 1].y - vertices[character.vertexIndex].y;
        }

        // What TextMeshPro does by itself when the text is switched on or the screen changes size.
        static void Redraw(TMP_Text text)
        {
            text.havePropertiesChanged = true;
            text.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }

        [UnityTest]
        public IEnumerator ClearedMessage_PopsUpLetterByLetter_InManyColours()
        {
            _game.TapCell(new Vector2(1, 0));
            yield return Wait.Until(() => _screen.IsClearedShown, 3f, "no message");
            var text = _screen.transform.Find("Cleared").GetComponent<TMP_Text>();
            int last = text.textInfo.characterCount - 1;
            Assert.AreEqual(0f, HeightOf(text, last), 0.01f, "the last letter did not wait for its turn");

            Redraw(text);
            Assert.AreEqual(0f, HeightOf(text, last), 0.01f, "a redraw shows the plain text");

            yield return new WaitForSeconds(1.5f);
            Redraw(text);
            var colors = new HashSet<Color32>();
            for (int i = 0; i <= last; i++)
            {
                Assert.Greater(HeightOf(text, i), 10f, $"letter {i} is missing");
                var character = text.textInfo.characterInfo[i];
                colors.Add(text.textInfo.meshInfo[character.materialReferenceIndex].colors32[character.vertexIndex]);
            }
            Assert.GreaterOrEqual(colors.Count, 5);
        }
    }
}
