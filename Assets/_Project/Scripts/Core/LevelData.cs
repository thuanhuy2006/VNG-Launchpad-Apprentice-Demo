using System;
using System.Collections.Generic;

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
        /// <summary>Exits, each with the entrances that lead to it. Needs <see cref="Mechanics.Portals"/>.</summary>
        public PortalData[] portals = Array.Empty<PortalData>();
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

        /// <summary>Tail first and head last.</summary>
        public List<Cell> Cells()
        {
            var cells = new List<Cell>(moves.Length + 1) { new(x, y) };
            foreach (char move in moves)
                if (DirectionExtensions.TryParse(move, out var direction)) cells.Add(cells[cells.Count - 1].Step(direction));
            return cells;
        }

        public static ArrowData From(IReadOnlyList<Cell> cells)
        {
            var letters = new char[cells.Count - 1];
            for (int i = 0; i < letters.Length; i++)
                for (var direction = Direction.Up; direction <= Direction.DownRight; direction++)
                    if (cells[i].Step(direction).Equals(cells[i + 1])) letters[i] = direction.ToLetter();
            return new ArrowData { x = cells[0].X, y = cells[0].Y, moves = new string(letters) };
        }
    }

    /// <summary>A portal exit and every entrance that leads to it.</summary>
    [Serializable]
    public sealed class PortalData
    {
        public int x;
        public int y;
        /// <summary>The side that is open, as a direction letter. Arrows leave this way. Straight only: U D L R.</summary>
        public string mouth;
        public EntranceData[] entrances = Array.Empty<EntranceData>();
    }

    [Serializable]
    public sealed class EntranceData
    {
        public int x;
        public int y;
        /// <summary>The side that is open: U D L R, or Q E Z C for diagonal arrows. Arrows come in from this side.</summary>
        public string mouth;
        /// <summary>How many arrows can go through, at least 1.</summary>
        public int uses = 1;
    }
}
