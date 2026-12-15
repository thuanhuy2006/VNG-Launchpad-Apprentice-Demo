namespace MazeOut.Tests
{
    public static class TestLevels
    {
        // Arrow 0 points right and is blocked by arrow 1, one empty cell away.
        public const string Blocked = "size 4 3\ntime 10\narrow 0 0 UR\narrow 3 0 UU\n";
        // Two arrows side by side.
        public const string Adjacent = "size 3 3\ntime 10\narrow 0 0 UR\narrow 2 0 UU\n";
        // Head to head: neither can ever leave.
        public const string Deadlock = "size 4 1\ntime 10\narrow 0 0 R\narrow 3 0 L\n";
    }
}
