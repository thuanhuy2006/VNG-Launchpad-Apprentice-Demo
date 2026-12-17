using System.Collections;
using MazeOut.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MazeOut.PlayTests
{
    /// <summary>A font that adds letters while the game runs also rewrites its own file, and letters got lost that way.</summary>
    public class GameTextTests
    {
        [UnityTest]
        public IEnumerator EveryText_UsesAFontWithAllLettersBakedIn()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
            Assert.IsNotEmpty(texts);
            foreach (var text in texts)
            {
                Assert.AreEqual(AtlasPopulationMode.Static, text.font.atlasPopulationMode, text.name);
                Assert.AreEqual(text.font.atlasTexture, text.fontSharedMaterial.GetTexture("_MainTex"), $"{text.name} draws from another font");
                for (char letter = '!'; letter <= '~'; letter++)
                {
                    Assert.IsTrue(text.font.characterLookupTable.TryGetValue(letter, out var character), $"{text.name} has no {letter}");
                    Assert.Greater(character.glyph.glyphRect.width, 0, $"{letter} is empty in {text.name}");
                }
            }
        }
    }
}
