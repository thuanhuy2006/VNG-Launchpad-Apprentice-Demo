using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>Which arrows are still on the grid and which of them can leave.</summary>
    public sealed class Board
    {
        public const int None = -1;
        const int Empty = None;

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
        }

        public bool Contains(int id) => id >= 0 && id < _present.Length && _present[id];

        /// <summary>Empty cells in front of the head, up to the first blocker or the board edge.</summary>
        public int ClearDistance(int id) => Look(id, out _, out _);

        /// <summary>From the head to the centre line of the blocker, where one unit is one cell side.</summary>
        public float DistanceToBlocker(int id)
        {
            int clear = Look(id, out _, out bool crossing);
            return (clear + (crossing ? 0.5f : 1f)) * Level.Arrows[id].Heading.StepLength();
        }

        /// <summary>The arrow standing in the way, or <see cref="None"/>.</summary>
        public int BlockerOf(int id)
        {
            Look(id, out int blocker, out _);
            return blocker;
        }

        public bool CanExit(int id)
        {
            if (!Contains(id)) return false;
            return BlockerOf(id) == None;
        }

        public void Remove(int id)
        {
            if (!Contains(id)) return;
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
        int Look(int id, out int blocker, out bool crossing)
        {
            var arrow = Level.Arrows[id];
            int distance = 0;
            var from = arrow.Head;
            crossing = false;
            for (var cell = from.Step(arrow.Heading); Level.Contains(cell); from = cell, cell = cell.Step(arrow.Heading))
            {
                if (arrow.Heading.IsDiagonal())
                {
                    var square = Cell.SquareBetween(from, cell);
                    blocker = _diagonal[square.X, square.Y];
                    crossing = blocker != Empty;
                    if (crossing) return distance;
                }
                blocker = _occupant[cell.X, cell.Y];
                if (blocker != Empty) return distance;
                distance++;
            }
            blocker = None;
            return distance;
        }
    }
}
