using System;
using System.Collections.Generic;
using MazeOut.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MazeOut.Game
{
    /// <summary>
    /// Turns taps into moves: asks the rules, then plays the matching animation. Holding an arrow
    /// shows its way out, lifting the finger sends it, and sliding off it first cancels.
    /// Also keeps the try going: a blocked arrow costs a heart, and the clock runs down while the board is in play.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] BoardView boardView;
        [SerializeField, Min(1), Tooltip("Which file in Resources/Levels a new game starts with, counted in name order. Saved progress goes first: MazeOut > Clear Saved Progress.")]
        int levelNumber = 1;

        [SerializeField, Range(0.3f, 5f), Tooltip("Seconds allowed between two arrows to keep a combo going.")]
        float comboWindow = 2f;

        // In cells. Larger than the reach of a tap, so that a shaky finger does not cancel.
        const float HoldReach = 1f;

        readonly List<RaycastResult> _uiHits = new();
        readonly List<Vector2> _way = new();
        readonly List<bool> _jumps = new();
        // The arrow being held, also while the finger is off it.
        int _held = ArrowPicker.None;

        /// <summary>Raised when a board is loaded and whenever an arrow leaves it.</summary>
        public event Action BoardChanged;
        public event Action ArrowReleased;
        /// <summary>Raised when a blocked arrow reaches the one in its way.</summary>
        public event Action ArrowBumped;
        /// <summary>Raised when the hearts or the time run out. Taps do nothing until the board is restarted.</summary>
        public event Action RoundLost;

        public Board Board { get; private set; }
        public BoardView View => boardView;
        public Combo Combo { get; private set; }
        /// <summary>The hearts and the time left on this board.</summary>
        public Round Round { get; private set; }
        public bool IsPlaying => Round != null && Round.IsPlaying;
        /// <summary>Stops the clock, while a screen covers the board.</summary>
        public bool Paused { get; set; }
        /// <summary>The level file being played, counted from 1, or 0 for a board that is not a level file.</summary>
        public int LevelNumber { get; private set; }
        public bool HasNextLevel => LevelNumber > 0 && LevelNumber < LevelCatalog.Count;
        public float ComboWindow => comboWindow;

        void Awake() => Combo = new Combo(comboWindow);

        void Start()
        {
            if (Board != null) return;
            var preview = LevelPreview.Take();
            if (preview != null) Load(preview);
            else
            {
                int saved = Progress.LevelToOpen(LevelCatalog.Count);
                PlayLevel(saved == Progress.NoLevel ? levelNumber : saved);
            }
        }

        void Update()
        {
            Combo.Tick(Time.deltaTime);
            if (!Paused && Round != null && Round.Tick(Time.deltaTime)) Lose();
            var pointer = Pointer.current;
            if (pointer == null) return;
            var position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame) Press(position);
            else if (pointer.press.isPressed) Drag(position);
            if (pointer.press.wasReleasedThisFrame) Release();
        }

        // Otherwise the arrow would leave when the player comes back.
        void OnApplicationFocus(bool focused)
        {
            if (!focused) LetGo();
        }

        public void PlayLevel(int number)
        {
            var level = LevelCatalog.Load(number);
            LevelNumber = number;
            Progress.Save(number);
            Open(level);
        }

        public void PlayNextLevel()
        {
            if (HasNextLevel) PlayLevel(LevelNumber + 1);
        }

        /// <summary>Plays a board that is not one of the level files.</summary>
        public void Load(Level level)
        {
            LevelNumber = 0;
            Open(level);
        }

        void Open(Level level)
        {
            _held = ArrowPicker.None;
            Combo.Break();
            Board = new Board(level);
            Round = new Round(level.TimeSeconds);
            boardView.Build(level);
            BoardChanged?.Invoke();
        }

        public void Restart()
        {
            if (LevelNumber > 0) Progress.Save(LevelNumber);
            Open(Board.Level);
        }

        public void Press(Vector2 position)
        {
            LetGo();
            if (!IsPlaying || IsOverUi(position)) return;
            var cell = boardView.ScreenToCell(position);
            int id = ArrowPicker.Pick(Board, cell.x, cell.y);
            if (id == ArrowPicker.None || boardView.Get(id).IsBusy) return;
            _held = id;
            Aim(id);
        }

        public void Drag(Vector2 position)
        {
            if (_held == ArrowPicker.None) return;
            var cell = boardView.ScreenToCell(position);
            bool near = ArrowPicker.DistanceTo(Board.Level.Arrows[_held], cell.x, cell.y) <= HoldReach;
            if (near == boardView.Get(_held).IsAiming) return;
            if (near) Aim(_held);
            else boardView.Get(_held).HideAim();
        }

        /// <summary>Sends the held arrow, unless the finger slid off it.</summary>
        public TapResult Release()
        {
            int id = _held;
            bool aiming = id != ArrowPicker.None && boardView.Get(id).IsAiming;
            LetGo();
            return aiming ? Tap(id) : TapResult.Ignored;
        }

        // The ray passes over arrows, so it never tells whether the way is free, but it does follow portals.
        void Aim(int id)
        {
            boardView.Way(Board.Fly(id, throughArrows: true), _way, _jumps);
            boardView.Get(id).ShowAim(_way, _jumps);
        }

        void LetGo()
        {
            if (_held != ArrowPicker.None) boardView.Get(_held).HideAim();
            _held = ArrowPicker.None;
        }

        void Lose()
        {
            LetGo();
            Combo.Break();
            RoundLost?.Invoke();
        }

        /// <summary>A short tap: press and let go at once.</summary>
        public TapResult TapScreen(Vector2 position)
        {
            Press(position);
            return Release();
        }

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
            return id == ArrowPicker.None ? TapResult.Ignored : Tap(id);
        }

        TapResult Tap(int id)
        {
            if (!IsPlaying) return TapResult.Ignored;
            var view = boardView.Get(id);
            if (view.IsBusy) return TapResult.Ignored;

            var flight = Board.Fly(id);
            boardView.Way(flight, _way, _jumps);
            if (!flight.IsFree)
            {
                Combo.Break();
                int blocker = flight.Blocker;
                var heading = flight.Last.Way;
                view.PlayBlocked(_way, _jumps, flight.DistanceToBlocker, () =>
                {
                    boardView.PlayImpact(blocker, heading);
                    ArrowBumped?.Invoke();
                });
                if (Round.Miss()) Lose();
                return TapResult.Blocked;
            }

            // Free the cells right away so the next arrow can be tapped without waiting.
            Board.Remove(id);
            boardView.ShowUses(Board);
            boardView.PulsePortals(flight.Entrances);
            // Now rather than with the next button, so that closing the game here loses nothing.
            if (Board.Remaining == 0)
            {
                Round.Win();
                if (LevelNumber > 0) Progress.Save(LevelNumber + 1);
            }
            Combo.Hit();
            view.PlayExit(_way, _jumps, Combo.Count);
            ArrowReleased?.Invoke();
            BoardChanged?.Invoke();
            return TapResult.Released;
        }
    }
}
