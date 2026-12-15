using System.Collections;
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
        [SerializeField] GridDots dots;
        [SerializeField, Min(0f), Tooltip("Empty cells kept around the board.")] float margin = 1.5f;

        [Header("Screen shake on a wrong tap")]
        [SerializeField, Range(0f, 0.5f), Tooltip("In cells. 0 turns it off.")] float shakeDistance = 0.07f;
        [SerializeField, Range(0.05f, 1f)] float shakeDuration = 0.18f;

        readonly Dictionary<int, ArrowView> _arrows = new();
        Level _level;
        float _aspect;
        Coroutine _shake;
        Vector3 _cameraRest;

        /// <summary>Null once the arrow has left the screen.</summary>
        public ArrowView Get(int id) => _arrows.TryGetValue(id, out var view) && view != null ? view : null;

        public void Build(Level level)
        {
            foreach (var view in _arrows.Values)
                if (view != null) Destroy(view.gameObject);
            _arrows.Clear();

            _level = level;
            dots.Build(level.Width, level.Height);
            foreach (var arrow in level.Arrows)
            {
                var view = Instantiate(arrowPrefab, transform);
                view.Init(arrow);
                _arrows.Add(arrow.Id, view);
            }
            FitCamera();
        }

        /// <summary>Shows one arrow running into another: the blocker recoils and the screen shakes.</summary>
        public void PlayImpact(int blockerId, Direction heading)
        {
            Vector2 push = heading switch
            {
                Direction.Up => Vector2.up,
                Direction.Down => Vector2.down,
                Direction.Left => Vector2.left,
                _ => Vector2.right
            };
            var blocker = Get(blockerId);
            if (blocker != null) blocker.PlayHit(push);

            if (_shake == null) _cameraRest = viewCamera.transform.position;
            else StopCoroutine(_shake);
            _shake = StartCoroutine(Shake(push));
        }

        IEnumerator Shake(Vector2 push)
        {
            for (float time = 0f; time < shakeDuration; time += Time.deltaTime)
            {
                float progress = time / shakeDuration;
                Vector3 offset = push * (shakeDistance * (1f - progress) * Mathf.Sin(4f * Mathf.PI * progress));
                viewCamera.transform.position = _cameraRest - offset;
                yield return null;
            }
            viewCamera.transform.position = _cameraRest;
            _shake = null;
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
