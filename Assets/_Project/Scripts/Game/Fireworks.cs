using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MazeOut.Game
{
    /// <summary>Sends rockets up from the bottom of the screen once the board is clear.</summary>
    public sealed class Fireworks : MonoBehaviour
    {
        const int SortingOrder = 15;

        [SerializeField] GameController game;
        [SerializeField] Camera viewCamera;
        [SerializeField] Material material;
        [SerializeField, Tooltip("Played where a rocket bursts. Its sizes are multiplied by Burst Size.")] Burst burst;

        [Header("Show")]
        [SerializeField, Range(0f, 2f), Tooltip("Seconds after the last arrow starts to leave.")] float delay = 0.25f;
        [SerializeField, Range(1, 20)] int rocketCount = 8;
        [SerializeField, Range(0.02f, 1f), Tooltip("Seconds between two rockets.")] float interval = 0.17f;
        [SerializeField, Range(0.1f, 2f), Tooltip("Seconds a rocket needs to reach its height.")] float riseDuration = 0.5f;

        [Header("Look")]
        [SerializeField, Range(0.05f, 1f), Tooltip("Share of the shorter side of the screen.")] float burstSize = 0.3f;
        [SerializeField, Range(0.001f, 0.05f), Tooltip("Share of the shorter side of the screen.")] float rocketWidth = 0.012f;
        [SerializeField] Color[] colors =
        {
            new Color32(0xF5, 0x9F, 0x00, 0xFF),
            new Color32(0xE6, 0x49, 0x80, 0xFF),
            new Color32(0x12, 0xB8, 0x86, 0xFF),
            new Color32(0x70, 0x48, 0xE8, 0xFF),
            new Color32(0x1F, 0x6F, 0xEB, 0xFF),
        };

        /// <summary>Raised for every rocket that bursts.</summary>
        public event Action Exploded;

        void OnEnable() => game.BoardChanged += Refresh;

        void OnDisable() => game.BoardChanged -= Refresh;

        void Refresh()
        {
            Stop();
            if (game.Board.Remaining == 0) StartCoroutine(Show());
        }

        void Stop()
        {
            StopAllCoroutines();
            foreach (Transform child in transform) Destroy(child.gameObject);
        }

        IEnumerator Show()
        {
            yield return new WaitForSeconds(delay);
            for (int i = 0; i < rocketCount; i++)
            {
                StartCoroutine(Fly(i));
                yield return new WaitForSeconds(interval);
            }
        }

        IEnumerator Fly(int index)
        {
            // Left and right in turn, above the message in the middle of the screen.
            float side = index % 2 == 0 ? -1f : 1f;
            float x = 0.5f + side * Random.Range(0.04f, 0.34f);
            Vector2 from = ToWorld(Mathf.Lerp(0.5f, x, 0.6f), -0.02f);
            Vector2 to = ToWorld(x, Random.Range(0.64f, 0.88f));
            var color = colors[index % colors.Length];

            var rocket = CreateRocket(color);
            for (float time = 0f; time < riseDuration; time += Time.deltaTime)
            {
                float progress = time / riseDuration;
                rocket.SetPosition(0, Vector2.Lerp(from, to, Slow(progress - 0.16f)));
                rocket.SetPosition(1, Vector2.Lerp(from, to, Slow(progress)));
                yield return null;
            }
            Destroy(rocket.gameObject);

            Exploded?.Invoke();
            // A second colour inside the first.
            Explode(to, color, 1f);
            Explode(to, colors[(index + 1) % colors.Length], 0.5f);
        }

        static float Slow(float progress)
        {
            float left = 1f - Mathf.Clamp01(progress);
            return 1f - left * left;
        }

        void Explode(Vector2 position, Color color, float size)
        {
            var effect = Instantiate(burst, position, Quaternion.identity, transform);
            effect.Play(color, Random.insideUnitCircle.normalized, size * burstSize * ShorterSide);
        }

        float ShorterSide => 2f * viewCamera.orthographicSize * Mathf.Min(1f, viewCamera.aspect);

        Vector2 ToWorld(float x, float y) => viewCamera.ViewportToWorldPoint(new Vector3(x, y));

        LineRenderer CreateRocket(Color color)
        {
            var rocket = new GameObject("Rocket");
            rocket.transform.SetParent(transform, false);
            var line = rocket.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.alignment = LineAlignment.TransformZ;
            line.sortingOrder = SortingOrder;
            line.numCapVertices = 4;
            line.positionCount = 2;
            line.widthMultiplier = rocketWidth * ShorterSide;
            line.startColor = new Color(color.r, color.g, color.b, 0f);
            line.endColor = color;
            return line;
        }
    }
}
