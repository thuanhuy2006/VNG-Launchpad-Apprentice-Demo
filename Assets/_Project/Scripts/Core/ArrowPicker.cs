using System;

namespace MazeOut.Core
{
    /// <summary>Turns a tap position, in cell units, into the arrow the player meant.</summary>
    public static class ArrowPicker
    {
        public const int None = -1;

        /// <param name="maxDistance">Taps farther than this from every arrow are ignored.</param>
        /// <param name="ambiguity">Taps this close to equally near two arrows are ignored.</param>
        public static int Pick(Board board, float x, float y, float maxDistance = 0.6f, float ambiguity = 0.1f)
        {
            int nearest = None;
            float best = float.MaxValue, second = float.MaxValue;
            foreach (var arrow in board.Level.Arrows)
            {
                if (!board.Contains(arrow.Id)) continue;
                float distance = DistanceTo(arrow, x, y);
                if (distance < best)
                {
                    second = best;
                    best = distance;
                    nearest = arrow.Id;
                }
                else if (distance < second) second = distance;
            }
            return best > maxDistance || second - best < ambiguity ? None : nearest;
        }

        /// <summary>Distance from a point to the closest part of the arrow, in cells.</summary>
        public static float DistanceTo(Arrow arrow, float x, float y)
        {
            float best = float.MaxValue;
            for (int i = 1; i < arrow.Cells.Count; i++)
            {
                Cell a = arrow.Cells[i - 1], b = arrow.Cells[i];
                float alongX = b.X - a.X, alongY = b.Y - a.Y;
                float t = ((x - a.X) * alongX + (y - a.Y) * alongY) / (alongX * alongX + alongY * alongY);
                t = Math.Clamp(t, 0f, 1f);
                float dx = x - (a.X + alongX * t);
                float dy = y - (a.Y + alongY * t);
                best = Math.Min(best, (float)Math.Sqrt(dx * dx + dy * dy));
            }
            return best;
        }
    }
}
