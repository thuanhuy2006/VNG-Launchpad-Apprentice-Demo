using System.Linq;
using MazeOut.Core;

namespace MazeOut.Tests
{
    /// <summary>Small boards written as "WxH: x y moves, x y moves". Level files use JSON instead.</summary>
    public static class TestLevels
    {
        // Arrow 0 points right and is blocked by arrow 1, one empty cell away.
        public const string Blocked = "4x3: 0 0 UR, 3 0 UU";
        // Two arrows side by side.
        public const string Adjacent = "3x3: 0 0 UR, 2 0 UU";
        // Arrow 0 points up-right at a cell taken by arrow 1, one empty cell away.
        public const string DiagonalBlocked = "4x4: 0 0 E, 3 2 U";
        // The way out of arrow 0 cuts across the body of arrow 1 without sharing any cell.
        public const string DiagonalCrossed = "4x4: 0 0 E, 1 2 C";
        // Arrow 0 slips diagonally between the ends of two arrows.
        public const string DiagonalGap = "4x4: 0 0 E, 1 2 U, 2 1 R";
        // Head to head: neither can ever leave.
        public const string Deadlock = "4x1: 0 0 R, 3 0 L";

        public static Level Parse(string board) => LevelFactory.Create(Data(board));

        public static LevelData Data(string board)
        {
            var parts = board.Split(':');
            var size = parts[0].Split('x');
            return new LevelData
            {
                width = int.Parse(size[0]),
                height = int.Parse(size[1]),
                timeSeconds = 10,
                arrows = parts[1].Split(',').Select(text =>
                {
                    var words = text.Trim().Split(' ');
                    return new ArrowData { x = int.Parse(words[0]), y = int.Parse(words[1]), moves = words[2] };
                }).ToArray()
            };
        }
    }
}
