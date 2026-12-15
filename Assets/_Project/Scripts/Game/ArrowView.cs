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

        [Header("When it can leave")]
        [SerializeField, Min(1f), Tooltip("Cells per second at the start.")] float startSpeed = 12f;
        [SerializeField, Min(1f), Tooltip("Top speed, in cells per second.")] float maxSpeed = 40f;
        [SerializeField, Min(0f), Tooltip("Cells per second, gained every second.")] float acceleration = 60f;

        [Header("When it is blocked")]
        [SerializeField] Color blockedColor = new Color32(0xE5, 0x48, 0x4D, 0xFF);
        [SerializeField, Range(0.05f, 2f), Tooltip("Seconds the red flash lasts.")] float flashDuration = 0.4f;
        [SerializeField, Range(1, 5), Tooltip("Number of red blinks.")] int flashCount = 2;
        [SerializeField, Tooltip("Slide up to the blocker and back while flashing.")] bool bumpIntoBlocker = true;

        [Header("Parts")]
        [SerializeField] LineRenderer body;
        [SerializeField] LineRenderer head;

        // Shown while editing the prefab, before any real arrow is assigned.
        static readonly Vector2[] PreviewPath = { new(-1, -1), new(-1, 0), new(1, 0), new(1, 1) };

        // How far into the blocker's cell the head reaches, so the bump is visible even with no gap.
        const float BumpOverlap = 0.25f;

        readonly List<Vector2> _path = new();
        readonly List<Vector2> _visible = new();
        Vector2 _direction = Vector2.up;
        float _length;

        public bool IsBusy { get; private set; }
        public Color CurrentColor { get; private set; }
        public Color NormalColor => normalColor;
        public Color BlockedColor => blockedColor;
        /// <summary>How far the arrow has moved from its resting place, in cells.</summary>
        public float Travel { get; private set; }

        public void Init(Arrow arrow)
        {
            name = $"Arrow {arrow.Id}";
            var points = new Vector2[arrow.Cells.Count];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(arrow.Cells[i].X, arrow.Cells[i].Y);
            SetPath(points);
        }

        /// <summary>Slides forward until the tail has also covered the distance, then removes itself.</summary>
        public void PlayExit(float distance, Action onDone = null)
        {
            if (!IsBusy) StartCoroutine(Exit(distance + _length, onDone));
        }

        /// <summary>Flashes red to show that the way out is blocked.</summary>
        public void PlayBlocked(float clearDistance, Action onDone = null)
        {
            if (!IsBusy) StartCoroutine(Flash(clearDistance, onDone));
        }

        IEnumerator Exit(float distance, Action onDone)
        {
            IsBusy = true;
            body.sortingOrder += 10;
            head.sortingOrder += 10;
            float speed = startSpeed;
            for (float travel = 0f; travel < distance; travel += speed * Time.deltaTime)
            {
                Draw(travel);
                yield return null;
                speed = Mathf.Min(maxSpeed, speed + acceleration * Time.deltaTime);
            }
            onDone?.Invoke();
            Destroy(gameObject);
        }

        IEnumerator Flash(float clearDistance, Action onDone)
        {
            IsBusy = true;
            float reach = bumpIntoBlocker ? clearDistance + BumpOverlap : 0f;
            for (float time = 0f; time < flashDuration; time += Time.deltaTime)
            {
                float progress = time / flashDuration;
                float blink = Mathf.Sin(Mathf.PI * flashCount * progress);
                SetColor(Color.Lerp(normalColor, blockedColor, blink * blink));
                Draw(reach * Mathf.Sin(Mathf.PI * progress));
                yield return null;
            }
            SetColor(normalColor);
            Draw(0f);
            IsBusy = false;
            onDone?.Invoke();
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
            body.useWorldSpace = head.useWorldSpace = false;
            body.widthMultiplier = head.widthMultiplier = 1f;
            body.startWidth = body.endWidth = bodyWidth;
            body.numCornerVertices = body.numCapVertices = roundness;
            head.startWidth = headWidth;
            head.endWidth = 0f;
            head.numCornerVertices = head.numCapVertices = 0;
        }

        void SetColor(Color color)
        {
            CurrentColor = color;
            body.startColor = body.endColor = head.startColor = head.endColor = color;
        }

        void Draw(float travel)
        {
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

#if UNITY_EDITOR
        void OnValidate()
        {
            if (body == null || head == null) return;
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
