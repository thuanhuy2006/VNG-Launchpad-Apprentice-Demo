using System.Collections.Generic;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>
    /// A faint dashed curve from an entrance to its exit, with small chevrons showing the way. Curves
    /// bend to one side so that two links into one exit stay apart.
    /// </summary>
    public sealed class PortalLink : MonoBehaviour
    {
        [SerializeField] LineRenderer line;
        [SerializeField] SpriteRenderer chevronPrefab;
        [SerializeField, Range(0f, 1f), Tooltip("How see-through the line is. 1 is solid.")] float opacity = 0.45f;
        [SerializeField, Range(0f, 1f), Tooltip("Line opacity once the entrance has no uses left.")] float usedUpOpacity = 0.12f;
        [SerializeField, Range(0f, 0.6f), Tooltip("Sideways bend, as a share of the length.")] float bend = 0.18f;
        [SerializeField, Range(0.02f, 0.3f), Tooltip("Line thickness, in cells.")] float width = 0.07f;
        [SerializeField, Range(0.5f, 4f), Tooltip("Cells between two chevrons.")] float chevronSpacing = 1.5f;
        [SerializeField, Range(0.1f, 0.6f), Tooltip("Chevron size, in cells.")] float chevronSize = 0.28f;

        const int Points = 40;

        readonly List<SpriteRenderer> _chevrons = new();
        Color _color;

        public int ChevronCount => _chevrons.Count;
        public Vector3 Start => line.GetPosition(0);
        public Vector3 End => line.GetPosition(line.positionCount - 1);

        /// <param name="side">1 or -1: which way the curve bends.</param>
        public void Init(Vector2 from, Vector2 to, Color color, float side)
        {
            _color = color;
            var middle = (from + to) * 0.5f;
            var along = to - from;
            var control = middle + new Vector2(-along.y, along.x) * (bend * side);

            line.useWorldSpace = false;
            line.positionCount = Points + 1;
            line.startWidth = line.endWidth = width;
            line.textureMode = LineTextureMode.Tile;
            for (int i = 0; i <= Points; i++) line.SetPosition(i, Curve(from, control, to, i / (float)Points));

            float length = 0f;
            for (int i = 1; i <= Points; i++) length += Vector3.Distance(line.GetPosition(i - 1), line.GetPosition(i));
            int count = Mathf.Max(1, Mathf.FloorToInt(length / chevronSpacing));
            for (int i = 0; i < count; i++)
            {
                float t = (i + 1f) / (count + 1f);
                var chevron = Instantiate(chevronPrefab, transform);
                chevron.gameObject.SetActive(true);
                var a = Curve(from, control, to, t - 0.01f);
                var b = Curve(from, control, to, t + 0.01f);
                chevron.transform.localPosition = Curve(from, control, to, t);
                chevron.transform.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, b - a));
                chevron.transform.localScale = Vector3.one * chevronSize;
                _chevrons.Add(chevron);
            }
            SetUsedUp(false);
        }

        public void SetUsedUp(bool usedUp)
        {
            var color = _color;
            color.a = usedUp ? usedUpOpacity : opacity;
            line.startColor = line.endColor = color;
            color.a = Mathf.Min(1f, color.a * 1.5f);
            foreach (var chevron in _chevrons) chevron.color = color;
        }

        static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, float t) =>
            (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c;
    }
}
