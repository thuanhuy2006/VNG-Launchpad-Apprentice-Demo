using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>Shows nothing while playing. Once the board is clear: a message, then buttons to play again and to go on.</summary>
    public sealed class GameScreen : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject clearedMessage;
        [SerializeField, Tooltip("Shown once the board is clear.")] Button restartButton;
        [SerializeField, Tooltip("Shown once the board is clear, unless it was the last level.")] Button nextButton;

        [Header("Once the board is clear")]
        [SerializeField, Range(0f, 3f), Tooltip("Seconds until the message, so the first fireworks come before it.")] float messageDelay = 0.9f;
        [SerializeField, Range(0f, 3f), Tooltip("Seconds from the message to the first button.")] float buttonDelay = 0.6f;
        [SerializeField, Range(0f, 3f), Tooltip("Seconds the next button is alone, so that nobody restarts by mistake.")] float restartDelay = 1f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds the buttons take to pop up.")] float popDuration = 0.35f;

        public event Action MessageShown;

        public bool IsClearedShown => clearedMessage.activeSelf;
        public Button RestartButton => restartButton;
        public Button NextButton => nextButton;

        void OnEnable()
        {
            game.BoardChanged += Refresh;
            restartButton.onClick.AddListener(game.Restart);
            nextButton.onClick.AddListener(game.PlayNextLevel);
            if (game.Board != null) Refresh();
        }

        void OnDisable()
        {
            game.BoardChanged -= Refresh;
            restartButton.onClick.RemoveListener(game.Restart);
            nextButton.onClick.RemoveListener(game.PlayNextLevel);
        }

        void Refresh()
        {
            StopAllCoroutines();
            clearedMessage.SetActive(false);
            restartButton.gameObject.SetActive(false);
            nextButton.gameObject.SetActive(false);
            if (game.Board.Remaining == 0) StartCoroutine(Finish());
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
