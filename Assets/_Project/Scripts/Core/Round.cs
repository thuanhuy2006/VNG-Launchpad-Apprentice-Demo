using System;

namespace MazeOut.Core
{
    public enum RoundState { Playing, Won, OutOfLives, OutOfTime }

    /// <summary>
    /// One try at a board: the hearts and the time left. A blocked arrow costs a heart. The try is lost when the
    /// hearts or the time run out, and nothing changes once it is over.
    /// </summary>
    public sealed class Round
    {
        public const int StartingLives = 3;

        /// <param name="seconds">Time allowed for the whole board.</param>
        public Round(float seconds, int lives = StartingLives)
        {
            if (seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(seconds), "The time must be greater than zero.");
            if (lives < 1) throw new ArgumentOutOfRangeException(nameof(lives), "There must be at least one heart.");
            Seconds = TimeLeft = seconds;
            MaxLives = Lives = lives;
        }

        public float Seconds { get; }
        public float TimeLeft { get; private set; }
        public int MaxLives { get; }
        public int Lives { get; private set; }
        public RoundState State { get; private set; }

        public bool IsPlaying => State == RoundState.Playing;
        public bool IsLost => State == RoundState.OutOfLives || State == RoundState.OutOfTime;

        /// <summary>Runs the clock down.</summary>
        /// <returns>True when this ran out the time and so ended the try.</returns>
        public bool Tick(float seconds)
        {
            if (!IsPlaying || seconds <= 0f) return false;
            TimeLeft = Math.Max(0f, TimeLeft - seconds);
            if (TimeLeft > 0f) return false;
            State = RoundState.OutOfTime;
            return true;
        }

        /// <summary>A blocked arrow: one heart less.</summary>
        /// <returns>True when that was the last heart and so ended the try.</returns>
        public bool Miss()
        {
            if (!IsPlaying) return false;
            Lives--;
            if (Lives > 0) return false;
            State = RoundState.OutOfLives;
            return true;
        }

        /// <summary>The board is clear: the clock stops.</summary>
        public void Win()
        {
            if (IsPlaying) State = RoundState.Won;
        }
    }
}
