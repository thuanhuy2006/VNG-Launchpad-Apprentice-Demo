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

        public int width = 7;
        public int height = 9;
        public int timeSeconds = 180;
        public int arrows = 10;
        /// <summary>0 to 100. How much arrows block each other.</summary>
        public int difficulty = 30;
        /// <summary>0 to 100. How twisted the arrows are.</summary>
        public int complexity = 40;
        /// <summary>0 to 100. Share of diagonal moves.</summary>
        public int diagonals;
        public string[] mechanics = Array.Empty<string>();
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
        /// <summary>The β of the softmax that picks where the next arrow goes.</summary>
        public double BlockBias => 8.0 * difficulty / 100.0;
        /// <summary>The γ of the same softmax. Every cell gets covered, so a long way out means many blockers.</summary>
        public double ExitBias => 8.0 * (2.0 * difficulty / 100.0 - 1.0);
        /// <summary>The same idea, per cell, for arrows that turn their head while filling the last holes.</summary>
        public double GrowthBias => 1.9 * difficulty / 100.0 - 1.5;
        /// <summary>
        /// Chance that the simulated player makes at most two mistakes. Mistakes are treated as a
        /// Poisson variable whose mean grows with the number of arrows and the share that is blocked.
        /// </summary>
        public double TargetWinRate
        {
            get
            {
                // Ways out are longer on big boards, so even the easiest ones have many blocked arrows.
                double easiest = 0.4 * arrows / (arrows + 15.0);
                double blockedShare = easiest + (0.75 - easiest) * difficulty / 100.0;
                double mistakes = DifficultyMeter.DefaultGuessChance * arrows * blockedShare;
                return Math.Exp(-mistakes) * (1.0 + mistakes + mistakes * mistakes / 2.0);
            }
        }
        /// <summary>Rounds needed when every free arrow leaves at once. Grows slower than the number of arrows.</summary>
        public int TargetLayers =>
            1 + (int)Math.Round(arrows * (0.05 + 0.27 * difficulty * difficulty / 10000.0) * (1.0 + 10.0 / (arrows + 10.0)));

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
            foreach (var arrow in drawn)
            {
                var cell = new Cell(arrow.x, arrow.y);
                taken.Add(cell);
                foreach (char move in arrow.moves)
                    if (DirectionExtensions.TryParse(move, out var direction)) taken.Add(cell = cell.Step(direction));
            }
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
