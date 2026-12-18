using MazeOut.Game;
using UnityEditor;
using UnityEngine;
using Progress = MazeOut.Game.Progress;

namespace MazeOut.Editor
{
    static class ProgressMenu
    {
        [MenuItem("MazeOut/Clear Saved Progress")]
        static void Clear()
        {
            Progress.Clear();
            Debug.Log("Saved progress cleared. The next game starts from the first level.");
        }

        // A running game would write its progress again with the next move.
        [MenuItem("MazeOut/Clear Saved Progress", true)]
        static bool CanClear() => !EditorApplication.isPlaying;
    }
}
