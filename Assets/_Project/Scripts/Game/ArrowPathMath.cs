using System.Collections.Generic;
using UnityEngine;

namespace MazeOut.Game
{
    public static class ArrowPathMath
    {
        /// <summary>Copies the part of the path between two distances along it, keeping the corners.</summary>
        public static void Slice(IReadOnlyList<Vector2> path, float from, float to, List<Vector2> result)
        {
            result.Clear();
            float start = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                float length = Vector2.Distance(path[i - 1], path[i]);
                float end = start + length;
                if (end > from && start < to)
                {
                    if (result.Count == 0)
                        result.Add(Vector2.Lerp(path[i - 1], path[i], (from - start) / length));
                    result.Add(Vector2.Lerp(path[i - 1], path[i], (to - start) / length));
                }
                start = end;
            }
        }
    }
}
