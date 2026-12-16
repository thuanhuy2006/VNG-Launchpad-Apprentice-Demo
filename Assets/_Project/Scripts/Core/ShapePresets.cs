using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>A ready-made board shape. It is a formula, so it works at any size.</summary>
    public sealed class ShapePreset
    {
        // Both coordinates run from -1 to 1 across the board.
        readonly Func<double, double, bool> _contains;

        public string Name { get; }

        public ShapePreset(string name, Func<double, double, bool> contains)
        {
            Name = name;
            _contains = contains;
        }

        public BoardShape Build(int width, int height) => BoardShape.Where(width, height,
            cell => _contains(Across(cell.X, width), Across(cell.Y, height)));

        static double Across(int at, int size) => 2.0 * at / (size - 1) - 1.0;
    }

    public static class ShapePresets
    {
        public static readonly IReadOnlyList<ShapePreset> All = new[]
        {
            new ShapePreset("Circle", (x, y) => x * x + y * y <= 1.12),
            new ShapePreset("Diamond", (x, y) => Math.Abs(x) + Math.Abs(y) <= 1.1),
            new ShapePreset("Heart", IsHeart),
            new ShapePreset("Ring", (x, y) => x * x + y * y <= 1.12 && x * x + y * y >= 0.2),
            new ShapePreset("Cross", (x, y) => Math.Abs(x) <= 0.4 || Math.Abs(y) <= 0.4),
            // Three steps going up from left to right, hanging from the top.
            new ShapePreset("Stairs", (x, y) => y >= Math.Floor((x + 1.0) * 1.49) * 0.4 - 1.0)
        };

        // Two round tops side by side, above a curved point.
        static bool IsHeart(double x, double y)
        {
            x = Math.Abs(x);
            return y >= 0.3
                ? Math.Pow((x - 0.5) / 0.5, 2.0) + Math.Pow((y - 0.3) / 0.7, 2.0) <= 1.25
                : x <= 1.12 - Math.Pow((0.3 - y) / 1.3, 1.5);
        }
    }
}
