using System.Collections;
using MazeOut.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>
    /// The clock in the top left corner, counting down to zero, and the hearts in the top right corner, one going grey
    /// for every blocked arrow. Built by MazeOut > Build HUD.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] TMP_Text timeLabel;
        [SerializeField, Tooltip("One per heart, left to right. Lost hearts go from the right.")] Image[] hearts;

        [Header("Look")]
        [SerializeField] Color timeColor = new Color32(0x33, 0x3D, 0x4C, 0xFF);
        [SerializeField, Tooltip("Colour of the clock near the end.")] Color hurryColor = new Color32(0xF0, 0x3E, 0x3E, 0xFF);
        [SerializeField, Range(0f, 60f), Tooltip("Seconds left when the clock turns to the hurry colour.")] float hurryFrom = 10f;
        [SerializeField] Color heartColor = new Color32(0xF0, 0x3E, 0x6E, 0xFF);
        [SerializeField] Color lostHeartColor = new Color32(0xDD, 0xE1, 0xE7, 0xFF);
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds a heart takes to shrink and settle when lost.")] float loseDuration = 0.35f;

        Round _round;
        int _shownSeconds;
        int _shownLives;

        public string TimeText => timeLabel.text;
        public Color TimeColor => timeLabel.color;
        /// <summary>Hearts still full.</summary>
        public int HeartsShown
        {
            get
            {
                int full = 0;
                foreach (var heart in hearts)
                    if (heart.gameObject.activeSelf && heart.color == heartColor) full++;
                return full;
            }
        }

        /// <summary>Whole seconds as minutes and seconds, as on a kitchen timer.</summary>
        public static string Clock(int seconds)
        {
            seconds = Mathf.Max(0, seconds);
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        // After the game has run its clock for this frame.
        void LateUpdate()
        {
            var round = game.Round;
            if (round == null) return;
            if (round != _round) Follow(round);

            // Rounded up, so that 0:00 shows only once the time is over.
            int seconds = Mathf.CeilToInt(round.TimeLeft);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                timeLabel.text = Clock(seconds);
                timeLabel.color = round.TimeLeft <= hurryFrom ? hurryColor : timeColor;
            }

            while (_shownLives > round.Lives)
            {
                _shownLives--;
                if (_shownLives < hearts.Length) StartCoroutine(Lose(hearts[_shownLives]));
            }
        }

        void Follow(Round round)
        {
            StopAllCoroutines();
            _round = round;
            _shownSeconds = -1;
            _shownLives = round.Lives;
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].gameObject.SetActive(i < round.MaxLives);
                hearts[i].color = i < round.Lives ? heartColor : lostHeartColor;
                hearts[i].transform.localScale = Vector3.one;
            }
        }

        // Jumps, then shrinks back while turning grey.
        IEnumerator Lose(Image heart)
        {
            heart.color = lostHeartColor;
            for (float time = 0f; time < loseDuration; time += Time.deltaTime)
            {
                float left = 1f - time / loseDuration;
                heart.transform.localScale = Vector3.one * (1f + 0.5f * left * left);
                yield return null;
            }
            heart.transform.localScale = Vector3.one;
        }
    }
}
