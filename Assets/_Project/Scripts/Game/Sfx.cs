using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Plays a note for every arrow that leaves, higher along a combo, and a knock when one is blocked.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        // Notes of a major pentatonic scale, in semitones: any of them sound good together.
        static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19 };

        // Each voice has its own pitch, so a new note does not bend the ones still ringing.
        const int Voices = 6;

        [SerializeField] GameController game;
        [SerializeField, Tooltip("An arrow leaves. Its pitch rises with the combo.")] AudioClip release;
        [SerializeField, Range(0f, 1f)] float releaseVolume = 0.6f;
        [SerializeField, Tooltip("An arrow hits another one.")] AudioClip blocked;
        [SerializeField, Range(0f, 1f)] float blockedVolume = 0.7f;

        AudioSource[] _voices;
        int _next;

        public AudioClip ReleaseClip => release;
        public AudioClip BlockedClip => blocked;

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
        }

        void OnDisable()
        {
            game.ArrowReleased -= OnReleased;
            game.ArrowBumped -= OnBumped;
        }

        void OnReleased() => Play(release, releaseVolume, PitchOf(game.Combo.Count));

        void OnBumped() => Play(blocked, blockedVolume, 1f);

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
