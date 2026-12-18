namespace MazeOut.Core
{
    /// <summary>Repeatable random numbers (SplitMix64), identical on every platform.</summary>
    public sealed class Rng
    {
        ulong _state;

        public Rng(int seed) => _state = (ulong)seed;

        /// <summary>At least 0 and less than 1.</summary>
        public double NextDouble() => (NextBits() >> 11) * (1.0 / (1UL << 53));

        /// <summary>At least 0 and less than <paramref name="max"/>.</summary>
        public int Next(int max) => (int)(NextDouble() * max);

        public bool Chance(double probability) => NextDouble() < probability;

        ulong NextBits()
        {
            unchecked
            {
                ulong z = _state += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
