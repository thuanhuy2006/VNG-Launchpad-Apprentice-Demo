using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>Which arrows are still on the grid and which of them can leave.</summary>
    public sealed class Board
    {
        const int Empty = -1;

        readonly int[,] _occupant;
        readonly bool[] _present;

        public Level Level { get; }
        public int Remaining { get; private set; }

        public Board(Level level)
        {
            Level = level;
            Remaining = level.Arrows.Count;
            _present = new bool[level.Arrows.Count];
            _occupant = new int[level.Width, level.Height];
            for (int x = 0; x < level.Width; x++)
                for (int y = 0; y < level.Height; y++)
                    _occupant[x, y] = Empty;

            foreach (var arrow in level.Arrows)
            {
                _present[arrow.Id] = true;
                foreach (var cell in arrow.Cells) _occupant[cell.X, cell.Y] = arrow.Id;
            }
        }

        public bool Contains(int id) => id >= 0 && id < _present.Length && _present[id];

        /// <summary>Empty cells in front of the head, up to the first blocker or the board edge.</summary>
        public int ClearDistance(int id) => Look(id, out _);

        public bool CanExit(int id)
        {
            if (!Contains(id)) return false;
            Look(id, out bool blocked);
            return !blocked;
        }

        public void Remove(int id)
        {
            if (!Contains(id)) return;
            _present[id] = false;
            Remaining--;
            foreach (var cell in Level.Arrows[id].Cells) _occupant[cell.X, cell.Y] = Empty;
        }

        public IReadOnlyList<int> ExitableArrows()
        {
            var result = new List<int>();
            for (int id = 0; id < _present.Length; id++)
                if (CanExit(id)) result.Add(id);
            return result;
        }

        int Look(int id, out bool blocked)
        {
            var arrow = Level.Arrows[id];
            int distance = 0;
            for (var cell = arrow.Head.Step(arrow.Heading); Level.Contains(cell); cell = cell.Step(arrow.Heading))
            {
                if (_occupant[cell.X, cell.Y] != Empty)
                {
                    blocked = true;
                    return distance;
                }
                distance++;
            }
            blocked = false;
            return distance;
        }
    }
}
