using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>Rates a level by letting a simulated player try it many times.</summary>
    public static class DifficultyMeter
    {
        public const double DefaultGuessChance = 0.25;

        /// <param name="guessChance">How often the player taps any arrow at random instead of a free one.</param>
        /// <param name="lives">Wrong taps until the player loses.</param>
        /// <returns>Share of games won, from 0 to 1. Lower means harder.</returns>
        public static double WinRate(Level level, double guessChance, int plays, int seed, int lives = 3)
        {
            var blocks = BlockedBy(level, out var blockerCounts);
            var rng = new Rng(seed);
            int wins = 0;
            for (int i = 0; i < plays; i++)
                if (Play(blocks, (int[])blockerCounts.Clone(), guessChance, lives, rng)) wins++;
            return wins / (double)plays;
        }

        static bool Play(List<int>[] blocks, int[] blockers, double guessChance, int lives, Rng rng)
        {
            var left = new List<int>();
            for (int id = 0; id < blockers.Length; id++) left.Add(id);
            var free = new List<int>();

            while (left.Count > 0)
            {
                free.Clear();
                foreach (int id in left)
                    if (blockers[id] == 0) free.Add(id);
                if (free.Count == 0) return false;

                var choices = rng.Chance(guessChance) ? left : free;
                int tapped = choices[rng.Next(choices.Count)];
                if (blockers[tapped] > 0)
                {
                    if (--lives == 0) return false;
                    continue;
                }
                left.Remove(tapped);
                foreach (int id in blocks[tapped]) blockers[id]--;
            }
            return true;
        }

        // For each arrow, the arrows it stands in the way of. This never changes during play.
        static List<int>[] BlockedBy(Level level, out int[] blockerCounts)
        {
            int count = level.Arrows.Count;
            var blocks = new List<int>[count];
            for (int id = 0; id < count; id++) blocks[id] = new List<int>();
            blockerCounts = new int[count];

            for (int id = 0; id < count; id++)
            {
                var board = new Board(level);
                for (int blocker = board.BlockerOf(id); blocker != Board.None; blocker = board.BlockerOf(id))
                {
                    // A portal that never lets it through: the arrow can never leave.
                    if (blocker == Board.Wall)
                    {
                        blockerCounts[id] = int.MaxValue / 2;
                        break;
                    }
                    blocks[blocker].Add(id);
                    blockerCounts[id]++;
                    board.Remove(blocker);
                }
            }
            return blocks;
        }
    }
}
