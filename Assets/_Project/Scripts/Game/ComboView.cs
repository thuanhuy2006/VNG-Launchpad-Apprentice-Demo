using MazeOut.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>Shows the running combo: a number that jumps on every hit and a bar that drains.</summary>
    public sealed class ComboView : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField, Tooltip("Hidden while there is no combo.")] CanvasGroup content;
        [SerializeField] TMP_Text label;
        [SerializeField] Image bar;

        [Header("Look")]
        [SerializeField, Min(2), Tooltip("Smallest combo that is shown.")] int showFrom = 2;
        [SerializeField, Tooltip("Colours as the combo grows.")] Color[] colors =
        {
            new Color32(0x12, 0xB8, 0x86, 0xFF),
            new Color32(0xF5, 0x9F, 0x00, 0xFF),
            new Color32(0xF7, 0x67, 0x07, 0xFF),
            new Color32(0xE6, 0x49, 0x80, 0xFF),
            new Color32(0x70, 0x48, 0xE8, 0xFF),
        };
        [SerializeField, Min(1), Tooltip("Arrows until the next colour.")] int hitsPerColor = 3;
        [SerializeField, Range(1f, 2.5f), Tooltip("Size right after a hit.")] float punchScale = 1.45f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds to settle after a hit.")] float punchDuration = 0.22f;
        [SerializeField, Range(0f, 0.5f), Tooltip("Extra size of a long combo.")] float maxGrowth = 0.3f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds to fade once the combo ends.")] float fadeDuration = 0.25f;

        int _shown;
        float _sinceHit;

        public bool IsShown => content.gameObject.activeSelf;
        public string Text => label.text;

        void Awake() => content.gameObject.SetActive(false);

        // After the game has handled the taps of this frame.
        void LateUpdate()
        {
            int count = game.Combo.Count;
            if (count >= showFrom)
            {
                if (count != _shown) Show(count);
                Settle();
            }
            else if (IsShown) Fade();
        }

        void Show(int count)
        {
            _shown = count;
            _sinceHit = 0f;
            label.text = $"x{count}";
            label.color = bar.color = colors[Mathf.Min((count - showFrom) / hitsPerColor, colors.Length - 1)];
            content.alpha = 1f;
            content.gameObject.SetActive(true);
        }

        void Settle()
        {
            float left = 1f - Mathf.Clamp01(_sinceHit / punchDuration);
            float size = 1f + Mathf.Min(maxGrowth, 0.03f * (_shown - showFrom));
            label.transform.localScale = Vector3.one * (size * Mathf.Lerp(1f, punchScale, left * left));
            bar.transform.localScale = new Vector3(game.Combo.TimeLeft, 1f, 1f);
            _sinceHit += Time.deltaTime;
        }

        void Fade()
        {
            _shown = 0;
            bar.transform.localScale = new Vector3(0f, 1f, 1f);
            content.alpha -= Time.deltaTime / fadeDuration;
            label.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, content.alpha);
            if (content.alpha <= 0f) content.gameObject.SetActive(false);
        }
    }
}
