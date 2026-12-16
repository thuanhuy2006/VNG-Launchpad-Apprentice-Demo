using System;

namespace MazeOut.Core
{
    /// <summary>
    /// One level file, field for field. Names match the JSON keys, see CLAUDE.md.
    /// </summary>
    [Serializable]
    public sealed class LevelData
    {
        public int width;
        public int height;
        public int timeSeconds;
        /// <summary>Extra rules this level uses, from <see cref="Mechanics.Known"/>. Empty means none.</summary>
        public string[] mechanics = Array.Empty<string>();
        /// <summary>Rows from top to bottom, '#' for a cell and '.' for a gap. Empty means the whole board.</summary>
        public string[] shape = Array.Empty<string>();
        public ArrowData[] arrows = Array.Empty<ArrowData>();
        /// <summary>How the generator made this level. The game ignores it.</summary>
        public LevelRecipe recipe;
    }

    [Serializable]
    public sealed class ArrowData
    {
        /// <summary>Tail cell; (0,0) is the bottom-left corner.</summary>
        public int x;
        public int y;
        /// <summary>Steps from tail to head: U D L R, or diagonally Q E Z C. The last one is the heading.</summary>
        public string moves;
    }
}
