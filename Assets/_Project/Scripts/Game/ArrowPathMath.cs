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

        /// <summary>
        /// Like <see cref="Slice"/>, for a path that jumps from one portal to another. jumpBefore[i] means
        /// the step into point i is a jump: it has no length and is not drawn, so the slice falls apart there.
        /// </summary>
        public static void SliceRuns(IReadOnlyList<Vector2> path, IReadOnlyList<bool> jumpBefore, float from, float to, List<List<Vector2>> runs)
        {
            foreach (var run in runs) run.Clear();
            int count = 0;
            List<Vector2> current = null;
            float start = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                if (jumpBefore[i])
                {
                    current = null;
                    continue;
                }
                float length = Vector2.Distance(path[i - 1], path[i]);
                float end = start + length;
                if (end > from && start < to && length > 0f)
                {
                    if (current == null)
                    {
                        if (runs.Count <= count) runs.Add(new List<Vector2>());
                        current = runs[count++];
                        current.Add(Vector2.Lerp(path[i - 1], path[i], (from - start) / length));
                    }
                    current.Add(Vector2.Lerp(path[i - 1], path[i], (to - start) / length));
                }
                start = end;
            }
            runs.RemoveRange(count, runs.Count - count);
        }

        /// <summary>The point at a distance along the path, and the way the path runs there.</summary>
        public static Vector2 PointAt(IReadOnlyList<Vector2> path, IReadOnlyList<bool> jumpBefore, float distance, out Vector2 direction)
        {
            float start = 0f;
            direction = Vector2.up;
            for (int i = 1; i < path.Count; i++)
            {
                if (jumpBefore[i]) continue;
                float length = Vector2.Distance(path[i - 1], path[i]);
                if (length <= 0f) continue;
                direction = (path[i] - path[i - 1]) / length;
                if (distance <= start + length || i == path.Count - 1)
                    return path[i - 1] + direction * (distance - start);
                start += length;
            }
            return path[path.Count - 1];
        }

        public static float Length(IReadOnlyList<Vector2> path, IReadOnlyList<bool> jumpBefore)
        {
            float length = 0f;
            for (int i = 1; i < path.Count; i++)
                if (!jumpBefore[i]) length += Vector2.Distance(path[i - 1], path[i]);
            return length;
        }
    }
}
