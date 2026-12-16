using System;
using System.IO;
using System.Linq;
using MazeOut.Core;
using MazeOut.Game;
using UnityEditor;

namespace MazeOut.Editor
{
    /// <summary>Level files on disk, as the generator window reads and writes them.</summary>
    public static class LevelFiles
    {
        const string Folder = "Assets/_Project/Resources/" + LevelCatalog.Folder;

        public static string PathOf(int number) => $"{Folder}/level_{number:00}.json";

        /// <summary>Same order as the game.</summary>
        public static string[] All() => Directory.Exists(Folder)
            ? Directory.GetFiles(Folder, "*.json").Select(path => path.Replace('\\', '/')).OrderBy(Path.GetFileNameWithoutExtension, StringComparer.Ordinal).ToArray()
            : Array.Empty<string>();

        public static int NextFreeNumber()
        {
            int number = 1;
            while (File.Exists(PathOf(number))) number++;
            return number;
        }

        public static LevelData Read(string path) => LevelJson.Read(File.ReadAllText(path));

        public static void Save(LevelData data, int number)
        {
            LevelFactory.Create(data);
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathOf(number), LevelJson.Write(data));
            AssetDatabase.ImportAsset(PathOf(number));
        }
    }
}
