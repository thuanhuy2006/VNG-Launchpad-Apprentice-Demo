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
        [SerializeField] PortalView portalPrefab;
        [SerializeField] PortalLink linkPrefab;
        [SerializeField] Camera viewCamera;
        [SerializeField] GridDots dots;
        [SerializeField, Min(0f), Tooltip("Empty cells kept around the board.")] float margin = 1.5f;
        [SerializeField, Range(0f, 0.4f), Tooltip("Share of the screen height kept free above the board.")] float topSpace = 0.08f;
        [SerializeField, Range(0f, 0.4f), Tooltip("Share of the screen height kept free below the board.")] float bottomSpace = 0.08f;

        [Header("Screen shake on a wrong tap")]
        [SerializeField, Range(0f, 0.5f), Tooltip("In cells. 0 turns it off.")] float shakeDistance = 0.07f;
        [SerializeField, Range(0.05f, 1f)] float shakeDuration = 0.18f;

        readonly Dictionary<int, ArrowView> _arrows = new();
        readonly List<PortalView> _portals = new();
        // By entrance id.
        readonly Dictionary<int, PortalLink> _links = new();
        Level _level;
        float _aspect;
        Coroutine _shake;
        Vector3 _cameraRest;

        /// <summary>Null once the arrow has left the screen.</summary>
        public ArrowView Get(int id) => _arrows.TryGetValue(id, out var view) && view != null ? view : null;

        public PortalView GetPortal(int id) => _portals[id];
        public int PortalCount => _portals.Count;
        public PortalLink GetLink(int entrance) => _links.TryGetValue(entrance, out var link) ? link : null;
        public int LinkCount => _links.Count;

        public void Build(Level level)
        {
            foreach (var view in _arrows.Values)
                if (view != null) Destroy(view.gameObject);
            _arrows.Clear();
            foreach (var burst in GetComponentsInChildren<Burst>()) Destroy(burst.gameObject);
            foreach (var portal in _portals) Destroy(portal.gameObject);
            _portals.Clear();
            foreach (var link in _links.Values) Destroy(link.gameObject);
            _links.Clear();

            _level = level;
            dots.Build(level.Shape);
            BuildPortals(level);
            foreach (var arrow in level.Arrows)
            {
                var view = Instantiate(arrowPrefab, transform);
                view.Init(arrow);
                _arrows.Add(arrow.Id, view);
            }
            FitCamera();
        }

        void BuildPortals(Level level)
        {
            // Entrances of one exit bend their lines to alternate sides, so the lines stay apart.
            var seen = new Dictionary<int, int>();
            foreach (var portal in level.Portals)
            {
                var view = Instantiate(portalPrefab, transform);
                view.Init(portal);
                _portals.Add(view);
                if (portal.IsExit) continue;

                seen.TryGetValue(portal.Exit, out int count);
                seen[portal.Exit] = count + 1;
                var exit = level.Portals[portal.Exit];
                var link = Instantiate(linkPrefab, transform);
                link.name = $"Link {portal.Id} to {exit.Id}";
                link.Init(new Vector2(portal.Cell.X, portal.Cell.Y), new Vector2(exit.Cell.X, exit.Cell.Y), PortalPalette.MainOf(portal.Group), count % 2 == 0 ? 1f : -1f);
                _links.Add(portal.Id, link);
            }
        }

        /// <summary>Shows how many uses each entrance has left.</summary>
        public void ShowUses(Board board)
        {
            foreach (var view in _portals)
            {
                if (view.Portal.IsExit) continue;
                int left = board.UsesLeft(view.Portal.Id);
                if (left == view.UsesShown) continue;
                view.SetUses(left);
                _links[view.Portal.Id].SetUsedUp(left == 0);
            }
        }

        /// <summary>The entrances an arrow went through, and their exits, swell for a moment.</summary>
        public void PulsePortals(IEnumerable<int> entrances)
        {
            foreach (int id in entrances)
            {
                _portals[id].Pulse();
                _portals[_level.Portals[id].Exit].Pulse();
            }
        }

        /// <summary>
        /// Turns a flight into points after the arrow head, in cells. jumps[i] marks a portal exit reached by
        /// a jump. A free flight runs on off the screen, a blocked one a little past its blocker, and the
        /// aiming ray stops half a cell before a portal wall.
        /// </summary>
        public void Way(Flight flight, List<Vector2> points, List<bool> jumps)
        {
            points.Clear();
            jumps.Clear();
            for (int i = 0; i < flight.Legs.Count; i++)
            {
                var leg = flight.Legs[i];
                var from = new Vector2(leg.From.X, leg.From.Y);
                var step = new Vector2(leg.Way.StepX(), leg.Way.StepY());
                if (i > 0)
                {
                    points.Add(from);
                    jumps.Add(true);
                }
                Vector2 end;
                if (i < flight.Legs.Count - 1) end = from + step * leg.Steps;
                else if (flight.IsFree) end = from + step.normalized * DistanceOffScreen(from, leg.Way);
                else if (flight.Blocker == Board.Wall) end = from + step * (leg.Steps + 0.5f);
                else end = from + step * (leg.Steps + 2f);
                points.Add(end);
                jumps.Add(false);
            }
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
        public float DistanceOffScreen(Arrow arrow) => DistanceOffScreen(new Vector2(arrow.Head.X, arrow.Head.Y), arrow.Heading);

        /// <summary>Cells from a point to just outside the visible area, heading this way.</summary>
        public float DistanceOffScreen(Vector2 from, Direction heading)
        {
            Vector2 min = ScreenToCell(Vector2.zero);
            Vector2 max = ScreenToCell(new Vector2(viewCamera.pixelWidth, viewCamera.pixelHeight));
            var way = ToVector(heading);
            float distance = Mathf.Min(
                DistanceToEdge(from.x, way.x, min.x, max.x),
                DistanceToEdge(from.y, way.y, min.y, max.y));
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
