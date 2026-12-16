using System;
using System.Collections.Generic;
using System.Linq;
using MazeOut.Core;

namespace MazeOut.Editor
{
    /// <summary>Edits the hand-made part of a recipe: the shape of the board and the arrows drawn on it.</summary>
    public sealed class BoardSketch
    {
        readonly List<Cell> _pending = new();

        public LevelRecipe Recipe { get; set; }
        /// <summary>The arrow being drawn, tail first. Empty when there is none.</summary>
        public IReadOnlyList<Cell> Pending => _pending;

        public BoardSketch(LevelRecipe recipe) => Recipe = recipe;

        /// <summary>Also changes the board size. Drawn arrows that no longer fit are removed.</summary>
        public void SetShape(BoardShape shape)
        {
            Recipe.width = shape.Width;
            Recipe.height = shape.Height;
            Recipe.shape = shape.ToRows();
            Recipe.drawn = Recipe.drawn.Where(arrow => CellsOf(arrow).All(shape.Contains)).ToArray();
        }

        public void SetCell(Cell cell, bool present)
        {
            var shape = Recipe.Board;
            if (cell.X < 0 || cell.Y < 0 || cell.X >= shape.Width || cell.Y >= shape.Height || shape.Contains(cell) == present) return;
            SetShape(shape.With(cell, present));
        }

        public void StartArrow(Cell tail)
        {
            _pending.Clear();
            if (IsFree(tail)) _pending.Add(tail);
        }

        /// <summary>Extends the arrow towards a cell, or shortens it when the cell is already part of it.</summary>
        public void DragTo(Cell cell)
        {
            if (_pending.Count == 0) return;
            int at = _pending.IndexOf(cell);
            if (at >= 0)
            {
                _pending.RemoveRange(at + 1, _pending.Count - at - 1);
                return;
            }
            // A fast mouse skips cells, so walk there step by step.
            while (!_pending[_pending.Count - 1].Equals(cell))
            {
                var head = _pending[_pending.Count - 1];
                int x = cell.X - head.X, y = cell.Y - head.Y;
                if (Math.Abs(x) > Math.Abs(y)) y = 0;
                else if (Math.Abs(y) > Math.Abs(x)) x = 0;
                var next = new Cell(head.X + Math.Sign(x), head.Y + Math.Sign(y));
                if (!IsFree(next) || _pending.Contains(next)) return;
                _pending.Add(next);
            }
        }

        /// <summary>Adds the arrow to the recipe. Returns what is wrong with it, or null.</summary>
        public string FinishArrow()
        {
            if (_pending.Count == 0) return null;
            var arrow = new ArrowData { x = _pending[0].X, y = _pending[0].Y, moves = Moves(_pending) };
            _pending.Clear();
            if (arrow.moves.Length == 0) return "Drag across at least two cells to draw an arrow.";

            var before = Recipe.drawn;
            Recipe.drawn = before.Append(arrow).ToArray();
            try
            {
                Recipe.CheckDrawn();
                return null;
            }
            catch (Exception error) when (error is ArgumentException or FormatException)
            {
                Recipe.drawn = before;
                return "This arrow cannot go there: " + error.Message;
            }
        }

        public bool RemoveArrowAt(Cell cell)
        {
            int count = Recipe.drawn.Length;
            Recipe.drawn = Recipe.drawn.Where(arrow => !CellsOf(arrow).Contains(cell)).ToArray();
            return Recipe.drawn.Length < count;
        }

        public static List<Cell> CellsOf(ArrowData arrow)
        {
            var cells = new List<Cell> { new(arrow.x, arrow.y) };
            foreach (char move in arrow.moves)
                if (DirectionExtensions.TryParse(move, out var direction)) cells.Add(cells[cells.Count - 1].Step(direction));
            return cells;
        }

        bool IsFree(Cell cell) => Recipe.CellsLeft().Contains(cell);

        static string Moves(IReadOnlyList<Cell> cells)
        {
            string moves = "";
            for (int i = 1; i < cells.Count; i++)
                for (var direction = Direction.Up; direction <= Direction.DownRight; direction++)
                    if (cells[i - 1].Step(direction).Equals(cells[i])) moves += direction.ToLetter();
            return moves;
        }
    }
}
