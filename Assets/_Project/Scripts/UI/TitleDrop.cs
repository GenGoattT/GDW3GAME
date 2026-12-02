using System;
using System.Collections;
using Project.Audio;
using Project.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // "STORIES END" title that slams onto the screen when you finish the level
    public class TitleDrop : MonoBehaviour
    {
        private const float InputGuard = 0.5f;

        [Header("Parts")]
        [SerializeField] private RectTransform stage;
        [SerializeField] private Image shade;
        [SerializeField] private Image burst;
        [SerializeField] private TextMeshProUGUI stories;
        [SerializeField] private TextMeshProUGUI end;
        [SerializeField] private Image flash;
        [SerializeField] private UiParticles particles;

        [Header("Colors")]
        [SerializeField] private Color storiesColor = new Color(0.55f, 0.82f, 1f);
        [SerializeField] private Color endColor = new Color(1f, 0.62f, 0.22f);

        [Header("Timing")]
        [SerializeField] private float riseTime = 0.75f;
        [SerializeField] private float silence = 0.2f;
        [SerializeField] private float slamTime = 0.12f;
        [SerializeField] private float gap = 0.75f;
        [SerializeField] private float hold = 2.6f;
        [SerializeField] private float fadeTime = 0.8f;
        [SerializeField] private float revealTime = 0.5f;

        [Header("Impact")]
        [SerializeField] private float storiesShake = 26f;
        [SerializeField] private float endShake = 52f;

        private MusicPlayer music;
        private Action onFinished;
        private Vector2 storiesHome;
        private float startedAt;
        private float shake;
        private float flashAmount;
        private float burstAmount;
        private float jolt;
        private bool skipping;
        private bool playing;

        // start the title, finished gets called when its done
        public void Play(Action finished)
        {
            onFinished = finished;
            startedAt = Time.unscaledTime;
            playing = true;

            foreach (Transform sibling in transform.parent)
            {
                if (sibling != transform) sibling.gameObject.SetActive(false);
            }

            gameObject.SetActive(true);
            if (DialogueDirector.Instance != null) DialogueDirector.Instance.StopAll();

            music = FindFirstObjectByType<MusicPlayer>();
            if (music != null) music.Muted = true;

            storiesHome = stories.rectTransform.anchoredPosition;
            SetAlpha(stories, 1f);
            SetAlpha(end, 1f);
            stories.enabled = false;
            end.enabled = false;

            particles.Configure(-260f, 1.4f);
            SetAlpha(shade, 0f);
            SetAlpha(flash, 0f);
            SetAlpha(burst, 0f);

            StartCoroutine(Sequence());
        }

        private void OnDestroy()
        {
            if (music != null) music.Muted = false;
        }

        // shake and flash fade out each frame
        private void Update()
        {
            if (!playing) return;

            float dt = Time.unscaledDeltaTime;
            shake = Mathf.MoveTowards(shake, 0f, dt * 90f);
            flashAmount = Mathf.MoveTowards(flashAmount, 0f, dt * 5f);
            burstAmount = Mathf.MoveTowards(burstAmount, 0f, dt * 1.1f);
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 160f);

            SetAlpha(flash, flashAmount);
            SetAlpha(burst, burstAmount);

            stage.anchoredPosition = Snap(UnityEngine.Random.insideUnitCircle * shake);
            stories.rectTransform.anchoredPosition = storiesHome + Snap(Vector2.up * jolt);

            bool pressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
            if (pressed && Time.unscaledTime - startedAt > InputGuard) skipping = true;
        }

        // the whole title animation in order
        private IEnumerator Sequence()
        {
            flashAmount = 0.7f;
            GameAudio.Play(SfxId.TitleRise);
            yield return Step(riseTime, k => SetAlpha(shade, k * k));
            yield return Pause(silence);

            yield return Slam(stories, 2.8f);
            Impact(storiesColor, storiesShake, 60, 0.55f, SfxId.TitleDrop);
            yield return Pause(gap);

            yield return Slam(end, 3.6f);
            jolt = 24f;
            Impact(endColor, endShake, 110, 1f, SfxId.TitleEnd);

            yield return Hold();

            yield return Step(fadeTime, FadeWords);

            if (music != null) music.Muted = false;
            if (onFinished != null) onFinished.Invoke();

            for (float t = 0f; t < revealTime; t += Time.unscaledDeltaTime)
            {
                SetAlpha(shade, 1f - t / revealTime);
                yield return null;
            }

            playing = false;
            gameObject.SetActive(false);
        }

        // one word slamming down from big to normal size
        private IEnumerator Slam(TextMeshProUGUI word, float fromScale)
        {
            word.enabled = !skipping;
            yield return Step(slamTime, k => word.rectTransform.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, k * k * k));
        }

        // flash, particles, shake and sound when a word lands
        private void Impact(Color color, float strength, int count, float flashStrength, SfxId sound)
        {
            if (skipping) return;

            GameAudio.Play(sound);
            shake = strength;
            flashAmount = flashStrength;
            burstAmount = 1f;

            Tint(burst, color);
            particles.Burst(Vector2.zero, 180f, count, 1500f, 26f, 1.6f, color);
        }

        // hold the title on screen for a bit
        private IEnumerator Hold()
        {
            float emberTimer = 0f;

            for (float t = 0f; t < hold && !skipping; t += Time.unscaledDeltaTime)
            {
                emberTimer -= Time.unscaledDeltaTime;
                if (emberTimer <= 0f)
                {
                    emberTimer = 0.09f;
                    Vector2 origin = new Vector2(UnityEngine.Random.Range(-800f, 800f), UnityEngine.Random.Range(-420f, 60f));
                    particles.Burst(origin, 4f, 1, 190f, 15f, 1.5f, endColor);
                }

                yield return null;
            }
        }

        // fade both words out
        private void FadeWords(float k)
        {
            SetAlpha(stories, 1f - k);
            SetAlpha(end, 1f - k);
        }

        // runs apply from 0 to 1 over the duration (unscaled time)
        private IEnumerator Step(float duration, Action<float> apply)
        {
            for (float t = 0f; t < duration && !skipping; t += Time.unscaledDeltaTime)
            {
                apply(t / duration);
                yield return null;
            }

            apply(1f);
        }

        private IEnumerator Pause(float duration)
        {
            for (float t = 0f; t < duration && !skipping; t += Time.unscaledDeltaTime)
                yield return null;
        }

        // round to whole pixels so it stays crisp
        private static Vector2 Snap(Vector2 position)
        {
            return new Vector2(Mathf.Round(position.x / 4f) * 4f, Mathf.Round(position.y / 4f) * 4f);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
            graphic.enabled = alpha > 0.001f;
        }

        private static void Tint(Graphic graphic, Color color)
        {
            color.a = graphic.color.a;
            graphic.color = color;
        }
    }
}
