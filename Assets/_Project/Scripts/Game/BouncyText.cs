using TMPro;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Colours a text letter by letter. When shown, the letters pop up in turn, then keep swaying gently.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class BouncyText : MonoBehaviour
    {
        [SerializeField, Tooltip("Colour of each letter, starting over at the end.")] Color[] colors =
        {
            new Color32(0xF0, 0x3E, 0x6E, 0xFF),
            new Color32(0xFF, 0x7A, 0x1A, 0xFF),
            new Color32(0xFF, 0xB8, 0x00, 0xFF),
            new Color32(0x1F, 0xC2, 0x7E, 0xFF),
            new Color32(0x22, 0xA7, 0xF0, 0xFF),
            new Color32(0x8A, 0x55, 0xF2, 0xFF),
        };
        [SerializeField, Range(0f, 1f), Tooltip("How much lighter the top of a letter is.")] float shine = 0.35f;

        [Header("Pop up")]
        [SerializeField, Range(0f, 0.5f), Tooltip("Seconds between two letters.")] float letterDelay = 0.055f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds one letter takes.")] float popDuration = 0.4f;

        [Header("Sway")]
        [SerializeField, Range(0f, 0.3f), Tooltip("Share of the font size.")] float swayHeight = 0.05f;
        [SerializeField, Range(0f, 5f), Tooltip("Times per second.")] float swaySpeed = 0.7f;

        TMP_Text _text;
        float _time;

        void Awake() => _text = GetComponent<TMP_Text>();

        void OnEnable()
        {
            _time = 0f;
            _text.OnPreRenderText += Decorate;
            _text.ForceMeshUpdate();
        }

        void OnDisable() => _text.OnPreRenderText -= Decorate;

        void Update()
        {
            _time += Time.deltaTime;
            _text.ForceMeshUpdate();
        }

        // Runs on every fresh layout, also the ones TextMeshPro starts by itself, so the plain text never shows.
        void Decorate(TMP_TextInfo info)
        {
            int letter = 0;
            for (int i = 0; i < info.characterCount; i++)
            {
                var character = info.characterInfo[i];
                if (!character.isVisible) continue;
                var mesh = info.meshInfo[character.materialReferenceIndex];
                Place(mesh.vertices, character.vertexIndex, letter);
                Paint(mesh.colors32, character.vertexIndex, colors[letter % colors.Length]);
                letter++;
            }
        }

        void Place(Vector3[] vertices, int first, int letter)
        {
            float time = _time - letter * letterDelay;
            float size = Overshoot(Mathf.Clamp01(time / popDuration));
            float sway = Mathf.Clamp01(time - popDuration) * swayHeight * _text.fontSize
                * Mathf.Sin(2f * Mathf.PI * swaySpeed * time);
            var middle = (vertices[first] + vertices[first + 2]) * 0.5f;
            for (int v = first; v < first + 4; v++)
                vertices[v] = middle + (vertices[v] - middle) * size + Vector3.up * sway;
        }

        // Corners come in the order bottom left, top left, top right, bottom right.
        void Paint(Color32[] corners, int first, Color color)
        {
            corners[first] = corners[first + 3] = color;
            corners[first + 1] = corners[first + 2] = Color.Lerp(color, Color.white, shine);
        }

        // From 0 to 1, going past 1 on the way.
        static float Overshoot(float progress)
        {
            float left = 1f - progress;
            return 1f + 2.2f * left * left - 3.2f * left * left * left;
        }
    }
}
