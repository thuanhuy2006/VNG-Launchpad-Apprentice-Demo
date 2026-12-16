using MazeOut.Core;
using UnityEditor;
using UnityEngine;

namespace MazeOut.Editor
{
    static class LevelPreviewDrawer
    {
        static readonly Color Background = Color.white;
        static readonly Color Dot = new Color32(0xCB, 0xD5, 0xE8, 0xFF);
        static readonly Color Line = new Color32(0x1F, 0x6F, 0xEB, 0xFF);

        public static void Draw(Rect area, Level level)
        {
            EditorGUI.DrawRect(area, Background);
            if (Event.current.type != EventType.Repaint) return;

            float cell = Mathf.Min(area.width / (level.Width + 0.6f), area.height / (level.Height + 0.6f));
            var origin = area.center + new Vector2(1 - level.Width, level.Height - 1) * (cell * 0.5f);
            Vector3 At(float x, float y) => new(origin.x + x * cell, origin.y - y * cell);

            Handles.color = Dot;
            for (int x = 0; x < level.Width; x++)
                for (int y = 0; y < level.Height; y++)
                    Handles.DrawSolidDisc(At(x, y), Vector3.forward, cell * 0.06f);

            Handles.color = Line;
            foreach (var arrow in level.Arrows)
            {
                var points = new Vector3[arrow.Cells.Count];
                for (int i = 0; i < points.Length; i++) points[i] = At(arrow.Cells[i].X, arrow.Cells[i].Y);
                DrawBody(points, Mathf.Max(1f, cell * 0.1f));

                var way = new Vector2(arrow.Heading.StepX(), arrow.Heading.StepY()).normalized;
                var side = new Vector2(-way.y, way.x) * 0.3f;
                var head = new Vector2(arrow.Head.X, arrow.Head.Y);
                Vector3 Corner(Vector2 offset) => At(head.x + offset.x, head.y + offset.y);
                Handles.DrawAAConvexPolygon(Corner(way * 0.3f), Corner(side - way * 0.25f), Corner(-side - way * 0.25f));
            }
        }

        // Solid quads and discs: anti-aliased lines come out too faint at this size.
        static void DrawBody(Vector3[] points, float halfWidth)
        {
            for (int i = 0; i < points.Length; i++)
            {
                Handles.DrawSolidDisc(points[i], Vector3.forward, halfWidth);
                if (i == 0) continue;
                var along = (points[i] - points[i - 1]).normalized;
                var side = new Vector3(-along.y, along.x) * halfWidth;
                Handles.DrawAAConvexPolygon(points[i - 1] + side, points[i] + side, points[i] - side, points[i - 1] - side);
            }
        }
    }
}
