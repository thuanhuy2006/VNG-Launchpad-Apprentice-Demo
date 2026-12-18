using System.Collections;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>A short flash of sparks and an optional ring, drawn with lines. Removes itself.</summary>
    public sealed class Burst : MonoBehaviour
    {
        const int RingPoints = 40;
        const int SortingOrder = 20;

        [SerializeField] Material material;
        [SerializeField, Range(0.05f, 2f), Tooltip("Seconds until it is gone.")] float duration = 0.4f;

        [Header("Sparks")]
        [SerializeField, Range(0, 24)] int sparkCount = 8;
        [SerializeField, Range(10f, 360f), Tooltip("Spread around the burst direction, in degrees.")] float spread = 360f;
        [SerializeField, Range(0f, 4f), Tooltip("How far sparks fly, in cells.")] float sparkReach = 1.1f;
        [SerializeField, Range(0.05f, 2f), Tooltip("Longest spark, in cells.")] float sparkLength = 0.35f;
        [SerializeField, Range(0.01f, 0.5f)] float sparkWidth = 0.1f;
        [SerializeField, Range(0f, 2f), Tooltip("How far sparks sink by the end, in cells.")] float fall = 0f;

        [Header("Ring")]
        [SerializeField, Range(0f, 4f), Tooltip("Final radius in cells. 0 hides the ring.")] float ringRadius = 0.9f;
        [SerializeField, Range(0.01f, 0.5f)] float ringWidth = 0.12f;

        LineRenderer[] _sparks;
        LineRenderer _ring;

        public Color Color { get; private set; }
        /// <summary>1 is the size set in the prefab.</summary>
        public float Strength { get; private set; } = 1f;

        public void Play(Color color, Vector2 direction, float strength = 1f)
        {
            Color = color;
            Strength = strength;
            _sparks = new LineRenderer[sparkCount];
            for (int i = 0; i < sparkCount; i++) _sparks[i] = CreateLine("Spark", 2, 4);
            if (ringRadius > 0f)
            {
                _ring = CreateLine("Ring", RingPoints, 0);
                _ring.loop = true;
            }
            StartCoroutine(Animate(direction));
        }

        IEnumerator Animate(Vector2 direction)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float left = 1f - time / duration;
                Draw(direction, 1f - left * left * left, left);
                yield return null;
            }
            Destroy(gameObject);
        }

        void Draw(Vector2 direction, float outward, float left)
        {
            // A full circle wraps around, so its last spark must not land on the first one.
            int gaps = spread >= 360f ? sparkCount : Mathf.Max(1, sparkCount - 1);
            Vector2 sink = Vector2.down * (Strength * fall * (1f - left) * (1f - left));
            for (int i = 0; i < sparkCount; i++)
            {
                float angle = sparkCount == 1 ? 0f : spread * ((float)i / gaps - 0.5f);
                Vector2 ray = Quaternion.Euler(0f, 0f, angle) * direction;
                // Every other spark is shorter, which looks less mechanical.
                float reach = Strength * sparkReach * (i % 2 == 0 ? 1f : 0.65f);
                float tip = reach * outward;
                Paint(_sparks[i], sparkWidth * left, 1f);
                _sparks[i].SetPosition(0, ray * Mathf.Max(0f, tip - Strength * sparkLength * left) + sink);
                _sparks[i].SetPosition(1, ray * tip + sink);
            }

            if (_ring == null) return;
            Paint(_ring, ringWidth * left, left);
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = 2f * Mathf.PI * i / RingPoints;
                _ring.SetPosition(i, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Strength * ringRadius * outward));
            }
        }

        void Paint(LineRenderer line, float width, float alpha)
        {
            line.widthMultiplier = width * Strength;
            line.startColor = line.endColor = new Color(Color.r, Color.g, Color.b, Color.a * alpha);
        }

        LineRenderer CreateLine(string lineName, int points, int caps)
        {
            var child = new GameObject(lineName);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.alignment = LineAlignment.TransformZ;
            line.sortingOrder = SortingOrder;
            line.numCapVertices = caps;
            line.positionCount = points;
            line.widthMultiplier = 0f;
            return line;
        }
    }
}
