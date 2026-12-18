using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MazeOut.Editor
{
    /// <summary>
    /// Checks a folder of levels without opening a window, for build servers:
    /// Unity -batchmode -projectPath . -executeMethod MazeOut.Editor.LevelCheckCommand.Run [-levels folder] [-report file.csv]
    /// The exit code is 0 when every level is good, 1 when one is not, and 2 when there was nothing to check.
    /// </summary>
    public static class LevelCheckCommand
    {
        public static void Run()
        {
            int code;
            try
            {
                code = Check(Argument("-levels") ?? LevelFiles.Folder, Argument("-report"), Debug.Log);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                code = 2;
            }
            EditorApplication.Exit(code);
        }

        public static int Check(string folder, string reportPath, Action<string> print)
        {
            var paths = LevelFiles.In(folder);
            if (paths.Length == 0)
            {
                print($"No level files in {folder}");
                return 2;
            }

            var checks = LevelCheck.ReadAll(paths);
            var bad = checks.Where(check => !check.IsGood).ToArray();
            foreach (var check in bad) print($"{check.Name}: {check.Problem}");
            print($"{checks.Count} levels checked, {bad.Length} with problems");
            if (reportPath != null) File.WriteAllText(reportPath, LevelCheck.ToCsv(checks));
            return bad.Length == 0 ? 0 : 1;
        }

        static string Argument(string name)
        {
            var arguments = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(arguments, name);
            return at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : null;
        }
    }
}
