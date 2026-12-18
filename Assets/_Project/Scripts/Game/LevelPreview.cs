using MazeOut.Core;

namespace MazeOut.Game
{
    /// <summary>Lets the level generator window play a board that has not been saved yet.</summary>
    public static class LevelPreview
    {
#if UNITY_EDITOR
        const string Key = "MazeOut.LevelPreview";

        public static void Set(LevelData data) => UnityEditor.SessionState.SetString(Key, LevelJson.Write(data));
#endif

        /// <summary>The board to try out, only once, or null to play the level files.</summary>
        public static Level Take()
        {
#if UNITY_EDITOR
            string json = UnityEditor.SessionState.GetString(Key, "");
            UnityEditor.SessionState.EraseString(Key);
            if (json != "") return LevelFactory.Create(LevelJson.Read(json));
#endif
            return null;
        }
    }
}
