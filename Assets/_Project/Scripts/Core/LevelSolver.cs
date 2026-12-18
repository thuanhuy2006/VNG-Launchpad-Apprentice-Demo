using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    public sealed class SolveReport
    {
        public bool Solvable => StuckArrows.Count == 0;
        /// <summary>Every arrow needs exactly one tap. -1 when the level cannot be solved.</summary>
        public int MinTaps => Solvable ? Order.Count : -1;
        /// <summary>Arrows in an order that works. It ends early when the rest is stuck.</summary>
        public IReadOnlyList<int> Order { get; }
        /// <summary>How many arrows leave in each round when all free arrows leave at once.</summary>
        public IReadOnlyList<int> LayerSizes { get; }
        /// <summary>Arrows that can never leave.</summary>
        public IReadOnlyList<int> StuckArrows { get; }
        /// <summary>Why they are stuck: each of these waits for the next one, and the last waits for the first.</summary>
        public IReadOnlyList<int> Deadlock { get; }
        public int FreeAtStart => LayerSizes.Count > 0 ? LayerSizes[0] : 0;
        /// <summary>The deadlock is one arrow stopped by a portal it can never pass, not a loop of arrows.</summary>
        public bool StoppedByPortal { get; }

        public SolveReport(IReadOnlyList<int> order, IReadOnlyList<int> layerSizes, IReadOnlyList<int> stuckArrows, IReadOnlyList<int> deadlock, bool stoppedByPortal = false)
        {
            StoppedByPortal = stoppedByPortal;
            Order = order;
            LayerSizes = layerSizes;
            StuckArrows = stuckArrows;
            Deadlock = deadlock;
        }
    }

    /// <summary>
    /// Removes every free arrow, round after round. No search is needed: removing an arrow only
    /// frees cells, so a move that is possible now can never be lost. Portals do not change this. Where
    /// an arrow flies depends only on the board's layout, so each entrance is needed by the same arrows
    /// whatever the order, and a bounce uses nothing. Either the uses are enough for all of them or not.
    /// </summary>
    public static class LevelSolver
    {
        public static SolveReport Solve(Level level)
        {
            var board = new Board(level);
            var order = new List<int>();
            var layers = new List<int>();
            while (board.Remaining > 0)
            {
                var exits = board.ExitableArrows();
                if (exits.Count == 0) break;
                foreach (int id in exits) board.Remove(id);
                order.AddRange(exits);
                layers.Add(exits.Count);
            }

            var stuck = new List<int>();
            foreach (var arrow in level.Arrows)
                if (board.Contains(arrow.Id)) stuck.Add(arrow.Id);
            if (stuck.Count == 0) return new SolveReport(order, layers, stuck, Array.Empty<int>());
            var deadlock = FindDeadlock(board, stuck[0]);
            return new SolveReport(order, layers, stuck, deadlock, board.BlockerOf(deadlock[deadlock.Count - 1]) == Board.Wall);
        }

        // A stuck arrow has another stuck one in its way, or a portal it can never pass. Going from one
        // to the next either comes round or ends at that portal.
        static IReadOnlyList<int> FindDeadlock(Board board, int start)
        {
            var path = new List<int>();
            int id = start;
            while (id >= 0 && !path.Contains(id))
            {
                path.Add(id);
                id = board.BlockerOf(id);
            }
            if (id < 0) return path.GetRange(path.Count - 1, 1);
            return path.GetRange(path.IndexOf(id), path.Count - path.IndexOf(id));
        }
    }
}
