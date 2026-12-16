using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>Checks a level file's data and turns it into a playable level.</summary>
    public static class LevelFactory
    {
        public static Level Create(LevelData data)
        {
            if (data.width < 1 || data.height < 1) throw new FormatException("'width' and 'height' must be greater than zero");
            if (data.timeSeconds < 1) throw new FormatException("'timeSeconds' must be greater than zero");
            if (data.arrows == null || data.arrows.Length == 0) throw new FormatException("'arrows' is missing or empty");
            foreach (string mechanic in data.mechanics ?? Array.Empty<string>()) CheckMechanic(mechanic);

            var shape = BoardShape.Parse(data.shape, data.width, data.height);
            var arrows = new List<Arrow>();
            var taken = new HashSet<Cell>();
            var crossed = new HashSet<Cell>();
            foreach (var arrow in data.arrows)
                arrows.Add(CreateArrow(arrows.Count, arrow, shape, taken, crossed));
            return new Level(data.width, data.height, data.timeSeconds, arrows, shape);
        }

        public static void CheckMechanic(string mechanic)
        {
            foreach (string known in Mechanics.Known)
                if (known == mechanic) return;
            throw new FormatException($"unknown mechanic '{mechanic}'");
        }

        static Arrow CreateArrow(int id, ArrowData data, BoardShape shape, HashSet<Cell> taken, HashSet<Cell> crossed)
        {
            FormatException Error(string message) => new($"arrow {id + 1} (x {data.x}, y {data.y}): {message}");

            bool Inside(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < shape.Width && c.Y < shape.Height;

            void Claim(Cell c)
            {
                if (!shape.Contains(c)) throw Error($"leaves the board at {c}");
                if (!taken.Add(c)) throw Error($"cell {c} is already occupied");
            }

            if (string.IsNullOrEmpty(data.moves)) throw Error("'moves' is missing or empty");

            var cell = new Cell(data.x, data.y);
            var heading = Direction.Up;
            var cells = new List<Cell> { cell };
            var ownSquares = new HashSet<Cell>();
            Claim(cell);
            foreach (char move in data.moves)
            {
                if (!DirectionExtensions.TryParse(move, out heading))
                    throw Error($"unknown move '{move}', expected U, D, L, R or a diagonal Q, E, Z, C");
                var next = cell.Step(heading);
                Claim(next);
                if (heading.IsDiagonal())
                {
                    var square = Cell.SquareBetween(cell, next);
                    if (!crossed.Add(square)) throw Error($"diagonal from {cell} to {next} crosses an arrow");
                    ownSquares.Add(square);
                }
                cell = next;
                cells.Add(cell);
            }

            for (Cell from = cell, ahead = cell.Step(heading); Inside(ahead); from = ahead, ahead = ahead.Step(heading))
                if (cells.Contains(ahead) || heading.IsDiagonal() && ownSquares.Contains(Cell.SquareBetween(from, ahead)))
                    throw Error("points at its own body");

            return new Arrow(id, cells, heading);
        }
    }
}
