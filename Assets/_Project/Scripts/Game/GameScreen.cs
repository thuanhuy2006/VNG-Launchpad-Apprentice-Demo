using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>Minimal screen for trying out arrows: how many are left, and a restart button.</summary>
    public sealed class GameScreen : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] TMP_Text arrowsLeft;
        [SerializeField] GameObject clearedMessage;
        [SerializeField] Button restartButton;

        public string ArrowsLeftText => arrowsLeft.text;
        public bool IsClearedShown => clearedMessage.activeSelf;
        public Button RestartButton => restartButton;

        void OnEnable()
        {
            game.BoardChanged += Refresh;
            restartButton.onClick.AddListener(game.Restart);
            if (game.Board != null) Refresh();
        }

        void OnDisable()
        {
            game.BoardChanged -= Refresh;
            restartButton.onClick.RemoveListener(game.Restart);
        }

        void Refresh()
        {
            arrowsLeft.text = $"Arrows left: {game.Board.Remaining}";
            clearedMessage.SetActive(game.Board.Remaining == 0);
        }
    }
}
