using System.Collections.Generic;

namespace MazeOut.Core
{
    /// <summary>Names of the extra rules a level file may ask for.</summary>
    public static class Mechanics
    {
        /// <summary>One-way portals: arrows fly into an entrance and on out of its exit. See <see cref="Portal"/>.</summary>
        public const string Portals = "portals";

        public static readonly IReadOnlyList<string> Known = new[] { Portals };
    }
}
