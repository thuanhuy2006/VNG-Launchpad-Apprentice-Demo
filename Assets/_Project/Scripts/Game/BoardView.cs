using System.Collections.Generic;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Spawns the arrows of a level and keeps the whole board on screen.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] ArrowView arrowPrefab;
        [SerializeField] Camera viewCamera;
        [SerializeField, Min(0f), Tooltip("Empty cells kept around the board.")] float margin = 1.5f;

        readonly Dictionary<int, ArrowView> _arrows = new();
        Level _level;
        float _aspect;

        /// <summary>Null once the arrow has left the screen.</summary>
        public ArrowView Get(int id) => _arrows.TryGetValue(id, out var view) && view != null ? view : null;

        public void Build(Level level)
        {
            foreach (var view in _arrows.Values)
                if (view != null) Destroy(view.gameObject);
            _arrows.Clear();

            _level = level;
            foreach (var arrow in level.Arrows)
            {
                var view = Instantiate(arrowPrefab, transform);
                view.Init(arrow);
                _arrows.Add(arrow.Id, view);
            }
            FitCamera();
        }

        public Vector2 ScreenToCell(Vector2 screen) =>
            transform.InverseTransformPoint(viewCamera.ScreenToWorldPoint(screen));

        public Vector2 CellToScreen(Vector2 cell) =>
            viewCamera.WorldToScreenPoint(transform.TransformPoint(cell));

        /// <summary>Cells from the arrow head to just outside the visible area.</summary>
        public float DistanceOffScreen(Arrow arrow)
        {
            Vector2 min = ScreenToCell(Vector2.zero);
            Vector2 max = ScreenToCell(new Vector2(viewCamera.pixelWidth, viewCamera.pixelHeight));
            float distance = arrow.Heading switch
            {
                Direction.Up => max.y - arrow.Head.Y,
                Direction.Down => arrow.Head.Y - min.y,
                Direction.Left => arrow.Head.X - min.x,
                _ => max.x - arrow.Head.X
            };
            return distance + 1f;
        }

        void LateUpdate()
        {
            if (_level != null && !Mathf.Approximately(_aspect, viewCamera.aspect)) FitCamera();
        }

        void FitCamera()
        {
            _aspect = viewCamera.aspect;
            float halfWidth = (_level.Width - 1) * 0.5f + margin;
            float halfHeight = (_level.Height - 1) * 0.5f + margin;
            viewCamera.orthographicSize = Mathf.Max(halfHeight, halfWidth / _aspect);
            transform.position = new Vector3((1 - _level.Width) * 0.5f, (1 - _level.Height) * 0.5f);
        }
    }
}
