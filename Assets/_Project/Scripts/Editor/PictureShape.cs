using System;
using System.Linq;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Editor
{
    /// <summary>Turns the silhouette in a picture into a board shape.</summary>
    public static class PictureShape
    {
        const int SamplesPerSide = 6;
        const float ColorDifference = 0.25f;

        /// <summary>
        /// The picture is what is not transparent, or, without transparency, what differs from the
        /// colour in the bottom-left corner. Empty borders are cut off and the proportions are kept.
        /// </summary>
        public static BoardShape Read(Texture2D picture, int width)
        {
            var pixels = picture.GetPixels();
            bool transparent = pixels.Any(pixel => pixel.a < 0.5f);
            var background = pixels[0];
            bool IsInside(int x, int y)
            {
                var pixel = pixels[y * picture.width + x];
                if (transparent) return pixel.a >= 0.5f;
                return Mathf.Max(Mathf.Abs(pixel.r - background.r), Mathf.Abs(pixel.g - background.g), Mathf.Abs(pixel.b - background.b)) > ColorDifference;
            }

            int left = picture.width, right = -1, bottom = picture.height, top = -1;
            for (int y = 0; y < picture.height; y++)
                for (int x = 0; x < picture.width; x++)
                {
                    if (!IsInside(x, y)) continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    bottom = Math.Min(bottom, y);
                    top = Math.Max(top, y);
                }
            if (right < 0) throw new ArgumentException("the picture has only one colour, so it has no shape to read");

            float wide = right - left + 1, tall = top - bottom + 1;
            int height = Mathf.RoundToInt(width * tall / wide);
            if (height > LevelRecipe.MaxHeight)
            {
                height = LevelRecipe.MaxHeight;
                width = Mathf.Max(LevelRecipe.MinSize, Mathf.RoundToInt(height * wide / tall));
            }
            height = Mathf.Max(LevelRecipe.MinSize, height);

            // A cell belongs to the board when at least half of it is covered.
            var shape = BoardShape.Where(width, height, cell =>
            {
                int covered = 0;
                for (int i = 0; i < SamplesPerSide; i++)
                    for (int j = 0; j < SamplesPerSide; j++)
                        if (IsInside(left + (int)((cell.X + (i + 0.5f) / SamplesPerSide) * wide / width),
                                     bottom + (int)((cell.Y + (j + 0.5f) / SamplesPerSide) * tall / height))) covered++;
                return covered * 2 >= SamplesPerSide * SamplesPerSide;
            });
            // No arrow fits on a single cell.
            foreach (var island in shape.Islands(false))
                if (island.Count == 1) shape = shape.With(island[0], false);
            return shape;
        }
    }
}
