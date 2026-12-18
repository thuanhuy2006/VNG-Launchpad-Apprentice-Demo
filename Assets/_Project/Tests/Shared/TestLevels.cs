using System;
using System.Collections.Generic;
using System.Linq;
using MazeOut.Core;

namespace MazeOut.Tests
{
    /// <summary>
    /// Small boards written as "WxH: x y moves, x y moves". Level files use JSON instead.
    /// Portals follow a bar: "| 2 2 L > 4 4 U x1" is an entrance at (2,2) opening to the left, that
    /// leads to an exit at (4,4) opening upwards and can be used once. Entrances naming the same exit share it.
    /// </summary>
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
        // Arrow 0 flies right into an entrance at (2,2) and comes out of the exit at (4,4) going up.
        public const string ThroughPortal = "5x5: 0 2 R | 2 2 L > 4 4 U x1";

        public static Level Parse(string board) => LevelFactory.Create(Data(board));

        public static LevelData Data(string board)
        {
            var parts = board.Split(':');
            var size = parts[0].Split('x');
            var sections = parts[1].Split('|');
            var data = new LevelData
            {
                width = int.Parse(size[0]),
                height = int.Parse(size[1]),
                // Long enough that the clock never ends a test by itself.
                timeSeconds = 600,
                arrows = sections[0].Split(',').Select(text =>
                {
                    var words = text.Trim().Split(' ');
                    return new ArrowData { x = int.Parse(words[0]), y = int.Parse(words[1]), moves = words[2] };
                }).ToArray()
            };
            if (sections.Length > 1) AddPortals(data, sections[1]);
            return data;
        }

        static void AddPortals(LevelData data, string text)
        {
            var exits = new List<PortalData>();
            foreach (string part in text.Split(','))
            {
                var words = part.Replace(">", " > ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                // x y mouth > x y mouth xUses
                var entrance = new EntranceData { x = int.Parse(words[0]), y = int.Parse(words[1]), mouth = words[2], uses = int.Parse(words[7].Substring(1)) };
                int exitX = int.Parse(words[4]), exitY = int.Parse(words[5]);
                var exit = exits.Find(e => e.x == exitX && e.y == exitY);
                if (exit == null)
                {
                    exit = new PortalData { x = exitX, y = exitY, mouth = words[6], entrances = new EntranceData[0] };
                    exits.Add(exit);
                }
                exit.entrances = exit.entrances.Append(entrance).ToArray();
            }
            data.portals = exits.ToArray();
            data.mechanics = new[] { Mechanics.Portals };
        }
    }
}
