using System;
using System.Linq;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Every level file in Resources/Levels, in name order. Adding a file adds a level.</summary>
    public static class LevelCatalog
    {
        public const string Folder = "Levels";

        public static int Count => Files().Length;

        /// <param name="number">Counted from 1.</param>
        public static Level Load(int number)
        {
            var files = Files();
            if (number < 1 || number > files.Length)
                throw new ArgumentOutOfRangeException(nameof(number), $"There is no level {number}, only {files.Length} files in Resources/{Folder}");

            var file = files[number - 1];
            try
            {
                return LevelFactory.Create(LevelJson.Read(file.text));
            }
            catch (FormatException error)
            {
                throw new FormatException($"{file.name}: {error.Message}");
            }
        }

        static TextAsset[] Files() =>
            Resources.LoadAll<TextAsset>(Folder).OrderBy(file => file.name, StringComparer.Ordinal).ToArray();
    }
}
