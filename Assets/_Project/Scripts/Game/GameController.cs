using MazeOut.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MazeOut.Game
{
    /// <summary>Turns taps into moves: asks the rules, then plays the matching animation.</summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] BoardView boardView;
        [SerializeField, TextArea(6, 20), Tooltip("Temporary board for trying out the arrow, until level files exist.")]
        string testBoard;

        public Board Board { get; private set; }
        public BoardView View => boardView;

        void Start()
        {
            if (Board == null) Load(testBoard);
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
                TapCell(boardView.ScreenToCell(pointer.position.ReadValue()));
        }

        public void Load(string levelText)
        {
            Board = new Board(LevelParser.Parse(levelText));
            boardView.Build(Board.Level);
        }

        public TapResult TapCell(Vector2 cell)
        {
            int id = ArrowPicker.Pick(Board, cell.x, cell.y);
            if (id == ArrowPicker.None) return TapResult.Ignored;

            var view = boardView.Get(id);
            if (view.IsBusy) return TapResult.Ignored;

            if (!Board.CanExit(id))
            {
                view.PlayBlocked(Board.ClearDistance(id));
                return TapResult.Blocked;
            }

            // Free the cells right away so the next arrow can be tapped without waiting.
            Board.Remove(id);
            view.PlayExit(boardView.DistanceOffScreen(Board.Level.Arrows[id]));
            return TapResult.Released;
        }
    }
}
