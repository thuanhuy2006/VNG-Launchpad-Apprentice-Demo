using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>Reads the level text format described in CLAUDE.md.</summary>
    public static class LevelParser
    {
        static readonly char[] Spaces = { ' ', '\t' };

        public static Level Parse(string text)
        {
            int width = 0, height = 0, time = 0;
            var arrows = new List<Arrow>();
            var taken = new HashSet<Cell>();
            var crossed = new HashSet<Cell>();

            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int lineNumber = i + 1;
                var words = lines[i].Split('#')[0].Trim().Split(Spaces, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;

                switch (words[0])
                {
                    case "size":
                        Expect(words, 3, lineNumber);
                        width = Positive(words[1], lineNumber);
                        height = Positive(words[2], lineNumber);
                        break;
                    case "time":
                        Expect(words, 2, lineNumber);
                        time = Positive(words[1], lineNumber);
                        break;
                    case "arrow":
                        if (width == 0) throw Error(lineNumber, "'size' must come before the first arrow");
                        Expect(words, 4, lineNumber);
                        arrows.Add(ParseArrow(arrows.Count, words, width, height, taken, crossed, lineNumber));
                        break;
                    default:
                        throw Error(lineNumber, $"unknown entry '{words[0]}'");
                }
            }

            if (width == 0) throw new FormatException("Level has no 'size' entry");
            if (time == 0) throw new FormatException("Level has no 'time' entry");
            return new Level(width, height, time, arrows);
        }

        static Arrow ParseArrow(int id, string[] words, int width, int height, HashSet<Cell> taken,
            HashSet<Cell> crossed, int line)
        {
            bool Inside(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < width && c.Y < height;

            void Claim(Cell c)
            {
                if (!Inside(c)) throw Error(line, $"arrow leaves the board at {c}");
                if (!taken.Add(c)) throw Error(line, $"cell {c} is already occupied");
            }

            var cell = new Cell(Number(words[1], line), Number(words[2], line));
            var heading = Direction.Up;
            var cells = new List<Cell> { cell };
            var ownSquares = new HashSet<Cell>();
            Claim(cell);
            foreach (char move in words[3])
            {
                heading = ToDirection(move, line);
                var next = cell.Step(heading);
                Claim(next);
                if (heading.IsDiagonal())
                {
                    var square = Cell.SquareBetween(cell, next);
                    if (!crossed.Add(square)) throw Error(line, $"diagonal from {cell} to {next} crosses an arrow");
                    ownSquares.Add(square);
                }
                cell = next;
                cells.Add(cell);
            }

            for (Cell from = cell, ahead = cell.Step(heading); Inside(ahead); from = ahead, ahead = ahead.Step(heading))
                if (cells.Contains(ahead) || heading.IsDiagonal() && ownSquares.Contains(Cell.SquareBetween(from, ahead)))
                    throw Error(line, "arrow points at its own body");

            return new Arrow(id, cells, heading);
        }

        static Direction ToDirection(char move, int line) => move switch
        {
            'U' => Direction.Up,
            'D' => Direction.Down,
            'L' => Direction.Left,
            'R' => Direction.Right,
            'Q' => Direction.UpLeft,
            'E' => Direction.UpRight,
            'Z' => Direction.DownLeft,
            'C' => Direction.DownRight,
            _ => throw Error(line, $"unknown move '{move}', expected U, D, L, R or a diagonal Q, E, Z, C")
        };

        static void Expect(string[] words, int count, int line)
        {
            if (words.Length != count) throw Error(line, $"'{words[0]}' needs {count - 1} values");
        }

        static int Number(string word, int line) =>
            int.TryParse(word, out int value) ? value : throw Error(line, $"'{word}' is not a whole number");

        static int Positive(string word, int line)
        {
            int value = Number(word, line);
            return value > 0 ? value : throw Error(line, $"'{word}' must be greater than zero");
        }

        static FormatException Error(int line, string message) => new($"line {line}: {message}");
    }
}
