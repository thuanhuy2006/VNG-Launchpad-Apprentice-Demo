using System;
using System.Collections.Generic;
using System.Linq;

namespace MazeOut.Core
{
    /// <summary>Checks a level file's data and turns it into a playable level.</summary>
    public static class LevelFactory
    {
        public static Level Create(LevelData data)
        {
            if (data.width < 1 || data.height < 1) throw new FormatException("'width' and 'height' must be greater than zero");
            if (data.timeSeconds < 1) throw new FormatException("'timeSeconds' must be greater than zero");
            if (data.arrows == null || data.arrows.Length == 0) throw new FormatException("'arrows' is missing or empty");
            var mechanics = data.mechanics ?? Array.Empty<string>();
            foreach (string mechanic in mechanics) CheckMechanic(mechanic);
            var portalData = data.portals ?? Array.Empty<PortalData>();
            if (portalData.Length > 0 && Array.IndexOf(mechanics, Mechanics.Portals) < 0)
                throw new FormatException($"'portals' needs \"{Mechanics.Portals}\" in 'mechanics'");

            var shape = BoardShape.Parse(data.shape, data.width, data.height);
            var arrows = new List<Arrow>();
            var taken = new HashSet<Cell>();
            var crossed = new HashSet<Cell>();
            foreach (var arrow in data.arrows)
                arrows.Add(CreateArrow(arrows.Count, arrow, shape, taken, crossed));
            var level = new Level(data.width, data.height, data.timeSeconds, arrows, shape, CreatePortals(portalData, data.width, data.height, taken));
            foreach (var arrow in arrows)
                if (PointsAtItself(level, arrow))
                    throw new FormatException($"arrow {arrow.Id + 1} (x {data.arrows[arrow.Id].x}, y {data.arrows[arrow.Id].y}): points at its own body");
            return level;
        }

        // Follows the way out, through portals too, and looks for the arrow's own cells and diagonals.
        static bool PointsAtItself(Level level, Arrow arrow)
        {
            var steps = new List<FlightStep>();
            level.PortalLayout.Trace(arrow.Head, arrow.Heading, (portal, used) => used < level.Portals[portal].Uses, steps, new List<Cell>(), new List<int>());
            var squares = new HashSet<Cell>();
            for (int i = 1; i < arrow.Cells.Count; i++)
                if (arrow.Cells[i].X != arrow.Cells[i - 1].X && arrow.Cells[i].Y != arrow.Cells[i - 1].Y)
                    squares.Add(Cell.SquareBetween(arrow.Cells[i - 1], arrow.Cells[i]));
            foreach (var step in steps)
            {
                if (arrow.Cells.Contains(step.Cell)) return true;
                if (step.Way.IsDiagonal() && squares.Contains(Cell.SquareBetween(step.From, step.Cell))) return true;
            }
            return false;
        }

        /// <summary>Exits come first in each group, then the entrances that lead to them.</summary>
        public static List<Portal> CreatePortals(PortalData[] exits, int width, int height, HashSet<Cell> taken)
        {
            var portals = new List<Portal>();

            Direction Mouth(string text, string where, bool straightOnly)
            {
                if (string.IsNullOrEmpty(text) || text.Length != 1 || !DirectionExtensions.TryParse(text[0], out var mouth))
                    throw new FormatException($"{where}: unknown mouth '{text}', expected U, D, L, R or a diagonal Q, E, Z, C");
                if (straightOnly && mouth.IsDiagonal()) throw new FormatException($"{where}: an exit's mouth must be straight: U, D, L or R");
                return mouth;
            }

            Cell Claim(int x, int y, string where)
            {
                var cell = new Cell(x, y);
                if (x < 0 || y < 0 || x >= width || y >= height) throw new FormatException($"{where}: {cell} is outside the board");
                if (!taken.Add(cell)) throw new FormatException($"{where}: cell {cell} is already occupied");
                return cell;
            }

            for (int group = 0; group < exits.Length; group++)
            {
                var exit = exits[group];
                string where = $"portal exit {group + 1} (x {exit.x}, y {exit.y})";
                int exitId = portals.Count;
                portals.Add(new Portal(exitId, Claim(exit.x, exit.y, where), Mouth(exit.mouth, where, true), exitId, 0, group));
                var entrances = exit.entrances ?? Array.Empty<EntranceData>();
                if (entrances.Length == 0) throw new FormatException($"{where}: has no entrances");
                foreach (var entrance in entrances)
                {
                    where = $"portal entrance (x {entrance.x}, y {entrance.y})";
                    if (entrance.uses < 1) throw new FormatException($"{where}: 'uses' must be at least 1");
                    portals.Add(new Portal(portals.Count, Claim(entrance.x, entrance.y, where), Mouth(entrance.mouth, where, false), exitId, entrance.uses, group));
                }
            }
            return portals;
        }

        public static void CheckMechanic(string mechanic)
        {
            foreach (string known in Mechanics.Known)
                if (known == mechanic) return;
            throw new FormatException($"unknown mechanic '{mechanic}'");
        }

        static Arrow CreateArrow(int id, ArrowData data, BoardShape shape, HashSet<Cell> taken, HashSet<Cell> crossed)
        {
            FormatException Error(string message) => new($"arrow {id + 1} (x {data.x}, y {data.y}): {message}");

            void Claim(Cell c)
            {
                if (!shape.Contains(c)) throw Error($"leaves the board at {c}");
                if (!taken.Add(c)) throw Error($"cell {c} is already occupied");
            }

            if (string.IsNullOrEmpty(data.moves)) throw Error("'moves' is missing or empty");

            var cell = new Cell(data.x, data.y);
            var heading = Direction.Up;
            var cells = new List<Cell> { cell };
            Claim(cell);
            foreach (char move in data.moves)
            {
                if (!DirectionExtensions.TryParse(move, out heading))
                    throw Error($"unknown move '{move}', expected U, D, L, R or a diagonal Q, E, Z, C");
                var next = cell.Step(heading);
                Claim(next);
                if (heading.IsDiagonal())
                {
                    var square = Cell.SquareBetween(cell, next);
                    if (!crossed.Add(square)) throw Error($"diagonal from {cell} to {next} crosses an arrow");
                }
                cell = next;
                cells.Add(cell);
            }

            return new Arrow(id, cells, heading);
        }
    }
}
