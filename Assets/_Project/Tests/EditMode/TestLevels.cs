namespace MazeOut.Tests
{
    public static class TestLevels
    {
        // Arrow 0 points right and is blocked by arrow 1, one empty cell away.
        public const string Blocked = "size 4 3\ntime 10\narrow 0 0 UR\narrow 3 0 UU\n";
        // Two arrows side by side.
        public const string Adjacent = "size 3 3\ntime 10\narrow 0 0 UR\narrow 2 0 UU\n";
        // Arrow 0 points up-right at a cell taken by arrow 1, one empty cell away.
        public const string DiagonalBlocked = "size 4 4\ntime 10\narrow 0 0 E\narrow 3 2 U\n";
        // The way out of arrow 0 cuts across the body of arrow 1 without sharing any cell.
        public const string DiagonalCrossed = "size 4 4\ntime 10\narrow 0 0 E\narrow 1 2 C\n";
        // Arrow 0 slips diagonally between the ends of two arrows.
        public const string DiagonalGap = "size 4 4\ntime 10\narrow 0 0 E\narrow 1 2 U\narrow 2 1 R\n";
        // Head to head: neither can ever leave.
        public const string Deadlock = "size 4 1\ntime 10\narrow 0 0 R\narrow 3 0 L\n";
    }
}
