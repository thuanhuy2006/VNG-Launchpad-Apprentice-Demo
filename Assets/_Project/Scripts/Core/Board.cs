using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>Which arrows are still on the grid, which of them can leave, and what portals have left.</summary>
    public sealed class Board
    {
        public const int None = -1;
        /// <summary>A portal is in the way, from a side that is not its mouth or with no uses left.</summary>
        public const int Wall = -2;
        const int Empty = None;

        readonly int[] _usesLeft;
        readonly List<FlightStep> _steps = new();
        readonly List<Cell> _legStarts = new();
        readonly List<int> _entrances = new();
        readonly Func<int, int, bool> _mayEnter;

        readonly int[,] _occupant;
        // Which arrow has a diagonal segment inside each grid square, by bottom-left corner.
        readonly int[,] _diagonal;
        readonly bool[] _present;

        public Level Level { get; }
        public int Remaining { get; private set; }

        public Board(Level level)
        {
            Level = level;
            Remaining = level.Arrows.Count;
            _present = new bool[level.Arrows.Count];
            _occupant = new int[level.Width, level.Height];
            _diagonal = new int[level.Width, level.Height];
            for (int x = 0; x < level.Width; x++)
                for (int y = 0; y < level.Height; y++)
                    _occupant[x, y] = _diagonal[x, y] = Empty;

            foreach (var arrow in level.Arrows)
            {
                _present[arrow.Id] = true;
                Fill(arrow, arrow.Id);
            }
            _usesLeft = new int[level.Portals.Count];
            foreach (var portal in level.Portals) _usesLeft[portal.Id] = portal.Uses;
            _mayEnter = (entrance, usedOnTheWay) => _usesLeft[entrance] > usedOnTheWay;
        }

        public int UsesLeft(int portal) => _usesLeft[portal];

        public bool Contains(int id) => id >= 0 && id < _present.Length && _present[id];

        /// <summary>Empty cells the arrow would pass, up to the first blocker or the board edge. Portals do not count.</summary>
        public int ClearDistance(int id) => Look(id, false, out _, out _);

        /// <summary>From the head to the centre line of the blocker, through any portals, where one unit is one cell side.</summary>
        public float DistanceToBlocker(int id) => Fly(id).DistanceToBlocker;

        /// <summary>The arrow standing in the way, <see cref="Wall"/> for a portal, or <see cref="None"/>.</summary>
        public int BlockerOf(int id)
        {
            Look(id, false, out int blocker, out _);
            return blocker;
        }

        /// <summary>
        /// The way the arrow would go and what stops it. With <paramref name="throughArrows"/> it shows
        /// the way as the aiming ray does: over every arrow, stopped only by portals.
        /// </summary>
        public Flight Fly(int id, bool throughArrows = false)
        {
            int clear = Look(id, throughArrows, out int blocker, out bool crossing);
            var legs = new List<Leg>(_legStarts.Count);
            var heading = Level.Arrows[id].Heading;
            for (int leg = 0; leg < _legStarts.Count; leg++)
            {
                var way = leg == 0 ? heading : Level.Portals[Level.Portals[_entrances[leg - 1]].Exit].Mouth;
                int steps = 0;
                for (int i = 0; i < clear; i++)
                    if (_steps[i].Leg == leg) steps++;
                // A portal taken, or the first cell off the board, is one step further.
                bool reachesEnd = leg < _legStarts.Count - 1 || blocker == None;
                legs.Add(new Leg(_legStarts[leg], way, steps + (reachesEnd ? 1 : 0)));
                if (!reachesEnd || clear < _steps.Count && _steps[clear].Leg == leg) break;
            }
            int used = legs.Count - 1;
            return new Flight(legs, blocker, crossing, _entrances.GetRange(0, used));
        }

        public bool CanExit(int id)
        {
            if (!Contains(id)) return false;
            return BlockerOf(id) == None;
        }

        /// <summary>Takes the arrow off. If its way is free, the entrances it flies through lose a use.</summary>
        public void Remove(int id)
        {
            if (!Contains(id)) return;
            if (CanExit(id))
                foreach (int entrance in _entrances) _usesLeft[entrance]--;
            _present[id] = false;
            Remaining--;
            Fill(Level.Arrows[id], Empty);
        }

        public IReadOnlyList<int> ExitableArrows()
        {
            var result = new List<int>();
            for (int id = 0; id < _present.Length; id++)
                if (CanExit(id)) result.Add(id);
            return result;
        }

        void Fill(Arrow arrow, int value)
        {
            for (int i = 0; i < arrow.Cells.Count; i++)
            {
                var cell = arrow.Cells[i];
                _occupant[cell.X, cell.Y] = value;
                if (i == 0) continue;
                var previous = arrow.Cells[i - 1];
                if (previous.X == cell.X || previous.Y == cell.Y) continue;
                var square = Cell.SquareBetween(previous, cell);
                _diagonal[square.X, square.Y] = value;
            }
        }

        // Crossing means the blocker's body cuts the way out between two cells rather than on one.
        // Returns how many of the traced cells are free. The trace itself stays in the fields.
        int Look(int id, bool throughArrows, out int blocker, out bool crossing)
        {
            var arrow = Level.Arrows[id];
            bool leaves = Level.PortalLayout.Trace(arrow.Head, arrow.Heading, _mayEnter, _steps, _legStarts, _entrances);
            crossing = false;
            if (!throughArrows)
                for (int i = 0; i < _steps.Count; i++)
                {
                    var step = _steps[i];
                    if (step.Way.IsDiagonal())
                    {
                        var square = Cell.SquareBetween(step.From, step.Cell);
                        blocker = _diagonal[square.X, square.Y];
                        crossing = blocker != Empty;
                        if (crossing) return Cut(i);
                    }
                    blocker = _occupant[step.Cell.X, step.Cell.Y];
                    if (blocker != Empty) return Cut(i);
                }
            blocker = leaves ? None : Wall;
            return _steps.Count;
        }

        // Forgets the legs and entrances beyond the blocker.
        int Cut(int clear)
        {
            int leg = _steps[clear].Leg;
            _legStarts.RemoveRange(leg + 1, _legStarts.Count - leg - 1);
            _entrances.RemoveRange(leg, _entrances.Count - leg);
            return clear;
        }
    }
}
