using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>Minimal screen for trying out arrows: a restart button, and once the board is clear a message and the way to the next level.</summary>
    public sealed class GameScreen : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject clearedMessage;
        [SerializeField] Button restartButton;
        [SerializeField, Tooltip("Shown once the board is clear, unless it was the last level.")] Button nextButton;

        [Header("Once the board is clear")]
        [SerializeField, Range(0f, 3f), Tooltip("Seconds until the message, so the first fireworks come before it.")] float messageDelay = 0.9f;
        [SerializeField, Range(0f, 3f), Tooltip("Seconds from the message to the next button.")] float nextDelay = 0.6f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Seconds the next button takes to pop up.")] float popDuration = 0.35f;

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
            nextButton.gameObject.SetActive(false);
            if (game.Board.Remaining == 0) StartCoroutine(Finish());
        }

        IEnumerator Finish()
        {
            yield return new WaitForSeconds(messageDelay);
            // It has its own entrance.
            clearedMessage.SetActive(true);
            MessageShown?.Invoke();
            if (!game.HasNextLevel) yield break;
            yield return new WaitForSeconds(nextDelay);
            StartCoroutine(Pop(nextButton.gameObject));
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
