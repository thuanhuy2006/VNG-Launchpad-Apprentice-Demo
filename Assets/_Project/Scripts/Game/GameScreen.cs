using UnityEngine;
using UnityEngine.UI;

namespace MazeOut.Game
{
    /// <summary>Minimal screen for trying out arrows: a restart button and a message once the board is clear.</summary>
    public sealed class GameScreen : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject clearedMessage;
        [SerializeField] Button restartButton;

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

        void Refresh() => clearedMessage.SetActive(game.Board.Remaining == 0);
    }
}
