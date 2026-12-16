using System;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MazeOut.Game
{
    /// <summary>Turns taps into moves: asks the rules, then plays the matching animation.</summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] BoardView boardView;
        [SerializeField, Min(1), Tooltip("Which file in Resources/Levels to play, counted in name order.")]
        int levelNumber = 1;

        readonly List<RaycastResult> _uiHits = new();

        /// <summary>Raised when a board is loaded and whenever an arrow leaves it.</summary>
        public event Action BoardChanged;

        public Board Board { get; private set; }
        public BoardView View => boardView;

        void Start()
        {
            if (Board == null) Load(LevelPreview.Take() ?? LevelCatalog.Load(levelNumber));
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
                TapScreen(pointer.position.ReadValue());
        }

        public void Load(Level level)
        {
            Board = new Board(level);
            boardView.Build(level);
            BoardChanged?.Invoke();
        }

        public void Restart() => Load(Board.Level);

        public TapResult TapScreen(Vector2 position) =>
            IsOverUi(position) ? TapResult.Ignored : TapCell(boardView.ScreenToCell(position));

        bool IsOverUi(Vector2 position)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            events.RaycastAll(new PointerEventData(events) { position = position }, _uiHits);
            return _uiHits.Count > 0;
        }

        public TapResult TapCell(Vector2 cell)
        {
            int id = ArrowPicker.Pick(Board, cell.x, cell.y);
            if (id == ArrowPicker.None) return TapResult.Ignored;

            var view = boardView.Get(id);
            if (view.IsBusy) return TapResult.Ignored;

            if (!Board.CanExit(id))
            {
                int blocker = Board.BlockerOf(id);
                var heading = Board.Level.Arrows[id].Heading;
                view.PlayBlocked(Board.DistanceToBlocker(id), () => boardView.PlayImpact(blocker, heading));
                return TapResult.Blocked;
            }

            // Free the cells right away so the next arrow can be tapped without waiting.
            Board.Remove(id);
            view.PlayExit(boardView.DistanceOffScreen(Board.Level.Arrows[id]));
            BoardChanged?.Invoke();
            return TapResult.Released;
        }
    }
}
