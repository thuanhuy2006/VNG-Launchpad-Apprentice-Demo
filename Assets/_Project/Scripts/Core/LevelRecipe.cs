using System;

namespace MazeOut.Core
{
    /// <summary>The knobs of the level generator. The same recipe and seed always give the same board.</summary>
    [Serializable]
    public sealed class LevelRecipe
    {
        public const int MinSize = 3;
        public const int MaxWidth = 30;
        public const int MaxHeight = 40;

        public int width = 7;
        public int height = 9;
        public int timeSeconds = 180;
        public int arrows = 10;
        /// <summary>0 to 100. How much arrows block each other.</summary>
        public int difficulty = 30;
        /// <summary>0 to 100. How twisted the arrows are.</summary>
        public int complexity = 40;
        /// <summary>0 to 100. Share of diagonal moves.</summary>
        public int diagonals;
        /// <summary>0 to 100. Share of cells covered by arrows.</summary>
        public int fill = 75;
        public string[] mechanics = Array.Empty<string>();
        public int seed = 1;

        public double TurnChance => 0.1 + 0.5 * complexity / 100.0;
        /// <summary>The β of the softmax that picks where the next arrow goes.</summary>
        public double BlockBias => 8.0 * difficulty / 100.0;
        /// <summary>
        /// Chance that the simulated player makes at most two mistakes. Mistakes are treated as a
        /// Poisson variable whose mean grows with the number of arrows and the share that is blocked.
        /// </summary>
        public double TargetWinRate
        {
            get
            {
                // Ways out are longer on big boards, so even the easiest ones have many blocked arrows.
                double easiest = 0.5 * arrows / (arrows + 15.0);
                double blockedShare = easiest + (0.75 - easiest) * difficulty / 100.0;
                double mistakes = DifficultyMeter.DefaultGuessChance * arrows * blockedShare;
                return Math.Exp(-mistakes) * (1.0 + mistakes + mistakes * mistakes / 2.0);
            }
        }
        /// <summary>Rounds needed when every free arrow leaves at once. Grows slower than the number of arrows.</summary>
        public int TargetLayers =>
            1 + (int)Math.Round(arrows * (0.1 + 0.17 * difficulty / 100.0) * (1.0 + 10.0 / (arrows + 10.0)));

        /// <summary>How many arrows fit. The shortest arrow covers two cells.</summary>
        public int MaxArrows => Math.Max(1, width * height * fill / 200);

        public LevelRecipe Clone()
        {
            var copy = (LevelRecipe)MemberwiseClone();
            copy.mechanics = (string[])mechanics.Clone();
            return copy;
        }

        public void Validate()
        {
            Check(nameof(width), width, MinSize, MaxWidth);
            Check(nameof(height), height, MinSize, MaxHeight);
            Check(nameof(timeSeconds), timeSeconds, 1, 3600);
            Check(nameof(difficulty), difficulty, 0, 100);
            Check(nameof(complexity), complexity, 0, 100);
            Check(nameof(diagonals), diagonals, 0, 100);
            Check(nameof(fill), fill, 10, 100);
            Check(nameof(arrows), arrows, 1, MaxArrows);
            foreach (string mechanic in mechanics) LevelFactory.CheckMechanic(mechanic);
        }

        static void Check(string name, int value, int min, int max)
        {
            if (value < min || value > max)
                throw new ArgumentException($"{name} is {value}, but must be between {min} and {max}");
        }
    }
}
