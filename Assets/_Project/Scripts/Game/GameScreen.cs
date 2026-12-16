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
            bool cleared = game.Board.Remaining == 0;
            clearedMessage.SetActive(cleared);
            nextButton.gameObject.SetActive(cleared && game.HasNextLevel);
        }
    }
}
