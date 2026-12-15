using System;

namespace MazeOut.Core
{
    public enum Direction { Up, Down, Left, Right }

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

        public Cell Step(Direction direction) => direction switch
        {
            Direction.Up => new Cell(X, Y + 1),
            Direction.Down => new Cell(X, Y - 1),
            Direction.Left => new Cell(X - 1, Y),
            _ => new Cell(X + 1, Y)
        };

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
    }
}
