using System.Collections;
using MazeOut.Core;
using TMPro;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>
    /// Draws one portal cell. The picture opens upwards and is turned to face its mouth, so an entrance
    /// shows a funnel and arrows pointing in, an exit round posts and arrows pointing out.
    /// </summary>
    public sealed class PortalView : MonoBehaviour
    {
        [Header("Look")]
        [SerializeField, Range(0.5f, 1.2f), Tooltip("Size of a diagonal entrance, turned into a diamond, next to a straight one.")]
        float diagonalScale = 0.8f;
        [SerializeField, Tooltip("How an entrance with no uses left looks.")] Color usedUpColor = new Color32(0xB8, 0xBE, 0xCC, 0xFF);
        [SerializeField, Range(0f, 1f), Tooltip("Seconds the portal swells when an arrow goes through.")] float pulseDuration = 0.25f;
        [SerializeField, Range(1f, 1.6f)] float pulseScale = 1.2f;

        [Header("Parts")]
        [SerializeField] Transform body;
        [SerializeField] SpriteRenderer tile;
        [SerializeField] SpriteRenderer core;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] SpriteRenderer frame;
        [SerializeField] SpriteRenderer chevrons;
        [SerializeField] SpriteRenderer badge;
        [SerializeField] TextMeshPro uses;

        [Header("Pictures")]
        [SerializeField] Sprite frameIn;
        [SerializeField] Sprite frameOut;
        [SerializeField] Sprite chevronsIn;
        [SerializeField] Sprite chevronsOut;

        Portal _portal;
        Coroutine _pulse;

        public Portal Portal => _portal;
        public int UsesShown { get; private set; }
        public bool IsUsedUp => !_portal.IsExit && UsesShown == 0;

        public void Init(Portal portal)
        {
            _portal = portal;
            name = portal.IsExit ? $"Portal exit {portal.Id}" : $"Portal entrance {portal.Id}";
            transform.localPosition = new Vector3(portal.Cell.X, portal.Cell.Y);

            var way = new Vector2(portal.Mouth.StepX(), portal.Mouth.StepY());
            body.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, way));
            body.localScale = Vector3.one * (portal.Mouth.IsDiagonal() ? diagonalScale : 1f);
            frame.sprite = portal.IsExit ? frameOut : frameIn;
            chevrons.sprite = portal.IsExit ? chevronsOut : chevronsIn;
            glow.enabled = portal.IsExit;

            // The number sits on the closed back. It is not part of the body, so it stays upright.
            badge.gameObject.SetActive(!portal.IsExit);
            badge.transform.localPosition = -way.normalized * 0.42f;
            SetUses(portal.Uses);
        }

        public void SetUses(int left)
        {
            UsesShown = left;
            uses.text = left.ToString();
            Paint();
        }

        /// <summary>A short swell, when an arrow flies in or out.</summary>
        public void Pulse()
        {
            if (_pulse != null) StopCoroutine(_pulse);
            _pulse = StartCoroutine(Swell());
        }

        IEnumerator Swell()
        {
            float rest = _portal.Mouth.IsDiagonal() ? diagonalScale : 1f;
            for (float time = 0f; time < pulseDuration; time += Time.deltaTime)
            {
                body.localScale = Vector3.one * (rest * Mathf.Lerp(pulseScale, 1f, time / pulseDuration));
                yield return null;
            }
            body.localScale = Vector3.one * rest;
            _pulse = null;
        }

        void Paint()
        {
            int group = _portal.Group;
            bool off = IsUsedUp;
            var main = off ? usedUpColor : PortalPalette.MainOf(group);
            var dark = off ? Color.Lerp(usedUpColor, Color.black, 0.35f) : PortalPalette.DarkOf(group);
            tile.color = off ? Color.Lerp(usedUpColor, Color.white, 0.75f) : PortalPalette.LightOf(group);
            frame.color = dark;
            core.color = _portal.IsExit ? main : Color.Lerp(main, dark, 0.55f);
            glow.color = new Color(1f, 1f, 1f, 0.9f);
            chevrons.color = Color.white;
            badge.color = Color.white;
            uses.color = dark;
        }
    }
}
