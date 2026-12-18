using System.Collections;
using System.Collections.Generic;
using MazeOut.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>
    /// The first thing the player sees: the name of the game, a big play button for the level they reached,
    /// and a button for every level file, the ones not reached yet locked. The board waits underneath.
    /// Built by MazeOut > Build Start Screen.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class StartScreen : MonoBehaviour
    {
        /// <summary>Tests turn it off, so that they can play the board straight away.</summary>
        internal static bool ShowOnLaunch = true;

        [SerializeField] GameController game;
        [SerializeField] Button playButton;
        [SerializeField, Tooltip("Says which level the play button opens.")] TMP_Text levelLabel;
        [SerializeField, Tooltip("Holds one button per level file.")] RectTransform levelGrid;
        [SerializeField, Tooltip("Copied once per level file. Its first text shows the number.")] Button levelButtonTemplate;

        [Header("Level buttons")]
        [SerializeField] Color reachedColor = new Color32(0x1F, 0x6F, 0xEB, 0xFF);
        [SerializeField, Tooltip("The level the play button opens.")] Color currentColor = new Color32(0x12, 0xB8, 0x86, 0xFF);
        [SerializeField] Color lockedColor = new Color32(0xDD, 0xE1, 0xE7, 0xFF);
        [SerializeField] Color lockedNumberColor = new Color32(0xA5, 0xAD, 0xB8, 0xFF);

        [Header("Motion")]
        [SerializeField, Range(0f, 0.2f), Tooltip("How much the play button grows and shrinks while waiting.")] float breathe = 0.05f;
        [SerializeField, Range(0f, 3f), Tooltip("Breaths per second.")] float breatheSpeed = 0.9f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds the screen takes to fade away.")] float fadeDuration = 0.3f;

        readonly List<Button> _levelButtons = new();
        // The level the play button opens.
        int _target;
        CanvasGroup _group;
        bool _leaving;

        public bool IsShown => gameObject.activeSelf;
        public Button PlayButton => playButton;
        public TMP_Text LevelLabel => levelLabel;
        public IReadOnlyList<Button> LevelButtons => _levelButtons;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            levelButtonTemplate.gameObject.SetActive(false);
            if (!ShowOnLaunch) gameObject.SetActive(false);
        }

        // The clock waits while the board is covered.
        void OnEnable()
        {
            playButton.onClick.AddListener(Play);
            game.Paused = true;
        }

        void OnDisable()
        {
            playButton.onClick.RemoveListener(Play);
            game.Paused = false;
        }

        IEnumerator Start()
        {
            // The game picks its level in its own Start, which may come after this one.
            yield return null;
            // A board from the level generator is tried out straight away.
            if (game.LevelNumber == 0) gameObject.SetActive(false);
            else Refresh();
        }

        void Update()
        {
            if (_leaving) return;
            float size = 1f + breathe * Mathf.Sin(2f * Mathf.PI * breatheSpeed * Time.unscaledTime);
            playButton.transform.localScale = Vector3.one * size;
        }

        /// <summary>Brings the screen back over the board, for a home button.</summary>
        public void Show()
        {
            StopAllCoroutines();
            _leaving = false;
            gameObject.SetActive(true);
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            Refresh();
        }

        /// <summary>
        /// Goes back to the board underneath while it is still being played; after a win opens the next level,
        /// after a loss starts the level again.
        /// </summary>
        public void Play() => PlayLevel(_target);

        public void PlayLevel(int number)
        {
            if (_leaving) return;
            if (number != game.LevelNumber || !game.IsPlaying) game.PlayLevel(number);
            StartCoroutine(Leave());
        }

        void Refresh()
        {
            int count = LevelCatalog.Count;
            // A cleared board has already saved the level after it.
            bool won = game.Round != null && game.Round.State == RoundState.Won;
            int current = won ? Progress.LevelToOpen(count) : game.LevelNumber;
            if (current < 1 || current > count) current = 1;
            _target = current;
            int reached = Mathf.Max(Progress.Reached(count), current);
            levelLabel.text = $"Level {current}";

            foreach (var old in _levelButtons) Destroy(old.gameObject);
            _levelButtons.Clear();
            for (int number = 1; number <= count; number++)
            {
                var button = Instantiate(levelButtonTemplate, levelGrid);
                button.name = $"Level {number}";
                button.gameObject.SetActive(true);
                bool open = number <= reached;
                button.interactable = open;
                button.targetGraphic.color = !open ? lockedColor : number == current ? currentColor : reachedColor;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.text = number.ToString();
                label.color = open ? Color.white : lockedNumberColor;
                int picked = number;
                button.onClick.AddListener(() => PlayLevel(picked));
                _levelButtons.Add(button);
            }
        }

        // Lets taps through at once, then fades while the play button swells.
        IEnumerator Leave()
        {
            _leaving = true;
            _group.blocksRaycasts = false;
            game.Paused = false;
            var start = playButton.transform.localScale;
            for (float time = 0f; time < fadeDuration; time += Time.unscaledDeltaTime)
            {
                float done = time / fadeDuration;
                _group.alpha = 1f - done * done;
                playButton.transform.localScale = start * (1f + 0.25f * done);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
