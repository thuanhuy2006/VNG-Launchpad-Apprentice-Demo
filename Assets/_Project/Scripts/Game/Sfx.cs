using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Plays a note for every arrow that leaves, higher along a combo, and a knock when one is
    /// blocked, and fireworks with a short tune once the board is clear.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        // Notes of a major pentatonic scale, in semitones: any of them sound good together.
        static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19 };

        // Each voice has its own pitch, so a new note does not bend the ones still ringing.
        const int Voices = 14;

        [SerializeField] GameController game;
        [SerializeField] GameScreen screen;
        [SerializeField] Fireworks fireworks;
        [SerializeField, Tooltip("An arrow leaves. Its pitch rises with the combo.")] AudioClip release;
        [SerializeField, Range(0f, 1f)] float releaseVolume = 0.6f;
        [SerializeField, Tooltip("An arrow hits another one.")] AudioClip blocked;
        [SerializeField, Range(0f, 1f)] float blockedVolume = 0.7f;
        [SerializeField, Tooltip("A rocket bursts.")] AudioClip firework;
        [SerializeField, Range(0f, 1f)] float fireworkVolume = 0.35f;
        [SerializeField, Tooltip("The message appears once the board is clear.")] AudioClip win;
        [SerializeField, Range(0f, 1f)] float winVolume = 0.6f;

        AudioSource[] _voices;
        int _next;

        public AudioClip ReleaseClip => release;
        public AudioClip BlockedClip => blocked;
        public AudioClip FireworkClip => firework;
        public AudioClip WinClip => win;

        /// <summary>The combo at which the notes stop rising.</summary>
        public static int HighestNote => Scale.Length;

        public static float PitchOf(int combo) =>
            Mathf.Pow(2f, Scale[Mathf.Clamp(combo, 1, Scale.Length) - 1] / 12f);

        void Awake()
        {
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }
        }

        void OnEnable()
        {
            game.ArrowReleased += OnReleased;
            game.ArrowBumped += OnBumped;
            screen.MessageShown += OnWon;
            fireworks.Exploded += OnExploded;
        }

        void OnDisable()
        {
            game.ArrowReleased -= OnReleased;
            game.ArrowBumped -= OnBumped;
            screen.MessageShown -= OnWon;
            fireworks.Exploded -= OnExploded;
        }

        void OnReleased() => Play(release, releaseVolume, PitchOf(game.Combo.Count));

        void OnBumped() => Play(blocked, blockedVolume, 1f);

        void OnWon() => Play(win, winVolume, 1f);

        // No two rockets sound the same.
        void OnExploded() => Play(firework, fireworkVolume * Random.Range(0.6f, 1f), Random.Range(0.8f, 1.25f));

        void Play(AudioClip clip, float volume, float pitch)
        {
            var voice = _voices[_next];
            _next = (_next + 1) % Voices;
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = pitch;
            voice.Play();
        }
    }
}
