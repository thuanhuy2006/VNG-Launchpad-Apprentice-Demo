using System;
using System.Collections.Generic;
using System.Linq;

namespace MazeOut.Core
{
    /// <summary>A generated board with its measurements.</summary>
    public sealed class Candidate
    {
        public LevelData Data { get; }
        public Level Level { get; }
        public SolveReport Report { get; }
        public double WinRate { get; }
        /// <summary>How many rounds the board is away from the recipe's target.</summary>
        public int Error { get; }

        public Candidate(LevelData data, Level level, SolveReport report, double winRate, int error)
        {
            Data = data;
            Level = level;
            Report = report;
            WinRate = winRate;
            Error = error;
        }
    }

    /// <summary>
    /// Adds arrows one by one and never lets them block each other in a circle, so some arrow can
    /// always leave. New arrows get a clear way out while there is room for that. Once the board is
    /// too crowded, they may start out blocked. At the end, arrows grow until no cell is empty.
    /// Arrows drawn by hand are on the board from the start. <see cref="LevelTuner"/> then sets the difficulty.
    /// </summary>
    public static class LevelGenerator
    {
        const int PlaysPerBoard = 300;
        const int Options = 60;
        const int TriesPerArrow = 240;
        // Crowded boards can run out of room for the last arrows, or keep a hole nothing can grow into.
        const int Restarts = 25;
        // The rest is left for the arrows to grow into, so that the last ones still find a place.
        const double FirstFill = 0.7;
        const int GrowthsPerCell = 40;
        // Some shapes cannot be filled at all. No board after this many seeds is a clear sign.
        const int SeedsBeforeGivingUp = 25;

        /// <summary>The board for this recipe and seed, or null when not every arrow fitted.</summary>
        public static LevelData Generate(LevelRecipe recipe)
        {
            recipe.Validate();
            var rng = new Rng(recipe.seed);
            var portals = PortalPlanner.Place(recipe, rng);
            var layout = Layout(recipe, portals, out var shape);
            ArrowData[] arrows = null;
            for (int i = 0; i < Restarts && arrows == null; i++)
                if (TryFill(recipe, shape, layout, rng, out var draft)) arrows = LevelTuner.Tune(recipe, draft.ToData(), rng, shape, layout, Entrances(layout));
            if (arrows == null) return null;

            var mechanics = recipe.mechanics.ToList();
            if (portals.Length > 0 && !mechanics.Contains(Mechanics.Portals)) mechanics.Add(Mechanics.Portals);
            var data = new LevelData
            {
                width = recipe.width,
                height = recipe.height,
                timeSeconds = recipe.timeSeconds,
                mechanics = mechanics.ToArray(),
                shape = (string[])recipe.shape.Clone(),
                arrows = arrows,
                portals = portals,
                recipe = recipe.Clone()
            };
            return PortalPlanner.SetUses(data) ? data : null;
        }

        // Arrows are laid around the portals, so the portal cells are taken out of the shape they fill.
        static PortalLayout Layout(LevelRecipe recipe, PortalData[] portals, out BoardShape shape)
        {
            var board = recipe.Board;
            var cells = PortalPlanner.CellsOf(portals);
            shape = cells.Count == 0 ? board : BoardShape.Where(recipe.width, recipe.height, cell => board.Contains(cell) && !cells.Contains(cell));
            return new PortalLayout(recipe.width, recipe.height, LevelFactory.CreatePortals(portals, recipe.width, recipe.height, new HashSet<Cell>()));
        }

        /// <summary>The cells one attempt left empty, to show why a recipe finds no board.</summary>
        public static IReadOnlyList<Cell> FindHoles(LevelRecipe recipe)
        {
            recipe.Validate();
            var rng = new Rng(recipe.seed);
            var layout = Layout(recipe, PortalPlanner.Place(recipe, rng), out var shape);
            TryFill(recipe, shape, layout, rng, out var draft);
            return draft.FreeCells;
        }

        static bool TryFill(LevelRecipe recipe, BoardShape shape, PortalLayout layout, Rng rng, out Draft draft)
        {
            draft = new Draft(shape, layout);
            foreach (var arrow in recipe.drawn) draft.Place(DrawnPath(arrow, recipe.growDrawn));
            // A portal nobody flies into would only confuse, so every entrance gets an arrow aimed at it.
            foreach (var portal in layout.Portals)
            {
                if (portal.IsExit) continue;
                var path = AimedPath(draft, portal);
                if (path == null) return false;
                draft.Place(path);
            }
            int first = recipe.drawn.Length + Entrances(layout);
            double wantedCells = shape.Count * FirstFill;
            // Arrows cannot grow from one island to the next, so every island gets one first.
            var islands = recipe.CellsLeft().Islands(recipe.diagonals > 0);

            for (int i = first; i < recipe.arrows; i++)
            {
                // Arrows that turned out short are made up for by the next ones.
                double meanCells = Math.Max(2.0, (wantedCells - draft.CellsTaken) / (recipe.arrows - i));
                int island = i - first;
                var starts = islands.Count > 1 && island < islands.Count ? islands[island] : draft.FreeCells;
                var path = ChoosePath(draft, starts, recipe, meanCells, rng);
                if (path == null) return false;
                draft.Place(path);
            }
            return FillHoles(draft, recipe, rng);
        }

        static int Entrances(PortalLayout layout)
        {
            int count = 0;
            foreach (var portal in layout.Portals)
                if (!portal.IsExit) count++;
            return count;
        }

        // Two cells in front of the mouth, heading in. Its last move is kept, so it can only grow at the tail.
        static Path AimedPath(Draft draft, Portal entrance)
        {
            var path = new Path(entrance.Cell.Step(entrance.Mouth).Step(entrance.Mouth), 1);
            var heading = Draft.Opposite(entrance.Mouth);
            if (!draft.IsFree(path.Head) || !draft.CanStep(path, heading)) return null;
            path.Step(heading);
            return draft.FindLinks(path) && !draft.MakesCircle(path) ? path : null;
        }

        static Path DrawnPath(ArrowData arrow, bool canGrow)
        {
            // Protecting one move more than there are keeps the arrow from changing at all.
            var path = new Path(new Cell(arrow.x, arrow.y), arrow.moves.Length + (canGrow ? 0 : 1));
            foreach (char move in arrow.moves)
            {
                DirectionExtensions.TryParse(move, out var direction);
                path.Step(direction);
            }
            return path;
        }

        // Covers the empty cells by growing arrows at either end. Where no end is near, an arrow gives up
        // an end to take the empty cell. That moves the hole along until another arrow can grow into it.
        static bool FillHoles(Draft draft, LevelRecipe recipe, Rng rng)
        {
            int cells = draft.Cells;
            double meanCells = cells / (double)recipe.arrows;
            var growths = new List<Growth>();
            for (int i = 0; i < cells * GrowthsPerCell && draft.FreeCells.Count > 0; i++)
            {
                draft.FindGrowths(draft.FreeCells[rng.Next(draft.FreeCells.Count)], recipe.diagonals > 0, growths);
                if (growths.Count == 0) continue;
                // The recipe matters less and less, or the last holes could get stuck between arrows that refuse to move.
                double strictness = 1.0 / (1.0 + i / (5.0 * cells));
                draft.TryGrow(Pick(growths, growth => Weight(growth, recipe, meanCells, strictness), rng));
            }
            return draft.FreeCells.Count == 0;
        }

        // Prefers growing short arrows, giving up little, and the wanted bends and diagonals.
        static double Weight(Growth growth, LevelRecipe recipe, double meanCells, double strictness)
        {
            double weight = growth.GivenUp == 0
                ? 1.0 / (1.0 + growth.Path.Cells.Count / meanCells)
                : 0.1 / Math.Pow(growth.GivenUp, 1.0 + strictness);
            weight *= growth.Turns ? recipe.TurnChance : 1.0 - recipe.TurnChance;
            double diagonals = recipe.diagonals / 100.0;
            return weight * Math.Max(0.02, growth.Direction.IsDiagonal() ? diagonals : 1.0 - diagonals * strictness);
        }

        /// <summary>
        /// Tries consecutive seeds, starting at the recipe's, and keeps the closest boards, best first.
        /// Stops as soon as enough boards have exactly the rounds the recipe asks for.
        /// </summary>
        /// <param name="progress">Gets 0 to 1. Return false to stop early and keep what was found.</param>
        public static IReadOnlyList<Candidate> Search(LevelRecipe recipe, int attempts, int keep, Func<float, bool> progress = null)
        {
            var best = new List<Candidate>();
            var current = recipe.Clone();
            for (int i = 0; i < attempts; i++)
            {
                if (best.Count == 0 && i >= SeedsBeforeGivingUp) break;
                if (best.Count == keep && best[keep - 1].Error == 0) break;
                if (progress != null && !progress(i / (float)attempts)) break;
                current.seed = unchecked(recipe.seed + i);
                var data = Generate(current);
                if (data == null) continue;

                int worst = best.Count < keep ? int.MaxValue : best[best.Count - 1].Error;
                var candidate = Rate(data, worst);
                if (candidate == null) continue;
                int at = best.FindIndex(other => candidate.Error < other.Error);
                best.Insert(at < 0 ? best.Count : at, candidate);
                if (best.Count > keep) best.RemoveAt(keep);
            }
            return best;
        }

        // Null when the board cannot beat the given error, which skips the slow part for most boards.
        static Candidate Rate(LevelData data, int errorToBeat)
        {
            var recipe = data.recipe;
            var level = LevelFactory.Create(data);
            var report = LevelSolver.Solve(level);
            int error = Math.Abs(report.LayerSizes.Count - recipe.TargetRounds);
            if (error >= errorToBeat) return null;

            double winRate = DifficultyMeter.WinRate(level, DifficultyMeter.DefaultGuessChance, PlaysPerBoard, 1);
            return new Candidate(data, level, report, winRate, error);
        }

        // Draws many possible arrows and picks one of those with a clear way out, or else one that makes no circle.
        static Path ChoosePath(Draft draft, List<Cell> starts, LevelRecipe recipe, double meanCells, Rng rng)
        {
            var clear = new List<Path>();
            var blocked = new List<Path>();
            for (int i = 0; i < TriesPerArrow && clear.Count < Options; i++)
            {
                var path = RandomPath(draft, starts, recipe, meanCells, rng);
                if (path == null || !draft.FindLinks(path)) continue;
                (path.Blockers.Count == 0 ? clear : blocked).Add(path);
            }
            if (clear.Count > 0) return clear[rng.Next(clear.Count)];

            blocked.RemoveAll(draft.MakesCircle);
            return blocked.Count > 0 ? blocked[rng.Next(blocked.Count)] : null;
        }

        static T Pick<T>(List<T> options, Func<T, double> weight, Rng rng)
        {
            double total = 0.0;
            foreach (var option in options) total += weight(option);
            double pick = rng.NextDouble() * total;
            foreach (var option in options)
            {
                pick -= weight(option);
                if (pick < 0.0) return option;
            }
            return options[options.Count - 1];
        }

        static Path RandomPath(Draft draft, List<Cell> starts, LevelRecipe recipe, double meanCells, Rng rng)
        {
            if (starts.Count == 0) return null;
            var path = new Path(starts[rng.Next(starts.Count)]);
            int steps = RandomSteps(meanCells - 1.0, Math.Max(20, recipe.width + recipe.height), rng);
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
        static int RandomSteps(double mean, int longest, Rng rng)
        {
            if (mean <= 1.0) return 1;
            int steps = 1 + (int)(Math.Log(1.0 - rng.NextDouble()) / Math.Log(1.0 - 1.0 / mean));
            return Math.Min(steps, longest - 1);
        }

        static bool TryTurn(Draft draft, Path path, LevelRecipe recipe, Rng rng, ref Direction heading)
        {
            for (int i = 0; i < 8; i++)
            {
                var next = RandomDirection(recipe, rng);
                if (next == heading || IsSharp(heading, next) || !draft.CanStep(path, next)) continue;
                heading = next;
                return true;
            }
            return false;
        }

        // Sharper turns than a right angle would be hard to read.
        static bool IsSharp(Direction from, Direction to) =>
            from.StepX() * to.StepX() + from.StepY() * to.StepY() < 0;

        static Direction RandomDirection(LevelRecipe recipe, Rng rng)
        {
            // With more diagonals than this, the holes between them can hardly be filled.
            var first = rng.Chance(Math.Min(0.7, recipe.diagonals / 100.0)) ? Direction.UpLeft : Direction.Up;
            return first + rng.Next(4);
        }

        sealed class Path
        {
            public readonly List<Cell> Cells = new();
            public readonly List<Cell> Squares = new();
            public readonly List<Direction> Moves = new();
            /// <summary>Placed arrows standing in this arrow's way.</summary>
            public readonly HashSet<int> Blockers = new();
            /// <summary>Placed arrows whose way this arrow stands in.</summary>
            public readonly HashSet<int> Blocks = new();
            public Cell Head => Cells[Cells.Count - 1];
            public Direction Heading => Moves[Moves.Count - 1];

            /// <summary>How many moves, counted from the head, have to stay as they are.</summary>
            public readonly int Protected;

            public Path(Cell start, int protectedMoves = 0)
            {
                Cells.Add(start);
                Protected = protectedMoves;
            }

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

        /// <summary>One way for an arrow to cover an empty cell: joined to the cell at Index, at the head or the tail side.</summary>
        readonly struct Growth
        {
            public readonly Path Path;
            public readonly Cell Hole;
            /// <summary>The direction the arrow runs between the hole and the cell next to it.</summary>
            public readonly Direction Direction;
            public readonly int Index;
            public readonly bool AtHead;

            public Growth(Path path, Cell hole, Direction direction, int index, bool atHead)
            {
                Path = path;
                Hole = hole;
                Direction = direction;
                Index = index;
                AtHead = atHead;
            }

            /// <summary>Cells beyond the joint, which the arrow leaves.</summary>
            public int GivenUp => AtHead ? Path.Moves.Count - Index : Index;
            public bool Turns => Direction != Neighbour;
            public bool IsPossible => (AtHead
                ? Index > 0 && Path.Protected == 0
                : Index < Path.Moves.Count && Index <= Path.Moves.Count - Path.Protected) && !IsSharp(Direction, Neighbour);
            Direction Neighbour => Path.Moves[AtHead ? Index - 1 : Index];

            public Path Apply()
            {
                var grown = new Path(AtHead ? Path.Cells[0] : Hole, Path.Protected);
                if (!AtHead) grown.Step(Direction);
                int from = AtHead ? 0 : Index, to = AtHead ? Index : Path.Moves.Count;
                for (int i = from; i < to; i++) grown.Step(Path.Moves[i]);
                if (AtHead) grown.Step(Direction);
                return grown;
            }
        }

        /// <summary>The unfinished board, plus which arrows fly over each cell and square.</summary>
        sealed class Draft
        {
            readonly BoardShape _shape;
            // Arrow id, or None.
            readonly int[,] _cells, _squares;
            readonly List<int>[,] _exitsOverCell, _exitsOverSquare;
            readonly List<Path> _paths = new();
            readonly HashSet<int> _seen = new(), _self = new();
            readonly Stack<int> _open = new();
            readonly PortalLayout _portals;
            readonly List<FlightStep> _steps = new();
            readonly List<Cell> _legStarts = new();
            readonly List<int> _entrances = new();
            // While the board is being built, uses do not count yet. Going through the same entrance
            // twice would be a loop, so that is a wall.
            static readonly Func<int, int, bool> Once = (_, usedOnTheWay) => usedOnTheWay == 0;

            public List<Cell> FreeCells { get; } = new();
            public int Cells => _shape.Count;
            public int CellsTaken => Cells - FreeCells.Count;

            public Draft(BoardShape shape, PortalLayout portals)
            {
                _shape = shape;
                _portals = portals;
                int width = shape.Width, height = shape.Height;
                _cells = new int[width, height];
                _squares = new int[width, height];
                _exitsOverCell = new List<int>[width, height];
                _exitsOverSquare = new List<int>[width, height];
                for (int x = 0; x < width; x++)
                    for (int y = 0; y < height; y++)
                        _cells[x, y] = _squares[x, y] = Board.None;
                FreeCells.AddRange(shape.Cells());
            }

            public ArrowData[] ToData() => _paths.ConvertAll(path => path.ToData()).ToArray();

            public bool CanStep(Path path, Direction direction)
            {
                var next = path.Head.Step(direction);
                if (!_shape.Contains(next) || _cells[next.X, next.Y] != Board.None || path.Cells.Contains(next)) return false;
                if (!direction.IsDiagonal()) return true;
                var square = Cell.SquareBetween(path.Head, next);
                return _squares[square.X, square.Y] == Board.None && !path.Squares.Contains(square);
            }

            /// <summary>Fills in who the path blocks and who blocks it. False when it blocks itself.</summary>
            public bool FindLinks(Path path)
            {
                if (!CanLeave(path)) return false;
                AddBlockers(path, path.Blockers);
                foreach (var cell in path.Cells)
                    if (_exitsOverCell[cell.X, cell.Y] is { } arrows) path.Blocks.UnionWith(arrows);
                foreach (var square in path.Squares)
                    if (_exitsOverSquare[square.X, square.Y] is { } arrows) path.Blocks.UnionWith(arrows);
                return true;
            }

            /// <summary>True when an arrow the path waits for is itself waiting for the path.</summary>
            public bool MakesCircle(Path path) => WaitsForAny(path, path.Blocks);

            public void Place(Path path)
            {
                int id = _paths.Count;
                _paths.Add(path);
                Mark(path, id);
                foreach (var cell in path.Cells) FreeCells.Remove(cell);

                Trace(path);
                foreach (var step in _steps)
                {
                    (_exitsOverCell[step.Cell.X, step.Cell.Y] ??= new List<int>()).Add(id);
                    if (!step.Way.IsDiagonal()) continue;
                    var square = Cell.SquareBetween(step.From, step.Cell);
                    (_exitsOverSquare[square.X, square.Y] ??= new List<int>()).Add(id);
                }
            }

            bool Trace(Path path) => _portals.Trace(path.Head, path.Heading, Once, _steps, _legStarts, _entrances);

            /// <summary>False when the way out runs into a portal wall or into the arrow itself.</summary>
            bool CanLeave(Path path)
            {
                if (!Trace(path)) return false;
                foreach (var step in _steps)
                {
                    if (path.Cells.Contains(step.Cell)) return false;
                    if (step.Way.IsDiagonal() && path.Squares.Contains(Cell.SquareBetween(step.From, step.Cell))) return false;
                }
                return true;
            }

            public void FindGrowths(Cell hole, bool diagonals, List<Growth> found)
            {
                found.Clear();
                for (var direction = Direction.Up; direction <= Direction.DownRight; direction++)
                {
                    if (direction.IsDiagonal() && !diagonals) break;
                    var next = hole.Step(direction);
                    if (!Inside(next) || _cells[next.X, next.Y] == Board.None) continue;
                    if (direction.IsDiagonal())
                    {
                        var square = Cell.SquareBetween(hole, next);
                        if (_squares[square.X, square.Y] != Board.None) continue;
                    }
                    var path = _paths[_cells[next.X, next.Y]];
                    int index = path.Cells.IndexOf(next);
                    var atTail = new Growth(path, hole, direction, index, false);
                    var atHead = new Growth(path, hole, Opposite(direction), index, true);
                    if (atTail.IsPossible) found.Add(atTail);
                    if (atHead.IsPossible) found.Add(atHead);
                }
            }

            /// <summary>Grows the arrow, unless that would make arrows wait for each other in a circle.</summary>
            public void TryGrow(Growth growth)
            {
                var old = growth.Path;
                var grown = growth.Apply();
                int id = _cells[old.Head.X, old.Head.Y];
                Mark(old, Board.None);
                Mark(grown, id);
                _paths[id] = grown;

                // Nothing else changed, so a new circle has to pass through this arrow.
                _self.Clear();
                _self.Add(id);
                if (!CanLeave(grown) || WaitsForAny(grown, _self))
                {
                    Mark(grown, Board.None);
                    Mark(old, id);
                    _paths[id] = old;
                    return;
                }

                FreeCells.Remove(growth.Hole);
                foreach (var cell in old.Cells)
                    if (_cells[cell.X, cell.Y] == Board.None) FreeCells.Add(cell);
            }

            void Mark(Path path, int id)
            {
                foreach (var cell in path.Cells) _cells[cell.X, cell.Y] = id;
                foreach (var square in path.Squares) _squares[square.X, square.Y] = id;
            }

            // Follows who waits for whom, directly or through other arrows.
            bool WaitsForAny(Path path, HashSet<int> targets)
            {
                _seen.Clear();
                _open.Clear();
                AddBlockers(path, _seen, _open);
                while (_open.Count > 0)
                {
                    int id = _open.Pop();
                    if (targets.Contains(id)) return true;
                    AddBlockers(_paths[id], _seen, _open);
                }
                return false;
            }

            void AddBlockers(Path path, HashSet<int> found, Stack<int> added = null)
            {
                void Add(int id)
                {
                    if (id != Board.None && found.Add(id)) added?.Push(id);
                }

                Trace(path);
                foreach (var step in _steps)
                {
                    Add(_cells[step.Cell.X, step.Cell.Y]);
                    if (!step.Way.IsDiagonal()) continue;
                    var square = Cell.SquareBetween(step.From, step.Cell);
                    Add(_squares[square.X, square.Y]);
                }
            }

            public bool IsFree(Cell cell) => _shape.Contains(cell) && _cells[cell.X, cell.Y] == Board.None;

            public static Direction Opposite(Direction direction)
            {
                for (var other = Direction.Up; ; other++)
                    if (other.StepX() == -direction.StepX() && other.StepY() == -direction.StepY()) return other;
            }

            bool Inside(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < _shape.Width && cell.Y < _shape.Height;
        }
    }
}
