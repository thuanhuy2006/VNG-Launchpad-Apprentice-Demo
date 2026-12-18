using System;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEditor;
using MazeOut.Game;
using UnityEngine;

namespace MazeOut.Editor
{
    static class LevelPreviewDrawer
    {
        static readonly Color Background = Color.white;
        static readonly Color Dot = new Color32(0xCB, 0xD5, 0xE8, 0xFF);
        public static readonly Color Generated = new Color32(0x1F, 0x6F, 0xEB, 0xFF);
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

        /// <param name="colorOf">Null leaves an arrow out.</param>
        public static void Draw(Rect area, Level level, Func<Arrow, Color?> colorOf)
        {
            EditorGUI.DrawRect(area, Background);
            if (Event.current.type != EventType.Repaint) return;

            var grid = new Grid(area, level.Width, level.Height);
            Handles.color = Dot;
            foreach (var cell in level.Shape.Cells())
                Handles.DrawSolidDisc(grid.ToWindow(cell.X, cell.Y), Vector3.forward, grid.CellSize * 0.06f);
            DrawPortals(grid, level);
            foreach (var arrow in level.Arrows)
                if (colorOf(arrow) is { } color) DrawArrow(grid, arrow.Cells, color);
        }

        /// <summary>A tile, three closed sides and a triangle: into an entrance, out of an exit. Faint lines join each entrance to its exit.</summary>
        public static void DrawPortals(Grid grid, Level level)
        {
            foreach (var portal in level.Portals)
            {
                if (portal.IsExit) continue;
                var exit = level.Portals[portal.Exit];
                Handles.color = PortalPalette.MainOf(portal.Group) * new Color(1f, 1f, 1f, 0.8f);
                Handles.DrawDottedLine(grid.ToWindow(portal.Cell.X, portal.Cell.Y), grid.ToWindow(exit.Cell.X, exit.Cell.Y), 4f);
            }
            foreach (var portal in level.Portals)
            {
                var centre = new Vector2(portal.Cell.X, portal.Cell.Y);
                var mouth = new Vector2(portal.Mouth.StepX(), portal.Mouth.StepY()).normalized;
                var side = new Vector2(-mouth.y, mouth.x);
                Vector3 At(Vector2 offset) => grid.ToWindow(centre.x + offset.x, centre.y + offset.y);
                void Bar(Vector2 a, Vector2 b, float half)
                {
                    var across = new Vector2(-(b - a).normalized.y, (b - a).normalized.x) * half;
                    Handles.DrawAAConvexPolygon(At(a + across), At(b + across), At(b - across), At(a - across));
                }

                Handles.color = PortalPalette.LightOf(portal.Group);
                Handles.DrawAAConvexPolygon(At(mouth * 0.45f + side * 0.45f), At(mouth * 0.45f - side * 0.45f), At(-mouth * 0.45f - side * 0.45f), At(-mouth * 0.45f + side * 0.45f));
                Handles.color = PortalPalette.DarkOf(portal.Group);
                const float r = 0.36f, t = 0.06f;
                Bar(-mouth * r + side * r, mouth * r + side * r, t);
                Bar(-mouth * r - side * r, mouth * r - side * r, t);
                Bar(-mouth * r + side * r, -mouth * r - side * r, t);
                Handles.color = portal.IsExit ? PortalPalette.MainOf(portal.Group) : PortalPalette.DarkOf(portal.Group);
                float tip = portal.IsExit ? 0.25f : -0.2f, back = portal.IsExit ? -0.1f : 0.15f;
                Handles.DrawAAConvexPolygon(At(mouth * tip), At(mouth * back + side * 0.18f), At(mouth * back - side * 0.18f));
                if (!portal.IsExit)
                    Handles.Label(At(-mouth * 0.55f), portal.Uses.ToString(), EditorStyles.miniBoldLabel);
            }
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
