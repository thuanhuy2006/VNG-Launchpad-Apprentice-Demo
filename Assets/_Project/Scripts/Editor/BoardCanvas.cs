using System;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEditor;
using UnityEngine;

namespace MazeOut.Editor
{
    /// <summary>The drawing area of the level generator: turns the mouse into edits of a <see cref="BoardSketch"/>.</summary>
    sealed class BoardCanvas
    {
        public enum Tool { PaintShape, DrawArrows }

        // Arrows only follow the mouse near the middle of a cell, or turning a corner would add a diagonal.
        const float Reach = 0.36f;

        static readonly Color Background = new Color32(0xE8, 0xEC, 0xF2, 0xFF);
        static readonly Color CellColor = Color.white;
        static readonly Color Gap = new Color32(0xD3, 0xD9, 0xE3, 0xFF);
        static readonly Color Problem = new Color32(0xF5, 0x9A, 0x9D, 0xFF);
        static readonly Color PendingColor = new Color32(0xF5, 0xA5, 0x24, 0xFF);
        static readonly int ControlHint = "MazeOutBoardCanvas".GetHashCode();

        readonly BoardSketch _sketch;
        bool _painting;

        public Tool Current { get; set; }

        public BoardCanvas(BoardSketch sketch) => _sketch = sketch;

        /// <param name="beforeEdit">Called before a mouse press changes anything, to record it for undo.</param>
        /// <param name="afterEdit">Gets a message for the user, or null.</param>
        public void Draw(Rect area, IReadOnlyCollection<Cell> problems, Action beforeEdit, Action<string> afterEdit)
        {
            var grid = new LevelPreviewDrawer.Grid(area, _sketch.Recipe.width, _sketch.Recipe.height);
            HandleMouse(area, grid, beforeEdit, afterEdit);
            if (Event.current.type == EventType.Repaint) Paint(area, grid, problems);
        }

        void HandleMouse(Rect area, LevelPreviewDrawer.Grid grid, Action beforeEdit, Action<string> afterEdit)
        {
            int id = GUIUtility.GetControlID(ControlHint, FocusType.Passive);
            var current = Event.current;
            var at = grid.ToBoard(current.mousePosition);
            var cell = new Cell(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y));
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown when current.button == 0 && area.Contains(current.mousePosition):
                    GUIUtility.hotControl = id;
                    GUIUtility.keyboardControl = 0;
                    beforeEdit();
                    if (Current == Tool.PaintShape)
                    {
                        _painting = !_sketch.Recipe.Board.Contains(cell);
                        _sketch.SetCell(cell, _painting);
                    }
                    else if (!_sketch.RemoveArrowAt(cell)) _sketch.StartArrow(cell);
                    afterEdit(null);
                    current.Use();
                    break;

                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    if (Current == Tool.PaintShape)
                    {
                        _sketch.SetCell(cell, _painting);
                        afterEdit(null);
                    }
                    else if ((at - new Vector2(cell.X, cell.Y)).magnitude < Reach) _sketch.DragTo(cell);
                    current.Use();
                    break;

                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    if (Current == Tool.DrawArrows) afterEdit(_sketch.FinishArrow());
                    current.Use();
                    break;
            }
        }

        void Paint(Rect area, LevelPreviewDrawer.Grid grid, IReadOnlyCollection<Cell> problems)
        {
            EditorGUI.DrawRect(area, Background);
            var shape = _sketch.Recipe.Board;
            for (int x = 0; x < shape.Width; x++)
                for (int y = 0; y < shape.Height; y++)
                    EditorGUI.DrawRect(grid.Square(x, y, 0.9f), shape.Contains(new Cell(x, y)) ? CellColor : Gap);
            foreach (var cell in problems) EditorGUI.DrawRect(grid.Square(cell.X, cell.Y, 0.9f), Problem);

            foreach (var arrow in _sketch.Recipe.drawn)
                LevelPreviewDrawer.DrawArrow(grid, BoardSketch.CellsOf(arrow), LevelPreviewDrawer.Drawn);
            LevelPreviewDrawer.DrawArrow(grid, _sketch.Pending, PendingColor);
        }
    }
}
