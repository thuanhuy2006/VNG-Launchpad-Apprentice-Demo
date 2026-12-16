using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    public sealed class SolveReport
    {
        public bool Solvable => StuckArrows.Count == 0;
        /// <summary>Every arrow needs exactly one tap. -1 when the level cannot be solved.</summary>
        public int MinTaps { get; }
        /// <summary>How many arrows leave in each round when all free arrows leave at once.</summary>
        public IReadOnlyList<int> LayerSizes { get; }
        public IReadOnlyList<int> StuckArrows { get; }
        public int FreeAtStart => LayerSizes.Count > 0 ? LayerSizes[0] : 0;

        public SolveReport(int minTaps, IReadOnlyList<int> layerSizes, IReadOnlyList<int> stuckArrows)
        {
            MinTaps = minTaps;
            LayerSizes = layerSizes;
            StuckArrows = stuckArrows;
        }
    }

    /// <summary>
    /// Removes every free arrow, round after round. No search is needed: removing an arrow only
    /// frees cells, so a move that is possible now can never be lost.
    /// </summary>
    public static class LevelSolver
    {
        public static SolveReport Solve(Level level)
        {
            var board = new Board(level);
            var layers = new List<int>();
            while (board.Remaining > 0)
            {
                var exits = board.ExitableArrows();
                if (exits.Count == 0) break;
                foreach (int id in exits) board.Remove(id);
                layers.Add(exits.Count);
            }

            if (board.Remaining == 0) return new SolveReport(level.Arrows.Count, layers, Array.Empty<int>());

            var stuck = new List<int>();
            foreach (var arrow in level.Arrows)
                if (board.Contains(arrow.Id)) stuck.Add(arrow.Id);
            return new SolveReport(-1, layers, stuck);
        }
    }
}
