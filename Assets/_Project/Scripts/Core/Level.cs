using System.Collections.Generic;

namespace MazeOut.Core
{
    public sealed class Arrow
    {
        public int Id { get; }
        /// <summary>Occupied cells, tail first and head last.</summary>
        public IReadOnlyList<Cell> Cells { get; }
        public Direction Heading { get; }
        public Cell Head => Cells[Cells.Count - 1];

        public Arrow(int id, IReadOnlyList<Cell> cells, Direction heading)
        {
            Id = id;
            Cells = cells;
            Heading = heading;
        }
    }

    public sealed class Level
    {
        public int Width { get; }
        public int Height { get; }
        public int TimeSeconds { get; }
        /// <summary>An arrow's Id is its index in this list.</summary>
        public IReadOnlyList<Arrow> Arrows { get; }
        /// <summary>The cells arrows can stand on.</summary>
        public BoardShape Shape { get; }
        /// <summary>A portal's Id is its index in this list.</summary>
        public IReadOnlyList<Portal> Portals => PortalLayout.Portals;
        public PortalLayout PortalLayout { get; }

        public Level(int width, int height, int timeSeconds, IReadOnlyList<Arrow> arrows, BoardShape shape, IReadOnlyList<Portal> portals = null)
        {
            PortalLayout = new PortalLayout(width, height, portals ?? System.Array.Empty<Portal>());
            Width = width;
            Height = height;
            TimeSeconds = timeSeconds;
            Arrows = arrows;
            Shape = shape;
        }

        /// <summary>Also true for gaps in the shape, which arrows fly across.</summary>
        public bool Contains(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;
    }
}
