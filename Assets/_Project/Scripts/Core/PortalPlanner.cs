using System;
using System.Collections.Generic;
using System.Linq;

namespace MazeOut.Core
{
    /// <summary>
    /// Places the portals of a recipe before the arrows, so that the generator can lay the arrows around them,
    /// and afterwards gives every entrance as many uses as arrows fly through it.
    /// </summary>
    public static class PortalPlanner
    {
        const int TriesPerPortal = 60;

        /// <summary>Where the portals go, with one use each for now. Empty when the recipe has none.</summary>
        public static PortalData[] Place(LevelRecipe recipe, Rng rng)
        {
            if (recipe.portals == 0) return Array.Empty<PortalData>();
            var free = new HashSet<Cell>(recipe.CellsLeft().Cells());
            var allowed = new HashSet<Cell>(free);
            var exits = new List<PortalData>();
            for (int i = 0; i < recipe.portals; i++)
            {
                if (!TryTake(free, allowed, rng, out var at)) break;
                var entrance = new EntranceData { x = at.X, y = at.Y, mouth = RandomMouth(recipe.diagonals > 0 && rng.Chance(recipe.diagonals / 100.0), rng) };

                PortalData exit;
                if (exits.Count > 0 && rng.Chance(recipe.sharedExits / 100.0)) exit = exits[rng.Next(exits.Count)];
                else
                {
                    if (!TryTake(free, allowed, rng, out var exitAt)) break;
                    exit = new PortalData { x = exitAt.X, y = exitAt.Y, mouth = RandomMouth(false, rng), entrances = Array.Empty<EntranceData>() };
                    exits.Add(exit);
                }
                exit.entrances = exit.entrances.Append(entrance).ToArray();
            }
            exits.RemoveAll(exit => exit.entrances.Length == 0);
            TurnMouths(exits, recipe, free, rng);
            return exits.ToArray();
        }

        // Now that every portal has its cell: an exit opens towards a way out with no portal on it, and
        // an entrance towards two free cells, where the generator puts the arrow that flies into it.
        static void TurnMouths(List<PortalData> exits, LevelRecipe recipe, HashSet<Cell> free, Rng rng)
        {
            var portals = CellsOf(exits.ToArray());
            bool Inside(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < recipe.width && cell.Y < recipe.height;

            bool ClearWayOut(Cell from, Direction way)
            {
                for (var cell = from.Step(way); Inside(cell); cell = cell.Step(way))
                    if (portals.Contains(cell)) return false;
                return true;
            }

            string Pick(string current, IEnumerable<Direction> options)
            {
                var good = options.ToList();
                return good.Count == 0 ? current : good[rng.Next(good.Count)].ToLetter().ToString();
            }

            // The two cells of each aimed arrow. They must not overlap, nor lie on the way out of
            // their own exit, or the arrow would fly into itself.
            var fronts = new HashSet<Cell>();
            foreach (var exit in exits)
            {
                var at = new Cell(exit.x, exit.y);
                exit.mouth = Pick(exit.mouth, Straight(false).Where(way => ClearWayOut(at, way)));
                DirectionExtensions.TryParse(exit.mouth[0], out var exitWay);
                var wayOut = new HashSet<Cell>();
                for (var cell = at.Step(exitWay); Inside(cell); cell = cell.Step(exitWay)) wayOut.Add(cell);

                bool Usable(Cell cell) => free.Contains(cell) && !fronts.Contains(cell) && !wayOut.Contains(cell);
                foreach (var entrance in exit.entrances)
                {
                    var cell = new Cell(entrance.x, entrance.y);
                    DirectionExtensions.TryParse(entrance.mouth[0], out var mouth);
                    entrance.mouth = Pick(entrance.mouth, Straight(mouth.IsDiagonal())
                        .Where(way => Usable(cell.Step(way)) && Usable(cell.Step(way).Step(way))));
                    DirectionExtensions.TryParse(entrance.mouth[0], out mouth);
                    fronts.Add(cell.Step(mouth));
                    fronts.Add(cell.Step(mouth).Step(mouth));
                }
            }
        }

        static IEnumerable<Direction> Straight(bool diagonal)
        {
            var first = diagonal ? Direction.UpLeft : Direction.Up;
            for (int i = 0; i < 4; i++) yield return first + i;
        }

        public static HashSet<Cell> CellsOf(PortalData[] exits)
        {
            var cells = new HashSet<Cell>();
            foreach (var exit in exits)
            {
                cells.Add(new Cell(exit.x, exit.y));
                foreach (var entrance in exit.entrances) cells.Add(new Cell(entrance.x, entrance.y));
            }
            return cells;
        }

        /// <summary>
        /// Gives every entrance exactly as many uses as arrows fly through it. False when an entrance has
        /// no arrow at all: a portal nobody uses would only confuse the player.
        /// </summary>
        public static bool SetUses(LevelData data)
        {
            if (data.portals.Length == 0) return true;
            foreach (var exit in data.portals)
                foreach (var entrance in exit.entrances) entrance.uses = data.arrows.Length;

            var level = LevelFactory.Create(data);
            var needed = new int[level.Portals.Count];
            var board = new Board(level);
            foreach (var arrow in level.Arrows)
                foreach (int entrance in board.Fly(arrow.Id, throughArrows: true).Entrances) needed[entrance]++;

            foreach (var portal in level.Portals)
            {
                if (portal.IsExit) continue;
                if (needed[portal.Id] == 0) return false;
                FindEntrance(data, portal.Cell).uses = needed[portal.Id];
            }
            return true;
        }

        static EntranceData FindEntrance(LevelData data, Cell cell)
        {
            foreach (var exit in data.portals)
                foreach (var entrance in exit.entrances)
                    if (entrance.x == cell.X && entrance.y == cell.Y) return entrance;
            throw new InvalidOperationException($"no entrance at {cell}");
        }

        // Keeps portals apart, so that a portal never sits right next to another one, and never leaves a
        // cell without a free neighbour, where no arrow could fit.
        static bool TryTake(HashSet<Cell> free, HashSet<Cell> allowed, Rng rng, out Cell taken)
        {
            var cells = allowed.OrderBy(cell => cell.X).ThenBy(cell => cell.Y).ToList();
            for (int i = 0; i < TriesPerPortal && cells.Count > 0; i++)
            {
                var cell = cells[rng.Next(cells.Count)];
                free.Remove(cell);
                if (Around(cell, false).Where(free.Contains).All(neighbour => Around(neighbour, false).Any(free.Contains)))
                {
                    allowed.Remove(cell);
                    foreach (var neighbour in Around(cell, true)) allowed.Remove(neighbour);
                    taken = cell;
                    return true;
                }
                free.Add(cell);
            }
            taken = default;
            return false;
        }

        static IEnumerable<Cell> Around(Cell cell, bool diagonals)
        {
            for (var direction = Direction.Up; direction <= Direction.DownRight; direction++)
                if (diagonals || !direction.IsDiagonal()) yield return cell.Step(direction);
        }

        static string RandomMouth(bool diagonal, Rng rng) =>
            ((diagonal ? Direction.UpLeft : Direction.Up) + rng.Next(4)).ToLetter().ToString();
    }
}
