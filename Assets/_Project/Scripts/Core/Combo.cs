using System;

namespace MazeOut.Core
{
    /// <summary>Counts arrows released in quick succession. Each one restarts the clock.</summary>
    public sealed class Combo
    {
        readonly float _window;
        float _seconds;

        /// <param name="window">Seconds allowed between two arrows.</param>
        public Combo(float window) => _window = window;

        public int Count { get; private set; }

        /// <summary>Share of the time left to continue, from 1 down to 0.</summary>
        public float TimeLeft => Count == 0 ? 0f : _seconds / _window;

        public void Hit()
        {
            Count++;
            _seconds = _window;
        }

        public void Break()
        {
            Count = 0;
            _seconds = 0f;
        }

        public void Tick(float seconds)
        {
            if (Count == 0) return;
            _seconds = Math.Max(0f, _seconds - seconds);
            if (_seconds <= 0f) Break();
        }
    }
}
