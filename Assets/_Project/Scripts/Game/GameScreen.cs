using System;
using System.Collections;
using MazeOut.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>
    /// Shows nothing while playing. Once the board is clear: a message, then buttons to play again and to go on.
    /// Once the hearts or the time run out: what ran out, then the button to play again.
    /// </summary>
    public sealed class GameScreen : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject clearedMessage;
        [SerializeField, Tooltip("Says what ran out. Built by MazeOut > Build HUD.")] TMP_Text lostMessage;
        [SerializeField, Tooltip("Shown once the board is clear, or the try is lost.")] Button restartButton;
        [SerializeField, Tooltip("Shown once the board is clear, unless it was the last level.")] Button nextButton;

        [Header("Once the board is clear")]
        [SerializeField, Range(0f, 3f), Tooltip("Seconds until the message, so the first fireworks come before it.")] float messageDelay = 0.9f;
        [SerializeField, Range(0f, 3f), Tooltip("Seconds from the message to the first button.")] float buttonDelay = 0.6f;
        [SerializeField, Range(0f, 3f), Tooltip("Seconds the next button is alone, so that nobody restarts by mistake.")] float restartDelay = 1f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds the buttons take to pop up.")] float popDuration = 0.35f;

        [Header("Once the try is lost")]
        [SerializeField, Range(0f, 3f), Tooltip("Seconds until the message, so the last bump plays first.")] float lostDelay = 0.5f;
        [SerializeField] string outOfLivesText = "Out of Lives!";
        [SerializeField] string outOfTimeText = "Time's Up!";

        /// <summary>Raised when the board-clear message appears.</summary>
        public event Action MessageShown;

        public bool IsClearedShown => clearedMessage.activeSelf;
        public bool IsLostShown => lostMessage != null && lostMessage.gameObject.activeSelf;
        public TMP_Text LostMessage => lostMessage;
        public Button RestartButton => restartButton;
        public Button NextButton => nextButton;

        void OnEnable()
        {
            game.BoardChanged += Refresh;
            game.RoundLost += OnLost;
            restartButton.onClick.AddListener(game.Restart);
            nextButton.onClick.AddListener(game.PlayNextLevel);
            if (game.Board != null) Refresh();
        }

        void OnDisable()
        {
            game.BoardChanged -= Refresh;
            game.RoundLost -= OnLost;
            restartButton.onClick.RemoveListener(game.Restart);
            nextButton.onClick.RemoveListener(game.PlayNextLevel);
        }

        void Refresh()
        {
            StopAllCoroutines();
            clearedMessage.SetActive(false);
            if (lostMessage != null) lostMessage.gameObject.SetActive(false);
            restartButton.gameObject.SetActive(false);
            nextButton.gameObject.SetActive(false);
            if (game.Board.Remaining == 0) StartCoroutine(Finish());
            else if (game.Round.IsLost) StartCoroutine(Lost());
        }

        void OnLost()
        {
            StopAllCoroutines();
            StartCoroutine(Lost());
        }

        IEnumerator Lost()
        {
            yield return new WaitForSeconds(lostDelay);
            if (lostMessage != null)
            {
                lostMessage.text = game.Round.State == RoundState.OutOfTime ? outOfTimeText : outOfLivesText;
                lostMessage.gameObject.SetActive(true);
                StartCoroutine(Pop(lostMessage.gameObject));
            }
            yield return new WaitForSeconds(buttonDelay);
            StartCoroutine(Pop(restartButton.gameObject));
        }

        IEnumerator Finish()
        {
            yield return new WaitForSeconds(messageDelay);
            // It has its own entrance.
            clearedMessage.SetActive(true);
            MessageShown?.Invoke();
            yield return new WaitForSeconds(buttonDelay);
            if (game.HasNextLevel)
            {
                StartCoroutine(Pop(nextButton.gameObject));
                yield return new WaitForSeconds(restartDelay);
            }
            StartCoroutine(Pop(restartButton.gameObject));
        }

        // Grows a little too large, then settles.
        IEnumerator Pop(GameObject part)
        {
            part.SetActive(true);
            for (float time = 0f; time < popDuration; time += Time.deltaTime)
            {
                float left = 1f - time / popDuration;
                part.transform.localScale = Vector3.one * (1f + 1.7f * left * left - 2.7f * left * left * left);
                yield return null;
            }
            part.transform.localScale = Vector3.one;
        }
    }
}
