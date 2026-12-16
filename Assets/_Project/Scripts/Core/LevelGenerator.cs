using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>A generated board with its measurements.</summary>
    public sealed class Candidate
    {
        public LevelData Data { get; }
        public Level Level { get; }
        public SolveReport Report { get; }
        public double Fill { get; }
        public double WinRate { get; }
        /// <summary>Distance from what the recipe asks for. 0 is a perfect match.</summary>
        public double Error { get; }

        public Candidate(LevelData data, Level level, SolveReport report, double fill, double winRate, double error)
        {
            Data = data;
            Level = level;
            Report = report;
            Fill = fill;
            WinRate = winRate;
            Error = error;
        }
    }

    /// <summary>
    /// Builds boards backwards: each new arrow must have a clear way out past the arrows already
    /// placed, so taking them away in the opposite order always solves the board.
    /// </summary>
    public static class LevelGenerator
    {
        const int PlaysPerBoard = 300;
        const int Options = 60;
        const int TriesPerArrow = 240;
        const int LongestArrow = 20;
        // Crowded boards can run out of room for the last arrows.
        const int Restarts = 8;

        /// <summary>The board for this recipe and seed, or null when not every arrow fitted.</summary>
        public static LevelData Generate(LevelRecipe recipe)
        {
            recipe.Validate();
            var rng = new Rng(recipe.seed);
            ArrowData[] arrows = null;
            for (int i = 0; i < Restarts && arrows == null; i++) arrows = FillBoard(recipe, rng);
            if (arrows == null) return null;

            return new LevelData
            {
                width = recipe.width,
                height = recipe.height,
                timeSeconds = recipe.timeSeconds,
                mechanics = (string[])recipe.mechanics.Clone(),
                arrows = arrows,
                recipe = recipe.Clone()
            };
        }

        static ArrowData[] FillBoard(LevelRecipe recipe, Rng rng)
        {
            var draft = new Draft(recipe.width, recipe.height);
            double wantedCells = recipe.width * recipe.height * recipe.fill / 100.0;
            var arrows = new ArrowData[recipe.arrows];

            for (int i = 0; i < arrows.Length; i++)
            {
                // Arrows that turned out short are made up for by the next ones.
                double meanCells = Math.Max(2.0, (wantedCells - draft.CellsTaken) / (arrows.Length - i));
                var path = ChoosePath(draft, recipe, meanCells, rng);
                if (path == null) return null;
                draft.Place(path);
                arrows[i] = path.ToData();
            }
            return arrows;
        }

        /// <summary>Tries consecutive seeds, starting at the recipe's, and keeps the closest boards, best first.</summary>
        /// <param name="progress">Gets 0 to 1. Return false to stop early and keep what was found.</param>
        public static IReadOnlyList<Candidate> Search(LevelRecipe recipe, int attempts, int keep, Func<float, bool> progress = null)
        {
            var best = new List<Candidate>();
            var current = recipe.Clone();
            for (int i = 0; i < attempts; i++)
            {
                if (progress != null && !progress(i / (float)attempts)) break;
                current.seed = unchecked(recipe.seed + i);
                var data = Generate(current);
                if (data == null) continue;

                double worst = best.Count < keep ? double.PositiveInfinity : best[best.Count - 1].Error;
                var candidate = Rate(data, worst);
                if (candidate == null) continue;
                int at = best.FindIndex(other => candidate.Error < other.Error);
                best.Insert(at < 0 ? best.Count : at, candidate);
                if (best.Count > keep) best.RemoveAt(keep);
            }
            return best;
        }

        // Null when the board cannot beat the given error, which skips the slow part for most boards.
        static Candidate Rate(LevelData data, double errorToBeat)
        {
            var recipe = data.recipe;
            var level = LevelFactory.Create(data);
            var report = LevelSolver.Solve(level);
            double fill = LevelStats.Fill(level);
            double error = 0.05 * Math.Abs(report.LayerSizes.Count - recipe.TargetLayers)
                         + 0.5 * Math.Max(0.0, recipe.fill / 100.0 - fill);
            if (error >= errorToBeat) return null;

            double winRate = DifficultyMeter.WinRate(level, DifficultyMeter.DefaultGuessChance, PlaysPerBoard, 1);
            error += Math.Abs(winRate - recipe.TargetWinRate);
            return error < errorToBeat ? new Candidate(data, level, report, fill, winRate, error) : null;
        }

        // Draws many possible arrows, then picks one with chance ∝ exp(β · arrows it would block).
        static Path ChoosePath(Draft draft, LevelRecipe recipe, double meanCells, Rng rng)
        {
            var paths = new List<Path>();
            var weights = new List<double>();
            double total = 0.0;
            for (int i = 0; i < TriesPerArrow && paths.Count < Options; i++)
            {
                var path = RandomPath(draft, recipe, meanCells, rng);
                if (path == null || !draft.HasClearExit(path)) continue;
                double weight = Math.Exp(recipe.BlockBias * draft.CountBlocked(path));
                paths.Add(path);
                weights.Add(weight);
                total += weight;
            }
            if (paths.Count == 0) return null;

            double pick = rng.NextDouble() * total;
            for (int i = 0; i < paths.Count; i++)
            {
                pick -= weights[i];
                if (pick < 0.0) return paths[i];
            }
            return paths[paths.Count - 1];
        }

        static Path RandomPath(Draft draft, LevelRecipe recipe, double meanCells, Rng rng)
        {
            if (draft.FreeCells.Count == 0) return null;
            var path = new Path(draft.FreeCells[rng.Next(draft.FreeCells.Count)]);
            int steps = RandomSteps(meanCells - 1.0, rng);
            var heading = RandomDirection(recipe, rng);
            while (path.Moves.Count < steps)
            {
                bool turn = path.Moves.Count > 0 && rng.Chance(recipe.TurnChance);
                if (turn || !draft.CanStep(path, heading))
                {
                    if (path.Moves.Count == 0) return null;
                    if (!TryTurn(draft, path, recipe, rng, ref heading) && !draft.CanStep(path, heading)) break;
                }
                path.Step(heading);
            }
            return path;
        }

        // Geometric distribution: short arrows are common, long ones are rare.
        static int RandomSteps(double mean, Rng rng)
        {
            if (mean <= 1.0) return 1;
            int steps = 1 + (int)(Math.Log(1.0 - rng.NextDouble()) / Math.Log(1.0 - 1.0 / mean));
            return Math.Min(steps, LongestArrow - 1);
        }

        static bool TryTurn(Draft draft, Path path, LevelRecipe recipe, Rng rng, ref Direction heading)
        {
            for (int i = 0; i < 8; i++)
            {
                var next = RandomDirection(recipe, rng);
                // Sharper turns than a right angle would be hard to read.
                int dot = next.StepX() * heading.StepX() + next.StepY() * heading.StepY();
                if (next == heading || dot < 0 || !draft.CanStep(path, next)) continue;
                heading = next;
                return true;
            }
            return false;
        }

        static Direction RandomDirection(LevelRecipe recipe, Rng rng)
        {
            var first = rng.Chance(recipe.diagonals / 100.0) ? Direction.UpLeft : Direction.Up;
            return first + rng.Next(4);
        }

        sealed class Path
        {
            public readonly List<Cell> Cells = new();
            public readonly List<Cell> Squares = new();
            public readonly List<Direction> Moves = new();
            public Cell Head => Cells[Cells.Count - 1];
            public Direction Heading => Moves[Moves.Count - 1];

            public Path(Cell start) => Cells.Add(start);

            public void Step(Direction direction)
            {
                var next = Head.Step(direction);
                if (direction.IsDiagonal()) Squares.Add(Cell.SquareBetween(Head, next));
                Cells.Add(next);
                Moves.Add(direction);
            }

            public ArrowData ToData()
            {
                var letters = new char[Moves.Count];
                for (int i = 0; i < letters.Length; i++) letters[i] = Moves[i].ToLetter();
                return new ArrowData { x = Cells[0].X, y = Cells[0].Y, moves = new string(letters) };
            }
        }

        /// <summary>The unfinished board, plus which arrows fly over each cell and square.</summary>
        sealed class Draft
        {
            readonly int _width, _height;
            readonly bool[,] _cells, _squares;
            readonly List<int>[,] _exitsOverCell, _exitsOverSquare;
            int _arrows;

            public List<Cell> FreeCells { get; } = new();
            public int CellsTaken => _width * _height - FreeCells.Count;

            public Draft(int width, int height)
            {
                _width = width;
                _height = height;
                _cells = new bool[width, height];
                _squares = new bool[width, height];
                _exitsOverCell = new List<int>[width, height];
                _exitsOverSquare = new List<int>[width, height];
                for (int x = 0; x < width; x++)
                    for (int y = 0; y < height; y++)
                        FreeCells.Add(new Cell(x, y));
            }

            public bool IsFree(Cell cell) => !_cells[cell.X, cell.Y];

            public bool CanStep(Path path, Direction direction)
            {
                var next = path.Head.Step(direction);
                if (!Inside(next) || !IsFree(next) || path.Cells.Contains(next)) return false;
                if (!direction.IsDiagonal()) return true;
                var square = Cell.SquareBetween(path.Head, next);
                return !_squares[square.X, square.Y] && !path.Squares.Contains(square);
            }

            public bool HasClearExit(Path path)
            {
                Cell from = path.Head;
                for (var cell = from.Step(path.Heading); Inside(cell); from = cell, cell = cell.Step(path.Heading))
                {
                    if (!IsFree(cell) || path.Cells.Contains(cell)) return false;
                    if (!path.Heading.IsDiagonal()) continue;
                    var square = Cell.SquareBetween(from, cell);
                    if (_squares[square.X, square.Y] || path.Squares.Contains(square)) return false;
                }
                return true;
            }

            public int CountBlocked(Path path)
            {
                var blocked = new HashSet<int>();
                foreach (var cell in path.Cells)
                    if (_exitsOverCell[cell.X, cell.Y] is { } arrows) blocked.UnionWith(arrows);
                foreach (var square in path.Squares)
                    if (_exitsOverSquare[square.X, square.Y] is { } arrows) blocked.UnionWith(arrows);
                return blocked.Count;
            }

            public void Place(Path path)
            {
                int id = _arrows++;
                foreach (var cell in path.Cells)
                {
                    _cells[cell.X, cell.Y] = true;
                    FreeCells.Remove(cell);
                }
                foreach (var square in path.Squares) _squares[square.X, square.Y] = true;

                Cell from = path.Head;
                for (var cell = from.Step(path.Heading); Inside(cell); from = cell, cell = cell.Step(path.Heading))
                {
                    (_exitsOverCell[cell.X, cell.Y] ??= new List<int>()).Add(id);
                    if (!path.Heading.IsDiagonal()) continue;
                    var square = Cell.SquareBetween(from, cell);
                    (_exitsOverSquare[square.X, square.Y] ??= new List<int>()).Add(id);
                }
            }

            bool Inside(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < _width && cell.Y < _height;
        }
    }
}
