using System.Collections.Generic;
using MazeOut.Core;
using UnityEditor;
using UnityEngine;

namespace MazeOut.Editor
{
    static class LevelPreviewDrawer
    {
        static readonly Color Background = Color.white;
        static readonly Color Dot = new Color32(0xCB, 0xD5, 0xE8, 0xFF);
        static readonly Color Generated = new Color32(0x1F, 0x6F, 0xEB, 0xFF);
        /// <summary>Arrows the user drew by hand.</summary>
        public static readonly Color Drawn = new Color32(0x16, 0x2B, 0x4D, 0xFF);

        /// <summary>Fits a board into an area of the window, with (0,0) at the bottom left.</summary>
        public readonly struct Grid
        {
            public readonly float CellSize;
            readonly Vector2 _origin;

            public Grid(Rect area, int width, int height)
            {
                CellSize = Mathf.Min(area.width / (width + 0.6f), area.height / (height + 0.6f));
                _origin = area.center + new Vector2(1 - width, height - 1) * (CellSize * 0.5f);
            }

            public Vector2 ToWindow(float x, float y) => new(_origin.x + x * CellSize, _origin.y - y * CellSize);
            public Vector2 ToBoard(Vector2 point) => new((point.x - _origin.x) / CellSize, (_origin.y - point.y) / CellSize);

            public Rect Square(int x, int y, float size)
            {
                var sides = Vector2.one * (CellSize * size);
                return new Rect(ToWindow(x, y) - sides * 0.5f, sides);
            }
        }

        /// <param name="drawnArrows">How many arrows, from the first one on, were drawn by hand.</param>
        public static void Draw(Rect area, Level level, int drawnArrows)
        {
            EditorGUI.DrawRect(area, Background);
            if (Event.current.type != EventType.Repaint) return;

            var grid = new Grid(area, level.Width, level.Height);
            Handles.color = Dot;
            foreach (var cell in level.Shape.Cells())
                Handles.DrawSolidDisc(grid.ToWindow(cell.X, cell.Y), Vector3.forward, grid.CellSize * 0.06f);
            foreach (var arrow in level.Arrows)
                DrawArrow(grid, arrow.Cells, arrow.Id < drawnArrows ? Drawn : Generated);
        }

        /// <summary>A single cell is drawn as a dot, because it has no direction yet.</summary>
        public static void DrawArrow(Grid grid, IReadOnlyList<Cell> cells, Color color)
        {
            if (cells.Count == 0) return;
            Handles.color = color;
            var points = new Vector3[cells.Count];
            for (int i = 0; i < points.Length; i++) points[i] = grid.ToWindow(cells[i].X, cells[i].Y);
            DrawBody(points, Mathf.Max(1f, grid.CellSize * 0.1f));
            if (cells.Count < 2) return;

            var head = cells[cells.Count - 1];
            var neck = cells[cells.Count - 2];
            var way = new Vector2(head.X - neck.X, head.Y - neck.Y).normalized;
            var side = new Vector2(-way.y, way.x) * 0.3f;
            Vector3 Corner(Vector2 offset) => grid.ToWindow(head.X + offset.x, head.Y + offset.y);
            Handles.DrawAAConvexPolygon(Corner(way * 0.3f), Corner(side - way * 0.25f), Corner(-side - way * 0.25f));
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
