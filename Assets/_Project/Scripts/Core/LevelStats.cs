namespace MazeOut.Core
{
    public static class LevelStats
    {
        /// <summary>Share of cells covered by arrows, from 0 to 1.</summary>
        public static double Fill(Level level)
        {
            int cells = 0;
            foreach (var arrow in level.Arrows) cells += arrow.Cells.Count;
            return cells / (double)(level.Width * level.Height);
        }
    }
}
