using System;
using System.IO;
using System.Linq;
using MazeOut.Core;
using MazeOut.Game;
using UnityEditor;

namespace MazeOut.Editor
{
    /// <summary>Level files on disk, as the editor tools read, write and play them.</summary>
    public static class LevelFiles
    {
        public const string Folder = "Assets/_Project/Resources/" + LevelCatalog.Folder;

        public static string PathOf(int number) => $"{Folder}/level_{number:00}.json";

        /// <summary>Same order as the game.</summary>
        public static string[] All() => In(Folder);

        public static string[] In(string folder) => Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.json").Select(path => path.Replace('\\', '/')).OrderBy(Path.GetFileNameWithoutExtension, StringComparer.Ordinal).ToArray()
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

        /// <summary>Tries a level out in the game, also one that is not saved yet.</summary>
        public static void Play(LevelData data)
        {
            if (EditorApplication.isPlaying)
            {
                UnityEngine.Object.FindAnyObjectByType<GameController>()?.Load(LevelFactory.Create(data));
                return;
            }
            LevelPreview.Set(data);
            EditorApplication.EnterPlaymode();
        }
    }
}
