using System;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Reads and writes level files.</summary>
    public static class LevelJson
    {
        public static string Write(LevelData data) => JsonUtility.ToJson(data, true) + "\n";

        public static LevelData Read(string json)
        {
            LevelData data;
            try
            {
                data = JsonUtility.FromJson<LevelData>(json);
            }
            catch (ArgumentException error)
            {
                throw new FormatException($"not valid JSON: {error.Message}");
            }
            if (data == null) throw new FormatException("the file is empty");
            // JsonUtility fills in a default recipe when the file has none.
            if (!json.Contains("\"recipe\"")) data.recipe = null;
            return data;
        }
    }
}
