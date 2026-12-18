using System;
using System.Collections.Generic;
using System.Linq;

namespace MazeOut.Core
{
    /// <summary>The knobs of the level generator. The same recipe and seed always give the same board.</summary>
    [Serializable]
    public sealed class LevelRecipe
    {
        public const int MinSize = 3;
        public const int MaxWidth = 30;
        public const int MaxHeight = 40;
        public const int MaxPortals = 12;

        public int width = 7;
        public int height = 9;
        public int timeSeconds = 180;
        public int arrows = 10;
        /// <summary>0 to 100. How much arrows block each other. At 100 only one arrow can ever leave.</summary>
        public int difficulty = 30;
        /// <summary>0 to 100. How twisted the arrows are.</summary>
        public int complexity = 40;
        /// <summary>0 to 100. Share of diagonal moves.</summary>
        public int diagonals;
        public string[] mechanics = Array.Empty<string>();
        /// <summary>Portal entrances. Each gets as many uses as arrows go through it.</summary>
        public int portals;
        /// <summary>0 to 100. Chance that a new entrance leads to an exit that is already there.</summary>
        public int sharedExits = 30;
        public int seed = 1;
        /// <summary>The same as in <see cref="LevelData"/>.</summary>
        public string[] shape = Array.Empty<string>();
        /// <summary>Arrows placed by hand. They count towards the number of arrows and come first on the board.</summary>
        public ArrowData[] drawn = Array.Empty<ArrowData>();
        /// <summary>Lets the generator make drawn arrows longer, at the tail only.</summary>
        public bool growDrawn;

        public BoardShape Board => BoardShape.Parse(shape, width, height);
        bool DrawnCanGrow => growDrawn && drawn.Length > 0;

        public double TurnChance => 0.1 + 0.5 * complexity / 100.0;

        /// <summary>
        /// Rounds needed when every free arrow leaves at once. At difficulty 0 as few as the board allows,
        /// at 100 as many as there are arrows, so that only one arrow can ever leave.
        /// </summary>
        public int TargetRounds => 1 + (int)Math.Round((arrows - 1) * Math.Pow(difficulty / 100.0, 1.5));

        /// <summary>Share of the cells inside arrows where the arrow turns. Full boards can go from about 0.2 to 0.9.</summary>
        public double TargetTurnShare => 0.25 + 0.6 * complexity / 100.0;

        /// <summary>With fewer arrows than this, they get too long to cover every cell.</summary>
        public int MinArrows
        {
            get
            {
                if (DrawnCanGrow) return Math.Max(drawn.Length, AtTenCellsEach(Board.Count));
                var left = CellsLeft();
                return drawn.Length + Math.Max(AtTenCellsEach(left.Count), left.Islands(diagonals > 0).Sum(FewestOnIsland));
            }
        }

        /// <summary>With more arrows than this, they get too short to cover every cell.</summary>
        public int MaxArrows => Math.Max(MinArrows, drawn.Length + CellsLeft().Count / 3);

        static int AtTenCellsEach(int cells) => (cells + 9) / 10;

        // Colour the cells like a chessboard. Straight moves alternate between the colours, so an arrow
        // covers at most one cell more of one colour than of the other.
        int FewestOnIsland(List<Cell> island) =>
            diagonals > 0 ? 1 : Math.Max(1, Math.Abs(island.Sum(cell => (cell.X + cell.Y) % 2 == 0 ? 1 : -1)));

        /// <summary>The cells the drawn arrows leave for the generator.</summary>
        public BoardShape CellsLeft()
        {
            var taken = new HashSet<Cell>();
            foreach (var arrow in drawn) taken.UnionWith(arrow.Cells());
            var board = Board;
            return BoardShape.Where(width, height, cell => board.Contains(cell) && !taken.Contains(cell));
        }

        /// <summary>Cells without a free neighbour. No arrow fits there, because the shortest one covers two cells.</summary>
        public IReadOnlyList<Cell> LonelyCells() => DrawnCanGrow
            ? Array.Empty<Cell>()
            : CellsLeft().Islands(diagonals > 0).Where(island => island.Count == 1).Select(island => island[0]).ToArray();

        /// <summary>Throws when the drawn arrows break a rule or can never all leave.</summary>
        public void CheckDrawn()
        {
            if (drawn.Length == 0) return;
            var level = LevelFactory.Create(new LevelData { width = width, height = height, timeSeconds = timeSeconds, shape = shape, arrows = drawn });
            if (!LevelSolver.Solve(level).Solvable) throw new ArgumentException("the drawn arrows block each other in a circle, so they can never leave");
        }

        public LevelRecipe Clone()
        {
            var copy = (LevelRecipe)MemberwiseClone();
            copy.mechanics = (string[])mechanics.Clone();
            copy.shape = (string[])shape.Clone();
            copy.drawn = (ArrowData[])drawn.Clone();
            return copy;
        }

        public void Validate()
        {
            Check(nameof(width), width, MinSize, MaxWidth);
            Check(nameof(height), height, MinSize, MaxHeight);
            Check(nameof(timeSeconds), timeSeconds, 1, 3600);
            Check(nameof(difficulty), difficulty, 0, 100);
            Check(nameof(complexity), complexity, 0, 100);
            Check(nameof(diagonals), diagonals, 0, 100);
            Check(nameof(portals), portals, 0, MaxPortals);
            Check(nameof(sharedExits), sharedExits, 0, 100);
            if (Board.Count == 0) throw new ArgumentException("the shape has no cells");
            CheckDrawn();
            var lonely = LonelyCells();
            if (lonely.Count > 0) throw new ArgumentException($"no arrow fits on {string.Join(", ", lonely)}: an arrow needs two cells next to each other");
            Check(nameof(arrows), arrows, MinArrows, MaxArrows);
            foreach (string mechanic in mechanics) LevelFactory.CheckMechanic(mechanic);
        }

        static void Check(string name, int value, int min, int max)
        {
            if (value < min || value > max)
                throw new ArgumentException($"{name} is {value}, but must be between {min} and {max}");
        }
    }
}
