using System;
using System.Collections.Generic;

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
            return new Level(data.width, data.height, data.timeSeconds, arrows, shape, CreatePortals(portalData, data.width, data.height, taken));
        }

        static List<Portal> CreatePortals(PortalData[] exits, int width, int height, HashSet<Cell> taken)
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

            bool Inside(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < shape.Width && c.Y < shape.Height;

            void Claim(Cell c)
            {
                if (!shape.Contains(c)) throw Error($"leaves the board at {c}");
                if (!taken.Add(c)) throw Error($"cell {c} is already occupied");
            }

            if (string.IsNullOrEmpty(data.moves)) throw Error("'moves' is missing or empty");

            var cell = new Cell(data.x, data.y);
            var heading = Direction.Up;
            var cells = new List<Cell> { cell };
            var ownSquares = new HashSet<Cell>();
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
                    ownSquares.Add(square);
                }
                cell = next;
                cells.Add(cell);
            }

            for (Cell from = cell, ahead = cell.Step(heading); Inside(ahead); from = ahead, ahead = ahead.Step(heading))
                if (cells.Contains(ahead) || heading.IsDiagonal() && ownSquares.Contains(Cell.SquareBetween(from, ahead)))
                    throw Error("points at its own body");

            return new Arrow(id, cells, heading);
        }
    }
}
