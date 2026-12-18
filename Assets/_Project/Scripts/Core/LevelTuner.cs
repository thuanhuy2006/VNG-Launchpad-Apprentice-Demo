using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>
    /// Reshapes a finished board until it is as hard and as twisted as its recipe asks (simulated annealing).
    /// Each step turns one arrow around, or lets one take over cells of its neighbour, so the board stays
    /// full and keeps its number of arrows. Steps that could make the level unsolvable are undone.
    /// </summary>
    public sealed class LevelTuner
    {
        const double FirstTemperature = 1.5, LastTemperature = 0.05;
        const double StepsPerArrow = 2000.0;
        // Below 1, so that the number of rounds matters most.
        const double StyleWeight = 0.15;
        // Compared to the average. Without a limit a few arrows would swallow the rest.
        const double LongestArrow = 3.5;
        const int None = Board.None;

        readonly LevelRecipe _recipe;
        readonly BoardShape _shape;
        readonly Rng _rng;
        readonly int _width, _height, _count;
        readonly List<Cell>[] _arrows;
        // How many cells, counted from the head, have to stay. More than the arrow has means it is fixed.
        readonly int[] _protected;
        readonly int[,] _cells, _squares;
        readonly List<int>[] _blockers;
        readonly int[] _round, _roundSizes;
        readonly double _targetTurns, _targetDiagonals, _longest;
        readonly int _targetRounds;
        int _rounds;

        readonly PortalLayout _portals;
        readonly List<FlightStep> _steps = new();
        readonly List<Cell> _legStarts = new();
        readonly List<int> _entrances = new();
        // Uses are counted once the board is done. Through the same entrance twice would be a loop.
        static readonly Func<int, int, bool> Once = (_, usedOnTheWay) => usedOnTheWay == 0;

        LevelTuner(LevelRecipe recipe, ArrowData[] arrows, Rng rng, BoardShape shape, PortalLayout portals, int aimed)
        {
            _recipe = recipe;
            _shape = shape;
            _portals = portals;
            _rng = rng;
            _width = recipe.width;
            _height = recipe.height;
            _count = arrows.Length;
            _arrows = new List<Cell>[_count];
            _protected = new int[_count];
            _cells = new int[_width, _height];
            _squares = new int[_width, _height];
            _blockers = new List<int>[_count];
            _round = new int[_count];
            _roundSizes = new int[_count + 1];
            for (int x = 0; x < _width; x++)
                for (int y = 0; y < _height; y++)
                    _cells[x, y] = _squares[x, y] = None;
            for (int id = 0; id < _count; id++)
            {
                _arrows[id] = arrows[id].Cells();
                _blockers[id] = new List<int>();
                if (id < recipe.drawn.Length) _protected[id] = recipe.growDrawn ? recipe.drawn[id].moves.Length + 1 : int.MaxValue;
                // Head and neck stay, so the arrow keeps flying into its portal.
                else if (id < recipe.drawn.Length + aimed) _protected[id] = 2;
                Mark(_arrows[id], id);
            }
            _longest = LongestArrow * _shape.Count / _count;
            _targetRounds = recipe.TargetRounds;
            _targetTurns = recipe.TargetTurnShare * (_shape.Count - 2 * _count);
            foreach (var arrow in _arrows) _targetDiagonals += Diagonals(arrow);
        }

        /// <summary>Returns the arrows in the same order. Drawn arrows keep what they have to keep.</summary>
        /// <param name="shape">The cells arrows may take: the recipe's board without the portals.</param>
        /// <param name="aimed">Arrows after the drawn ones that aim at a portal entrance and must keep doing so.</param>
        public static ArrowData[] Tune(LevelRecipe recipe, ArrowData[] arrows, Rng rng, BoardShape shape, PortalLayout portals, int aimed = 0)
        {
            var tuner = new LevelTuner(recipe, arrows, rng, shape, portals, aimed);
            return tuner.Run((int)(StepsPerArrow * arrows.Length));
        }

        ArrowData[] Run(int steps)
        {
            double energy = Energy();
            double bestEnergy = energy;
            var best = (List<Cell>[])_arrows.Clone();
            for (int step = 0; step < steps && bestEnergy > 0.5; step++)
            {
                if (!Propose(out int a, out var newA, out int b, out var newB)) continue;
                List<Cell> oldA = _arrows[a], oldB = b == None ? null : _arrows[b];
                Replace(a, newA, b, newB);

                double changed = Energy();
                double temperature = FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, step / (double)steps);
                if (changed <= energy || _rng.NextDouble() < Math.Exp((energy - changed) / temperature))
                {
                    energy = changed;
                    if (energy >= bestEnergy) continue;
                    bestEnergy = energy;
                    Array.Copy(_arrows, best, _count);
                }
                else Replace(a, oldA, b, oldB);
            }
            return Array.ConvertAll(best, ArrowData.From);
        }

        void Replace(int a, List<Cell> cellsOfA, int b, List<Cell> cellsOfB)
        {
            Mark(_arrows[a], None);
            if (b != None) Mark(_arrows[b], None);
            _arrows[a] = cellsOfA;
            Mark(cellsOfA, a);
            if (b == None) return;
            _arrows[b] = cellsOfB;
            Mark(cellsOfB, b);
        }

        // Arrow lists are never changed in place, so the old ones can be put back.
        bool Propose(out int a, out List<Cell> newA, out int b, out List<Cell> newB)
        {
            a = _rng.Next(_count);
            b = None;
            newA = newB = null;
            var arrow = _arrows[a];
            if (_protected[a] > arrow.Count) return false;
            if (_protected[a] == 0 && _rng.Chance(0.2))
            {
                newA = new List<Cell>(arrow);
                newA.Reverse();
                return true;
            }

            bool atHead = _protected[a] == 0 && _rng.Chance(0.5);
            var end = atHead ? arrow[arrow.Count - 1] : arrow[0];
            var direction = (Direction)_rng.Next(_recipe.diagonals > 0 ? 8 : 4);
            var next = end.Step(direction);
            if (!_shape.Contains(next)) return false;
            if (direction.IsDiagonal())
            {
                var square = Cell.SquareBetween(end, next);
                if (_squares[square.X, square.Y] != None) return false;
            }
            int other = _cells[next.X, next.Y];
            if (other == a) return _protected[a] == 0 && TryFold(arrow, next, atHead, out newA);

            var donor = _arrows[other];
            int at = donor.IndexOf(next);
            // Take the donor's cells from the joint to one of its ends.
            bool takeHead = _protected[other] == 0 && _rng.Chance(0.5);
            int kept = takeHead ? at : donor.Count - 1 - at;
            if (kept < Math.Max(2, _protected[other])) return false;

            // Both lists run from the joint outwards.
            var taken = donor.GetRange(takeHead ? at : 0, donor.Count - kept);
            if (!takeHead) taken.Reverse();
            var beforeEnd = atHead ? arrow[arrow.Count - 2] : arrow[1];
            if (IsSharp(beforeEnd, end, next) || taken.Count > 1 && IsSharp(end, next, taken[1])) return false;

            newA = new List<Cell>(arrow.Count + taken.Count);
            if (atHead)
            {
                newA.AddRange(arrow);
                newA.AddRange(taken);
            }
            else
            {
                taken.Reverse();
                newA.AddRange(taken);
                newA.AddRange(arrow);
            }
            newB = donor.GetRange(takeHead ? 0 : donor.Count - kept, kept);
            b = other;
            return true;
        }

        // Joins an end of the arrow to its own middle and opens it right behind the joint.
        static bool TryFold(List<Cell> arrow, Cell joint, bool atHead, out List<Cell> folded)
        {
            folded = new List<Cell>(arrow);
            if (!atHead) folded.Reverse();
            int at = folded.IndexOf(joint);
            if (at >= folded.Count - 2) return false;
            folded.Reverse(at + 1, folded.Count - at - 1);
            if (at > 0 && IsSharp(folded[at - 1], folded[at], folded[at + 1]) || IsSharp(folded[at], folded[at + 1], folded[at + 2])) return false;
            if (!atHead) folded.Reverse();
            return true;
        }

        static bool IsSharp(Cell a, Cell b, Cell c) => (b.X - a.X) * (c.X - b.X) + (b.Y - a.Y) * (c.Y - b.Y) < 0;

        void Mark(List<Cell> arrow, int id)
        {
            for (int i = 0; i < arrow.Count; i++)
            {
                _cells[arrow[i].X, arrow[i].Y] = id;
                if (i == 0 || arrow[i].X == arrow[i - 1].X || arrow[i].Y == arrow[i - 1].Y) continue;
                var square = Cell.SquareBetween(arrow[i - 1], arrow[i]);
                _squares[square.X, square.Y] = id;
            }
        }

        /// <summary>Distance from what the recipe asks for. Infinite when the level breaks a rule or cannot be solved.</summary>
        double Energy()
        {
            for (int id = 0; id < _count; id++)
                if (!FindBlockers(id)) return double.PositiveInfinity;
            Array.Clear(_round, 0, _count);
            Array.Clear(_roundSizes, 0, _count + 1);
            _rounds = 0;
            for (int id = 0; id < _count; id++)
            {
                int round = RoundOf(id);
                if (round < 0) return double.PositiveInfinity;
                _roundSizes[round]++;
                _rounds = Math.Max(_rounds, round);
            }

            // The average number of arrows that leave together with a given one. Even rounds make it smallest.
            double crowd = 0.0;
            for (int round = 1; round <= _rounds; round++) crowd += _roundSizes[round] * (double)_roundSizes[round] / _count;
            double target = _targetRounds;
            double energy = Math.Abs(_rounds - target) + Math.Abs(crowd - _count / target);

            int turns = 0, diagonals = 0;
            double tooLong = 0.0;
            foreach (var arrow in _arrows)
            {
                turns += Turns(arrow);
                diagonals += Diagonals(arrow);
                tooLong += Math.Max(0.0, arrow.Count - _longest);
            }
            return energy + StyleWeight * (Math.Abs(turns - _targetTurns) + Math.Abs(diagonals - _targetDiagonals) + tooLong);
        }

        // False when the arrow points at itself or at a portal wall.
        bool FindBlockers(int id)
        {
            var found = _blockers[id];
            found.Clear();
            var arrow = _arrows[id];
            Cell head = arrow[arrow.Count - 1], neck = arrow[arrow.Count - 2];
            var heading = Direction.Up;
            while (!neck.Step(heading).Equals(head)) heading++;
            if (!_portals.Trace(head, heading, Once, _steps, _legStarts, _entrances)) return false;
            foreach (var step in _steps)
            {
                int blocker = _cells[step.Cell.X, step.Cell.Y];
                if (blocker == id) return false;
                if (blocker != None && !found.Contains(blocker)) found.Add(blocker);
                if (!step.Way.IsDiagonal()) continue;
                var square = Cell.SquareBetween(step.From, step.Cell);
                blocker = _squares[square.X, square.Y];
                if (blocker == id) return false;
                if (blocker != None && !found.Contains(blocker)) found.Add(blocker);
            }
            return true;
        }

        // The round in which the arrow can leave, from 1 on, or -1 when arrows wait for each other in a circle.
        int RoundOf(int id)
        {
            const int Visiting = -1;
            if (_round[id] != 0) return _round[id];
            _round[id] = Visiting;
            int latest = 0;
            foreach (int blocker in _blockers[id])
            {
                int round = RoundOf(blocker);
                if (round < 0) return -1;
                latest = Math.Max(latest, round);
            }
            return _round[id] = latest + 1;
        }

        static int Turns(List<Cell> arrow)
        {
            int turns = 0;
            for (int i = 2; i < arrow.Count; i++)
                if (arrow[i].X - arrow[i - 1].X != arrow[i - 1].X - arrow[i - 2].X || arrow[i].Y - arrow[i - 1].Y != arrow[i - 1].Y - arrow[i - 2].Y) turns++;
            return turns;
        }

        static int Diagonals(List<Cell> arrow)
        {
            int diagonals = 0;
            for (int i = 1; i < arrow.Count; i++)
                if (arrow[i].X != arrow[i - 1].X && arrow[i].Y != arrow[i - 1].Y) diagonals++;
            return diagonals;
        }
    }
}
