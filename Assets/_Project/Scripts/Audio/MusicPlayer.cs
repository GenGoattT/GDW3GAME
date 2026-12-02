using System.Collections;
using Project.Dialogue;
using UnityEngine;

namespace Project.Audio
{
    // plays the level music with fades
    public class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip track;
        [SerializeField, Range(0f, 1f)] private float volume = 0.12f;
        [SerializeField] private float fadeInTime = 2f;
        [SerializeField] private bool playOnStart = true;

        [Header("Ducking")]
        [SerializeField, Range(0f, 1f)] private float duckWhileTalking = 0.5f;
        [SerializeField] private float duckSpeed = 3f;
        [SerializeField] private float muteSpeed = 5f;

        private AudioSource source;
        private float duck = 1f;
        private bool fading;
        private float muteLevel = 1f;

        public AudioClip Track => track;
        public bool Muted { get; set; }
        public float Volume => volume;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.ignoreListenerPause = true;
        }

        void Start()
        {
            if (playOnStart) Play(track);
        }

        // start a song
        public void Play(AudioClip clip)
        {
            if (clip == null) return;

            StopAllCoroutines();
            source.clip = clip;
            source.Play();
            StartCoroutine(FadeTo(volume, fadeInTime));
        }

        // fade out and stop
        public void Stop(float fadeOut = 1.5f)
        {
            StopAllCoroutines();
            StartCoroutine(FadeTo(0f, fadeOut, true));
        }

        // used by the pause menu
        public void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            if (!fading) source.volume = volume * duck * muteLevel;
        }

        void Update()
        {
            DialogueDirector director = DialogueDirector.Instance;
            float target = director != null && director.IsBusy ? duckWhileTalking : 1f;
            duck = Mathf.MoveTowards(duck, target, duckSpeed * Time.unscaledDeltaTime);

            muteLevel = Mathf.MoveTowards(muteLevel, Muted ? 0f : 1f, muteSpeed * Time.unscaledDeltaTime);

            if (!fading && source.isPlaying) source.volume = volume * duck * muteLevel;
        }

        // fade the volume over time
        private IEnumerator FadeTo(float target, float time, bool stopAfter = false)
        {
            fading = true;
            float start = source.volume;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(start, target * duck, t / time);
                yield return null;
            }

            source.volume = target * duck;
            fading = false;
            if (stopAfter) source.Stop();
        }
    }
}
