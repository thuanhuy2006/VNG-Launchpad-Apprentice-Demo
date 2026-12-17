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
    public class GridDotsTests
    {
        GameController _game;
        GridDots _dots;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            Progress.Clear();
            yield return SceneManager.LoadSceneAsync("Main");
            _game = Object.FindAnyObjectByType<GameController>();
            _dots = Object.FindAnyObjectByType<GridDots>();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryCell_HasOneDot_AlsoAfterLoadingAnotherBoard()
        {
            AssertOneDotPerCell(_game.Board.Level.Width, _game.Board.Level.Height);

            _game.Load(TestLevels.Parse("4x3: 0 0 UR, 3 0 UU"));
            yield return null;

            AssertOneDotPerCell(4, 3);
        }

        [UnityTest]
        public IEnumerator GapsInTheShape_HaveNoDots()
        {
            var data = TestLevels.Data("3x2: 0 0 RR");
            data.shape = new[] { "#..", "###" };
            _game.Load(LevelFactory.Create(data));
            yield return null;

            var cells = _dots.GetComponent<MeshFilter>().sharedMesh.vertices
                .Select(v => new Vector2Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y))).Distinct();
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1) }, cells);
        }

        [UnityTest]
        public IEnumerator Dots_AreHiddenUnderTheArrows()
        {
            var dots = _dots.GetComponent<Renderer>();
            var body = _game.View.Get(0).GetComponent<LineRenderer>();

            Assert.Less(dots.sortingOrder, body.sortingOrder);
            Assert.Less(_dots.Size, body.startWidth);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Dots_AppearOnScreen_InTheirChosenColour()
        {
            _game.Load(TestLevels.Parse("4x3: 0 0 UR, 3 0 UU"));
            yield return null;
            var camera = Camera.main;
            var target = new RenderTexture(camera.pixelWidth, camera.pixelHeight, 24);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var at = _game.View.CellToScreen(new Vector2(1, 0));

            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixel.ReadPixels(new Rect((int)at.x, (int)at.y, 1, 1), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;

            var seen = pixel.GetPixel(0, 0);
            Assert.That(seen.r, Is.EqualTo(_dots.Color.r).Within(0.02f));
            Assert.That(seen.g, Is.EqualTo(_dots.Color.g).Within(0.02f));
            Assert.That(seen.b, Is.EqualTo(_dots.Color.b).Within(0.02f));
            Object.Destroy(target);
            Object.Destroy(pixel);
        }

        void AssertOneDotPerCell(int width, int height)
        {
            // Dots share the board's space, where one unit is one cell.
            Assert.AreEqual(_game.View.transform.position, _dots.transform.position);
            var perCell = _dots.GetComponent<MeshFilter>().sharedMesh.vertices
                .GroupBy(v => new Vector2Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y)))
                .ToDictionary(g => g.Key, g => g.Count());

            Assert.AreEqual(width * height, perCell.Count);
            Assert.AreEqual(1, perCell.Values.Distinct().Count(), "some cell has more than one dot");
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    Assert.IsTrue(perCell.ContainsKey(new Vector2Int(x, y)), $"no dot at {x},{y}");
        }
    }
}
