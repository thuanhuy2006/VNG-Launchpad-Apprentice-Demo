using System;

namespace MazeOut.Core
{
    public enum Direction { Up, Down, Left, Right, UpLeft, UpRight, DownLeft, DownRight }

    public static class DirectionExtensions
    {
        // In the order of the enum. Diagonal letters sit around S on a keyboard the way they point.
        const string Letters = "UDLRQEZC";

        public static char ToLetter(this Direction direction) => Letters[(int)direction];

        public static bool TryParse(char letter, out Direction direction)
        {
            int index = Letters.IndexOf(letter);
            direction = (Direction)Math.Max(0, index);
            return index >= 0;
        }

        public static int StepX(this Direction direction) => direction switch
        {
            Direction.Left or Direction.UpLeft or Direction.DownLeft => -1,
            Direction.Right or Direction.UpRight or Direction.DownRight => 1,
            _ => 0
        };

        public static int StepY(this Direction direction) => direction switch
        {
            Direction.Down or Direction.DownLeft or Direction.DownRight => -1,
            Direction.Up or Direction.UpLeft or Direction.UpRight => 1,
            _ => 0
        };

        public static bool IsDiagonal(this Direction direction) => direction.StepX() != 0 && direction.StepY() != 0;

        /// <summary>Distance between two neighbouring cells along this direction.</summary>
        public static float StepLength(this Direction direction) => direction.IsDiagonal() ? 1.41421356f : 1f;
    }

    /// <summary>A grid point. (0,0) is the bottom-left corner of the board.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Cell Step(Direction direction) => new(X + direction.StepX(), Y + direction.StepY());

        /// <summary>
        /// Bottom-left corner of the grid square between two diagonal neighbours. Two diagonals
        /// can cross inside a square without sharing a cell, so squares are tracked as well.
        /// </summary>
        public static Cell SquareBetween(Cell a, Cell b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y));

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
    }
}
