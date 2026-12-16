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
        [SerializeField, Range(0f, 0.4f), Tooltip("Share of the screen height kept free above the board.")] float topSpace = 0.08f;
        [SerializeField, Range(0f, 0.4f), Tooltip("Share of the screen height kept free below the board, for the restart button.")] float bottomSpace = 0.16f;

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
            foreach (var burst in GetComponentsInChildren<Burst>()) Destroy(burst.gameObject);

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
            var push = ToVector(heading);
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
            var way = ToVector(arrow.Heading);
            float distance = Mathf.Min(
                DistanceToEdge(arrow.Head.X, way.x, min.x, max.x),
                DistanceToEdge(arrow.Head.Y, way.y, min.y, max.y));
            return distance + 1f;
        }

        static float DistanceToEdge(float from, float speed, float min, float max) =>
            speed == 0f ? float.PositiveInfinity : ((speed > 0f ? max : min) - from) / speed;

        static Vector2 ToVector(Direction direction) =>
            new Vector2(direction.StepX(), direction.StepY()).normalized;

        void LateUpdate()
        {
            if (_level != null && !Mathf.Approximately(_aspect, viewCamera.aspect)) FitCamera();
        }

        void FitCamera()
        {
            _aspect = viewCamera.aspect;
            float halfWidth = (_level.Width - 1) * 0.5f + margin;
            float halfHeight = (_level.Height - 1) * 0.5f + margin;
            float size = Mathf.Max(halfHeight / (1f - topSpace - bottomSpace), halfWidth / _aspect);
            viewCamera.orthographicSize = size;
            transform.position = new Vector3((1 - _level.Width) * 0.5f, (1 - _level.Height) * 0.5f + size * (bottomSpace - topSpace));
        }
    }
}
