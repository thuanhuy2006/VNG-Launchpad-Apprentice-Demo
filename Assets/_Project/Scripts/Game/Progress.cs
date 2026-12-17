using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Remembers on the player's device which level they reached. On the web that is the browser's own storage.</summary>
    public static class Progress
    {
        public const int NoLevel = 0;
        public const string DefaultKey = "mazeout.level";

        /// <summary>Tests use their own, so they never touch real progress.</summary>
        internal static string Key = DefaultKey;

        /// <summary>The level to continue with, or <see cref="NoLevel"/> for a new game and after the last level.</summary>
        public static int LevelToOpen(int levelCount)
        {
            int level = PlayerPrefs.GetInt(Key, NoLevel);
            return level >= 1 && level <= levelCount ? level : NoLevel;
        }

        public static void Save(int level)
        {
            PlayerPrefs.SetInt(Key, level);
            // At once: a browser tab can close without any warning.
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
