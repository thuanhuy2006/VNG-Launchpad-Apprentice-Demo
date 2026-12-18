using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>
    /// Which cells of the grid belong to the board. Arrows live only on these cells, but fly
    /// across the others. Written as rows from top to bottom: '#' is a cell, '.' is a gap.
    /// </summary>
    public sealed class BoardShape
    {
        const char CellLetter = '#', GapLetter = '.';

        readonly bool[,] _cells;

        public int Width { get; }
        public int Height { get; }
        public int Count { get; }
        public bool IsFull => Count == Width * Height;

        BoardShape(int width, int height, Func<Cell, bool> contains)
        {
            Width = width;
            Height = height;
            _cells = new bool[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    if (_cells[x, y] = contains(new Cell(x, y))) Count++;
        }

        public static BoardShape Where(int width, int height, Func<Cell, bool> contains) => new(width, height, contains);

        public static BoardShape Full(int width, int height) => Where(width, height, _ => true);

        /// <summary>No rows mean the whole board.</summary>
        public static BoardShape Parse(string[] rows, int width, int height)
        {
            if (rows == null || rows.Length == 0) return Full(width, height);
            if (rows.Length != height) throw new FormatException($"'shape' has {rows.Length} rows, expected {height} rows");
            foreach (string row in rows)
            {
                if (row.Length != width) throw new FormatException($"'shape' row \"{row}\" must have {width} letters");
                foreach (char letter in row)
                    if (letter != CellLetter && letter != GapLetter) throw new FormatException($"'shape' has an unknown letter '{letter}', expected # or .");
            }
            return Where(width, height, cell => rows[height - 1 - cell.Y][cell.X] == CellLetter);
        }

        /// <summary>The opposite of <see cref="Parse"/>. Empty for the whole board.</summary>
        public string[] ToRows()
        {
            if (IsFull) return Array.Empty<string>();
            var rows = new string[Height];
            for (int row = 0; row < Height; row++)
            {
                var letters = new char[Width];
                for (int x = 0; x < Width; x++) letters[x] = _cells[x, Height - 1 - row] ? CellLetter : GapLetter;
                rows[row] = new string(letters);
            }
            return rows;
        }

        public bool Contains(Cell cell) =>
            cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height && _cells[cell.X, cell.Y];

        public IEnumerable<Cell> Cells()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (_cells[x, y]) yield return new Cell(x, y);
        }

        public BoardShape With(Cell cell, bool present) =>
            Where(Width, Height, other => other.Equals(cell) ? present : Contains(other));

        /// <summary>Cells keep their coordinates and new ones are gaps. The whole board stays whole.</summary>
        public BoardShape Resized(int width, int height) =>
            IsFull ? Full(width, height) : Where(width, height, Contains);

        /// <summary>Groups of cells that one arrow could walk through.</summary>
        public List<List<Cell>> Islands(bool diagonals)
        {
            var last = diagonals ? Direction.DownRight : Direction.Right;
            var islands = new List<List<Cell>>();
            var seen = new HashSet<Cell>();
            foreach (var start in Cells())
            {
                if (!seen.Add(start)) continue;
                var island = new List<Cell> { start };
                for (int i = 0; i < island.Count; i++)
                    for (var direction = Direction.Up; direction <= last; direction++)
                    {
                        var next = island[i].Step(direction);
                        if (Contains(next) && seen.Add(next)) island.Add(next);
                    }
                islands.Add(island);
            }
            return islands;
        }
    }
}
