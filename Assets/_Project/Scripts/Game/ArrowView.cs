using System;
using System.Collections;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Draws one arrow and plays its animations. One unit is one grid cell.</summary>
    public sealed class ArrowView : MonoBehaviour
    {
        [Header("Look")]
        [SerializeField] Color normalColor = new Color32(0x1F, 0x6F, 0xEB, 0xFF);
        [SerializeField, Range(0.05f, 0.6f), Tooltip("Body thickness, in cells.")] float bodyWidth = 0.2f;
        [SerializeField, Range(0.1f, 1f), Tooltip("Arrow head length, in cells.")] float headLength = 0.5f;
        [SerializeField, Range(0.1f, 1f), Tooltip("Arrow head width, in cells.")] float headWidth = 0.6f;
        [SerializeField, Range(0, 12), Tooltip("Roundness of corners and tail.")] int roundness = 8;

        [Header("While it is held")]
        [SerializeField, Tooltip("Ray that shows the way out.")] Color aimColor = new Color32(0xB4, 0xD3, 0xFB, 0xFF);
        [SerializeField, Range(0.05f, 1f), Tooltip("Ray thickness, in cells.")] float aimWidth = 0.2f;

        [Header("When it can leave")]
        [SerializeField] Color successColor = new Color32(0x12, 0xB8, 0x86, 0xFF);
        [SerializeField, Range(0f, 0.5f), Tooltip("Pulls back this many cells before launching.")] float windUpDistance = 0.2f;
        [SerializeField, Range(0f, 0.3f), Tooltip("Seconds spent pulling back.")] float windUpDuration = 0.07f;
        [SerializeField, Range(1f, 2.5f), Tooltip("How much it swells at launch.")] float popScale = 1.5f;
        [SerializeField, Tooltip("Effect at the tapped arrow's head. Optional.")] Burst successBurst;
        [SerializeField, Range(0f, 0.5f), Tooltip("How much the effect grows with every arrow of a combo.")] float comboGrowth = 0.12f;
        [SerializeField, Range(1f, 4f), Tooltip("Largest effect a combo can reach.")] float maxComboGrowth = 2.2f;
        [SerializeField, Min(1f), Tooltip("Cells per second at the start.")] float startSpeed = 12f;
        [SerializeField, Min(1f), Tooltip("Top speed, in cells per second.")] float maxSpeed = 40f;
        [SerializeField, Min(0f), Tooltip("Cells per second, gained every second.")] float acceleration = 60f;

        [Header("When it is blocked")]
        [SerializeField] Color blockedColor = new Color32(0xE5, 0x48, 0x4D, 0xFF);
        [SerializeField, Tooltip("Rush into the blocker before shaking.")] bool bumpIntoBlocker = true;
        [SerializeField, Min(1f), Tooltip("Cells per second while rushing into the blocker.")] float lungeSpeed = 30f;
        [SerializeField, Range(0f, 0.5f), Tooltip("How far it shakes sideways, in cells.")] float shakeDistance = 0.14f;
        [SerializeField, Range(1, 8), Tooltip("Number of shakes.")] int shakeCount = 3;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds it stays red and shakes.")] float shakeDuration = 0.28f;
        [SerializeField, Range(0.02f, 1f), Tooltip("Seconds to slide back.")] float returnDuration = 0.16f;
        [SerializeField, Tooltip("Effect at the point of impact. Optional.")] Burst blockedBurst;

        [Header("When another arrow hits it")]
        [SerializeField, Range(0f, 0.5f), Tooltip("How far it is pushed, in cells.")] float flinchDistance = 0.12f;
        [SerializeField, Range(0.05f, 1f)] float flinchDuration = 0.3f;

        [Header("Parts")]
        [SerializeField] LineRenderer body;
        [SerializeField] LineRenderer head;
        [SerializeField] LineRenderer aim;

        // Shown while editing the prefab, before any real arrow is assigned.
        static readonly Vector2[] PreviewPath = { new(-1, -1), new(-1, 0), new(1, 0), new(1, 1) };

        // Seconds after launch until the arrow is back to its normal thickness.
        const float PopFade = 0.15f;

        readonly List<Vector2> _path = new();
        readonly List<Vector2> _visible = new();
        // Where it flies after the head, through any portals. Empty means straight on, for as long as needed.
        readonly List<Vector2> _flight = new();
        readonly List<bool> _flightJumps = new();
        readonly List<Vector2> _track = new();
        readonly List<bool> _trackJumps = new();
        readonly List<List<Vector2>> _runs = new();
        // Copies of the body and the ray, for the parts on the far side of a portal.
        readonly List<LineRenderer> _moreBodies = new();
        readonly List<LineRenderer> _moreAims = new();
        Vector2 _direction = Vector2.up;
        float _length;
        Coroutine _flinch;

        public bool IsBusy { get; private set; }
        public bool IsAiming => aim.enabled;
        /// <summary>Pieces of the ray: more than one when it goes through portals.</summary>
        public int AimPieces => (aim.enabled ? 1 : 0) + _moreAims.FindAll(piece => piece.enabled).Count;
        /// <summary>Pieces of the body on screen: more than one while it goes through a portal.</summary>
        public int BodyPieces => (body.positionCount > 0 ? 1 : 0) + _moreBodies.FindAll(piece => piece.enabled).Count;
        public Color CurrentColor { get; private set; }
        public Color NormalColor => normalColor;
        public Color BlockedColor => blockedColor;
        public Color SuccessColor => successColor;
        /// <summary>How far the arrow has moved from its resting place, in cells.</summary>
        public float Travel { get; private set; }

        public void Init(Arrow arrow)
        {
            name = $"Arrow {arrow.Id}";
            var points = new Vector2[arrow.Cells.Count];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(arrow.Cells[i].X, arrow.Cells[i].Y);
            SetPath(points);
        }

        /// <summary>Shows a straight ray from the head, this many cells long.</summary>
        public void ShowAim(float distance) => ShowAim(new[] { _path[^1] + _direction * distance }, new[] { false });

        /// <summary>
        /// Shows the way out, from the head through the given points. jumps[i] means point i is a portal
        /// exit, reached by a jump from the point before it: the ray breaks there.
        /// </summary>
        public void ShowAim(IReadOnlyList<Vector2> points, IReadOnlyList<bool> jumps)
        {
            HideAim();
            var from = _path[^1];
            int piece = 0;
            for (int i = 0; i < points.Count; i++)
            {
                if (jumps[i])
                {
                    from = points[i];
                    continue;
                }
                var ray = piece == 0 ? aim : Extra(_moreAims, aim, piece - 1);
                ray.positionCount = 2;
                ray.SetPosition(0, from);
                ray.SetPosition(1, points[i]);
                ray.enabled = true;
                from = points[i];
                piece++;
            }
        }

        public void HideAim()
        {
            aim.enabled = false;
            foreach (var piece in _moreAims) piece.enabled = false;
        }

        /// <summary>Slides forward until the tail has also covered the distance, then removes itself.</summary>
        /// <param name="combo">How many arrows have left in a row, this one included.</param>
        public void PlayExit(float distance, int combo = 1)
        {
            if (IsBusy) return;
            SetFlight(null, null);
            StartCoroutine(Exit(distance + _length, combo));
        }

        /// <summary>Slides along the given way out, through any portals, until the tail is past its end.</summary>
        /// <param name="points">After the head; see <see cref="ShowAim(IReadOnlyList{Vector2}, IReadOnlyList{bool})"/>.</param>
        public void PlayExit(IReadOnlyList<Vector2> points, IReadOnlyList<bool> jumps, int combo = 1)
        {
            if (IsBusy) return;
            SetFlight(points, jumps);
            // Until the tail has reached the end of the way.
            StartCoroutine(Exit(ArrowPathMath.Length(_track, _trackJumps), combo));
        }

        /// <summary>Turns red, hits the blocker, shakes and slides back.</summary>
        public void PlayBlocked(float distanceToBlocker, Action onImpact = null)
        {
            if (IsBusy) return;
            SetFlight(null, null);
            StartCoroutine(Refuse(distanceToBlocker, onImpact));
        }

        /// <summary>Like <see cref="PlayBlocked(float, Action)"/>, along a way that may go through portals.</summary>
        public void PlayBlocked(IReadOnlyList<Vector2> points, IReadOnlyList<bool> jumps, float distanceToBlocker, Action onImpact = null)
        {
            if (IsBusy) return;
            SetFlight(points, jumps);
            StartCoroutine(Refuse(distanceToBlocker, onImpact));
        }

        void SetFlight(IReadOnlyList<Vector2> points, IReadOnlyList<bool> jumps)
        {
            _flight.Clear();
            _flightJumps.Clear();
            if (points != null)
            {
                _flight.AddRange(points);
                _flightJumps.AddRange(jumps);
            }
            BuildTrack();
        }

        // A fresh line inside this arrow, drawn like the original, so that it goes when the arrow goes.
        // (Copying the original's object would copy the whole arrow when the line sits on the arrow itself.)
        LineRenderer Extra(List<LineRenderer> pool, LineRenderer original, int index)
        {
            while (pool.Count <= index)
            {
                var piece = new GameObject(original.name + " " + (pool.Count + 2));
                piece.layer = original.gameObject.layer;
                piece.transform.SetParent(transform, false);
                var copy = piece.AddComponent<LineRenderer>();
                copy.useWorldSpace = original.useWorldSpace;
                copy.sharedMaterials = original.sharedMaterials;
                copy.widthCurve = original.widthCurve;
                copy.widthMultiplier = original.widthMultiplier;
                copy.colorGradient = original.colorGradient;
                copy.numCornerVertices = original.numCornerVertices;
                copy.numCapVertices = original.numCapVertices;
                copy.alignment = original.alignment;
                copy.textureMode = original.textureMode;
                copy.sortingLayerID = original.sortingLayerID;
                copy.sortingOrder = original.sortingOrder;
                copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                copy.receiveShadows = false;
                copy.positionCount = 0;
                pool.Add(copy);
            }
            return pool[index];
        }

        /// <summary>Recoils after being hit by another arrow. Does not stop it from being tapped.</summary>
        public void PlayHit(Vector2 direction)
        {
            if (IsBusy) return;
            StopFlinch();
            _flinch = StartCoroutine(Flinch(direction));
        }

        IEnumerator Exit(float distance, int combo)
        {
            StopFlinch();
            IsBusy = true;
            body.sortingOrder += 10;
            head.sortingOrder += 10;
            CurrentColor = successColor;
            SpawnBurst(successBurst, _path[^1], successColor, _direction, Mathf.Min(maxComboGrowth, 1f + comboGrowth * (combo - 1)));

            for (float time = 0f; time < windUpDuration; time += Time.deltaTime)
            {
                float progress = time / windUpDuration;
                Celebrate(progress, 0f);
                Draw(-windUpDistance * Mathf.Sin(Mathf.PI * 0.5f * progress));
                yield return null;
            }

            float speed = startSpeed;
            float launched = 0f;
            for (float travel = -windUpDistance; travel < distance; travel += speed * Time.deltaTime)
            {
                Celebrate(1f - launched / PopFade, launched / PopFade);
                Draw(travel);
                yield return null;
                launched += Time.deltaTime;
                speed = Mathf.Min(maxSpeed, speed + acceleration * Time.deltaTime);
            }
            Destroy(gameObject);
        }

        // The head changes colour at once; the tail catches up after launch.
        void Celebrate(float pop, float tail)
        {
            SetWidth(Mathf.Lerp(1f, popScale, pop));
            body.startColor = Color.Lerp(normalColor, successColor, tail);
            body.endColor = head.startColor = head.endColor = successColor;
            // Past a portal, the body is already the head's colour.
            foreach (var piece in _moreBodies) piece.startColor = piece.endColor = successColor;
        }

        IEnumerator Refuse(float distanceToBlocker, Action onImpact)
        {
            StopFlinch();
            IsBusy = true;
            SetColor(blockedColor);

            // Stop with the tip against the side of the blocker.
            float reach = bumpIntoBlocker ? Mathf.Max(0f, distanceToBlocker - (headLength + bodyWidth) * 0.5f) : 0f;
            for (float travel = 0f; travel < reach; travel += lungeSpeed * Time.deltaTime)
            {
                Draw(travel);
                yield return null;
            }
            Draw(reach);
            var impact = Front(reach, out var heading);
            SpawnBurst(blockedBurst, impact + heading * (headLength * 0.5f), blockedColor, -heading);
            onImpact?.Invoke();

            // Shake the head: no.
            var sideways = new Vector2(-heading.y, heading.x);
            for (float time = 0f; time < shakeDuration; time += Time.deltaTime)
            {
                float progress = time / shakeDuration;
                transform.localPosition = sideways * (shakeDistance * (1f - progress) * Mathf.Sin(2f * Mathf.PI * shakeCount * progress));
                yield return null;
            }
            transform.localPosition = Vector3.zero;

            for (float time = 0f; time < returnDuration; time += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, time / returnDuration);
                SetColor(Color.Lerp(blockedColor, normalColor, progress));
                Draw(reach * (1f - progress));
                yield return null;
            }
            SetColor(normalColor);
            Draw(0f);
            IsBusy = false;
        }

        IEnumerator Flinch(Vector2 direction)
        {
            for (float time = 0f; time < flinchDuration; time += Time.deltaTime)
            {
                float left = 1f - time / flinchDuration;
                transform.localPosition = direction * (flinchDistance * left * Mathf.Cos(3f * Mathf.PI * (1f - left)));
                SetColor(Color.Lerp(normalColor, blockedColor, left * 0.6f));
                yield return null;
            }
            StopFlinch();
        }

        void StopFlinch()
        {
            if (_flinch == null) return;
            StopCoroutine(_flinch);
            _flinch = null;
            transform.localPosition = Vector3.zero;
            SetColor(normalColor);
        }

        // Lives next to the arrow, not under it, so it outlasts an arrow that leaves.
        void SpawnBurst(Burst prefab, Vector2 position, Color color, Vector2 direction, float strength = 1f)
        {
            if (prefab == null) return;
            var burst = Instantiate(prefab, transform.parent);
            burst.transform.localPosition = position;
            burst.Play(color, direction, strength);
        }

        void SetPath(IReadOnlyList<Vector2> points)
        {
            _path.Clear();
            _path.AddRange(points);
            _length = 0f;
            for (int i = 1; i < _path.Count; i++) _length += Vector2.Distance(_path[i - 1], _path[i]);
            _direction = (_path[^1] - _path[^2]).normalized;
            ApplyStyle();
            SetColor(normalColor);
            Draw(0f);
        }

        void ApplyStyle()
        {
            body.useWorldSpace = head.useWorldSpace = aim.useWorldSpace = false;
            SetWidth(1f);
            body.numCornerVertices = body.numCapVertices = roundness;
            head.numCornerVertices = head.numCapVertices = 0;
            aim.positionCount = 2;
            aim.startWidth = aim.endWidth = aimWidth;
            aim.startColor = aim.endColor = aimColor;
        }

        void SetWidth(float scale)
        {
            body.startWidth = body.endWidth = bodyWidth * scale;
            foreach (var piece in _moreBodies) piece.startWidth = piece.endWidth = bodyWidth * scale;
            head.startWidth = headWidth * scale;
            head.endWidth = 0f;
        }

        void SetColor(Color color)
        {
            CurrentColor = color;
            body.startColor = body.endColor = head.startColor = head.endColor = color;
            foreach (var piece in _moreBodies) piece.startColor = piece.endColor = color;
        }

        // The head's place after this much travel, and the way it is heading.
        Vector2 Front(float travel, out Vector2 heading)
        {
            if (_flight.Count == 0)
            {
                heading = _direction;
                return _path[^1] + _direction * travel;
            }
            return ArrowPathMath.PointAt(_track, _trackJumps, travel + _length, out heading);
        }

        void BuildTrack()
        {
            _track.Clear();
            _trackJumps.Clear();
            _track.AddRange(_path);
            for (int i = 0; i < _path.Count; i++) _trackJumps.Add(false);
            _track.AddRange(_flight);
            _trackJumps.AddRange(_flightJumps);
        }

        void Draw(float travel)
        {
            if (_flight.Count > 0)
            {
                DrawThroughPortals(travel);
                return;
            }
            foreach (var piece in _moreBodies) piece.enabled = false;
            Travel = travel;
            var restingHead = _path[^1];
            var front = restingHead + _direction * travel;
            var tip = front + _direction * (headLength * 0.5f);
            var neck = tip - _direction * headLength;

            // The body follows its own bends, then the straight way out, and ends inside the head.
            _path.Add(restingHead + _direction * (travel + 1f));
            ArrowPathMath.Slice(_path, travel, travel + _length - headLength * 0.45f, _visible);
            _path.RemoveAt(_path.Count - 1);

            body.positionCount = _visible.Count;
            for (int i = 0; i < _visible.Count; i++) body.SetPosition(i, _visible[i]);
            head.positionCount = 2;
            head.SetPosition(0, neck);
            head.SetPosition(1, tip);
        }

        void DrawThroughPortals(float travel)
        {
            Travel = travel;
            var front = Front(travel, out var heading);
            var tip = front + heading * (headLength * 0.5f);
            var neck = tip - heading * headLength;
            // A little way back before the start, so that winding up still shows the tail.
            float from = Mathf.Max(0f, travel);
            ArrowPathMath.SliceRuns(_track, _trackJumps, from, travel + _length - headLength * 0.45f, _runs);

            for (int piece = 0; piece < Mathf.Max(_runs.Count, _moreBodies.Count + 1); piece++)
            {
                var line = piece == 0 ? body : Extra(_moreBodies, body, piece - 1);
                var points = piece < _runs.Count ? _runs[piece] : null;
                line.positionCount = points?.Count ?? 0;
                if (piece > 0) line.enabled = points != null;
                for (int i = 0; i < line.positionCount; i++) line.SetPosition(i, points[i]);
            }
            head.positionCount = 2;
            head.SetPosition(0, neck);
            head.SetPosition(1, tip);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (body == null || head == null || aim == null) return;
            if (_path.Count == 0) SetPath(PreviewPath);
            else
            {
                ApplyStyle();
                if (!IsBusy) SetColor(normalColor);
                Draw(Travel);
            }
        }
#endif
    }
}
