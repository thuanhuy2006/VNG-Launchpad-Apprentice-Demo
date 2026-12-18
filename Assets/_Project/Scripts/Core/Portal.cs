using System;
using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>
    /// One cell of a one-way portal. An arrow that flies into an entrance through its mouth comes out of
    /// the exit, heading the way the exit's mouth opens. Every other way into a portal is a wall, and so
    /// is an entrance with no uses left. Several entrances may lead to one exit.
    /// </summary>
    public sealed class Portal
    {
        public int Id { get; }
        public Cell Cell { get; }
        /// <summary>The open side. An entrance takes arrows heading the other way; an exit sends them this way.</summary>
        public Direction Mouth { get; }
        public bool IsExit => Exit == Id;
        /// <summary>The exit this entrance leads to. An exit points at itself.</summary>
        public int Exit { get; }
        /// <summary>How many arrows can go through this entrance. 0 for an exit.</summary>
        public int Uses { get; }
        /// <summary>Counts the exits from 0. An exit and its entrances share it, and with it a colour.</summary>
        public int Group { get; }

        public Portal(int id, Cell cell, Direction mouth, int exit, int uses, int group)
        {
            Id = id;
            Cell = cell;
            Mouth = mouth;
            Exit = exit;
            Uses = uses;
            Group = group;
        }

        /// <summary>True for an entrance whose mouth faces an arrow heading this way.</summary>
        public bool Takes(Direction heading) =>
            !IsExit && heading.StepX() == -Mouth.StepX() && heading.StepY() == -Mouth.StepY();
    }

    /// <summary>One straight stretch of a flight.</summary>
    public readonly struct Leg
    {
        /// <summary>The arrow head, or the exit the arrow came out of.</summary>
        public readonly Cell From;
        public readonly Direction Way;
        /// <summary>
        /// Steps to the end of the stretch: to the entrance taken, to the first cell off the board,
        /// or to the last free cell before whatever is in the way.
        /// </summary>
        public readonly int Steps;

        public Leg(Cell from, Direction way, int steps)
        {
            From = from;
            Way = way;
            Steps = steps;
        }

        public Cell End => new(From.X + Way.StepX() * Steps, From.Y + Way.StepY() * Steps);
        public float Length => Steps * Way.StepLength();
    }

    /// <summary>Where an arrow would fly, and what stops it.</summary>
    public sealed class Flight
    {
        public IReadOnlyList<Leg> Legs { get; }
        /// <summary>The arrow in the way, <see cref="Board.Wall"/> for a portal, or <see cref="Board.None"/> when it leaves.</summary>
        public int Blocker { get; }
        /// <summary>The blocker's body cuts the way between two cells rather than on one.</summary>
        public bool Crossing { get; }
        /// <summary>Entrances the arrow goes through, in order.</summary>
        public IReadOnlyList<int> Entrances { get; }

        public Flight(IReadOnlyList<Leg> legs, int blocker, bool crossing, IReadOnlyList<int> entrances)
        {
            Legs = legs;
            Blocker = blocker;
            Crossing = crossing;
            Entrances = entrances;
        }

        public bool IsFree => Blocker == Board.None;
        public Leg Last => Legs[Legs.Count - 1];

        /// <summary>From the head to the centre line of the blocker, where one unit is one cell side.</summary>
        public float DistanceToBlocker
        {
            get
            {
                float distance = 0f;
                foreach (var leg in Legs) distance += leg.Length;
                return distance + (Crossing ? 0.5f : 1f) * Last.Way.StepLength();
            }
        }
    }

    /// <summary>One cell a flight passes over. Portals are not included.</summary>
    public readonly struct FlightStep
    {
        /// <summary>The cell before, for the square a diagonal crosses.</summary>
        public readonly Cell From;
        public readonly Cell Cell;
        public readonly Direction Way;
        public readonly int Leg;

        public FlightStep(Cell from, Cell cell, Direction way, int leg)
        {
            From = from;
            Cell = cell;
            Way = way;
            Leg = leg;
        }
    }

    /// <summary>The portals of a board, and how flights pass through them.</summary>
    public sealed class PortalLayout
    {
        public const int NoPortal = -1;

        readonly int[,] _at;
        readonly int _width, _height;

        public IReadOnlyList<Portal> Portals { get; }
        public int GroupCount { get; }

        public PortalLayout(int width, int height, IReadOnlyList<Portal> portals)
        {
            _width = width;
            _height = height;
            Portals = portals;
            _at = new int[width, height];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    _at[x, y] = NoPortal;
            foreach (var portal in portals)
            {
                _at[portal.Cell.X, portal.Cell.Y] = portal.Id;
                GroupCount = Math.Max(GroupCount, portal.Group + 1);
            }
        }

        public bool Inside(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < _width && cell.Y < _height;

        public int At(Cell cell) => Inside(cell) ? _at[cell.X, cell.Y] : NoPortal;

        /// <summary>
        /// Follows a flight from the head until it leaves the board or meets a portal it cannot enter,
        /// and lists the cells it passes. Arrows are not looked at: the caller stops where one stands.
        /// </summary>
        /// <param name="mayEnter">Gets the entrance and how often this flight went through it already.</param>
        /// <returns>True when the flight leaves the board, false when a portal stops it.</returns>
        public bool Trace(Cell head, Direction heading, Func<int, int, bool> mayEnter, List<FlightStep> steps, List<Cell> legStarts, List<int> entrances)
        {
            steps.Clear();
            legStarts.Clear();
            entrances.Clear();
            legStarts.Add(head);
            var from = head;
            var way = heading;
            while (true)
            {
                var cell = from.Step(way);
                if (!Inside(cell)) return true;
                int id = _at[cell.X, cell.Y];
                if (id == NoPortal)
                {
                    steps.Add(new FlightStep(from, cell, way, legStarts.Count - 1));
                    from = cell;
                    continue;
                }
                var portal = Portals[id];
                int used = 0;
                foreach (int entrance in entrances)
                    if (entrance == id) used++;
                if (!portal.Takes(way) || !mayEnter(id, used)) return false;

                entrances.Add(id);
                var exit = Portals[portal.Exit];
                from = exit.Cell;
                way = exit.Mouth;
                legStarts.Add(from);
            }
        }
    }
}
