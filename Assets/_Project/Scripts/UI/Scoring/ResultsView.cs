using System;
using System.Collections;
using Project.Audio;
using Project.Scoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // end of level results screen
    public class ResultsView : MonoBehaviour
    {
        private const float InputGuard = 0.6f;

        private static readonly int ClockId = Shader.PropertyToID("_Clock");
        private static readonly int PowerId = Shader.PropertyToID("_Power");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        [Header("Scene")]
        [SerializeField] private Image backdrop;
        [SerializeField] private RectTransform stage;

        [Header("Heading")]
        [SerializeField] private CanvasGroup headingGroup;
        [SerializeField] private TextMeshProUGUI headingText;
        [SerializeField] private TextMeshProUGUI levelText;

        [Header("Judges")]
        [SerializeField] private JudgeRow[] rows = new JudgeRow[0];

        [Header("Verdict")]
        [SerializeField] private SigilView sigil;
        [SerializeField] private UiParticles particles;
        [SerializeField] private TextMeshProUGUI verdictText;
        [SerializeField] private TextMeshProUGUI epitaphText;

        [Header("Footer")]
        [SerializeField] private CanvasGroup footerGroup;
        [SerializeField] private TextMeshProUGUI statsText;
        [SerializeField] private TextMeshProUGUI promptText;

        private LevelRun run;
        private RunResult result;
        private WorldTheme theme;
        private Material scenery;
        private Vector2 sigilCenter;
        private float sigilSize;

        private float openTime;
        private float flash;
        private float shock = 1f;
        private float bump;
        private float shake;
        private bool skipping;
        private bool ready;
        private bool leaving;

        // open the results for this run
        public void Show(LevelRun owner, RunResult outcome)
        {
            run = owner;
            result = outcome;
            theme = outcome.Theme;
            openTime = Time.unscaledTime;

            HideRestOfHud();
            gameObject.SetActive(true);

            scenery = Instantiate(theme.BackdropMaterial);
            scenery.SetFloat(FadeId, 0f);
            scenery.SetFloat(ClockId, 0f);
            backdrop.material = scenery;

            headingGroup.alpha = 0f;
            headingText.text = theme.ResultsHeading;
            headingText.color = theme.Accent;
            levelText.text = result.Level.displayName;

            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < theme.Judges.Count;
                rows[i].gameObject.SetActive(used);
                if (used) rows[i].Setup(theme.Judges[i], theme, MetricLabel(theme.Judges[i].thread));
            }

            sigilCenter = sigil.Root.anchoredPosition;
            sigilSize = sigil.Root.rect.width;
            sigil.Setup(theme.RingSprite);
            sigil.SetColor(Color.Lerp(theme.Accent, Color.gray, 0.5f));
            sigil.SetGlyph(result.Verdict.glyph);
            sigil.Carve = 0f;
            sigil.Root.localScale = Vector3.zero;
            particles.Configure(theme.ParticleGravity, theme.ParticleAspect);

            verdictText.text = result.Verdict.name;
            verdictText.color = result.Verdict.color;
            verdictText.alpha = 0f;
            epitaphText.text = result.Verdict.epitaph;
            epitaphText.maxVisibleCharacters = 0;

            footerGroup.alpha = 0f;
            statsText.text = $"SLAIN  {Bright(result.Kills + "/" + result.EnemyTotal)}      DEATHS  {Bright(result.Deaths.ToString())}      " +
                             $"MOST THREADS  {Bright(result.LongestBraid.ToString())}      PEAK  {Bright(theme.Tiers[result.PeakTier].name)}";

            string key = RetroUi.Hex(theme.ThreadColor);
            promptText.text = run.HasNextLevel
                ? $"<color={key}>[SPACE]</color>  CONTINUE          <color={key}>[R]</color>  RETRY"
                : $"<color={key}>[R]</color>  RETRY";

            StartCoroutine(Sequence());
        }

        // hide everything else on the HUD
        private void HideRestOfHud()
        {
            foreach (Transform sibling in transform.parent)
            {
                if (sibling != transform && sibling.GetComponent<TitleDrop>() == null) sibling.gameObject.SetActive(false);
            }
        }

        // text for each score type
        private string MetricLabel(FateThread metric)
        {
            string label = result.MetricName(metric);
            if (metric == FateThread.Renown && result.IsNewBest)
                label += $"  <color={RetroUi.Hex(theme.ThreadColor)}>NEW BEST</color>";
            return label;
        }

        private static string Bright(string text) => $"<color=#FFFFFF>{text}</color>";

        // Update is called once per frame
        void Update()
        {
            if (result == null) return;

            float dt = Time.unscaledDeltaTime;

            flash = Mathf.MoveTowards(flash, 0f, dt * 2.5f);
            shock = Mathf.MoveTowards(shock, 1f, dt * 1.8f);
            bump = Mathf.MoveTowards(bump, 0f, dt * 4f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 45f);

            scenery.SetFloat(ClockId, Time.unscaledTime - openTime);
            scenery.SetFloat(PowerId, 1f + flash);
            sigil.Flash = flash;
            sigil.SetShock(shock, result.Verdict.color);
            stage.anchoredPosition = UnityEngine.Random.insideUnitCircle * shake;

            HandleInput();
        }

        // click/space skips the animation, then restarts or continues
        private void HandleInput()
        {
            if (leaving || Time.unscaledTime - openTime < InputGuard) return;

            bool confirm = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);

            if (!ready)
            {
                if (confirm) skipping = true;
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                leaving = true;
                run.Restart();
            }
            else if (confirm && run.HasNextLevel)
            {
                leaving = true;
                run.LoadNext();
            }
        }

        // reveal everything one after another
        private IEnumerator Sequence()
        {
            yield return Step(0.5f, k =>
            {
                scenery.SetFloat(FadeId, k);
                headingGroup.alpha = k;
            });

            yield return Step(0.3f, k => sigil.Root.localScale = Vector3.one * EaseOutBack(k));

            foreach (JudgeRow row in rows)
            {
                if (row.gameObject.activeSelf) yield return WeaveRow(row);
            }

            yield return Step(0.7f, k => sigil.Fill = result.Overall * EaseOut(k));
            yield return Pause(0.2f);
            yield return CarveVerdict();

            yield return Step(0.6f, k => epitaphText.maxVisibleCharacters = Mathf.CeilToInt(result.Verdict.epitaph.Length * k));
            yield return Step(0.3f, k => footerGroup.alpha = k);

            skipping = false;
            ready = true;
        }

        // animate one judge row in
        private IEnumerator WeaveRow(JudgeRow row)
        {
            float score = result.Score(row.Metric);
            bool complete = score >= 0.999f;

            yield return Step(0.22f, k =>
            {
                row.Reveal(k, EaseOut(k));
                row.Guide.Progress = k;
            });

            PlayUnlessSkipping(SfxId.FateThread);
            row.Thread.Wave = 14f;

            yield return Step(0.75f, k =>
            {
                float eased = EaseOut(k);
                row.Value = result.Describe(row.Metric, eased);
                row.Thread.Progress = score * eased;
            });

            if (complete)
            {
                row.Thread.Wave = 0f;
                row.Thread.Tied = true;
                row.Thread.Pluck(22f);
                flash = 0.6f;
                shake = 10f;
                particles.Burst(row.Thread.Evaluate(1f), 8f, 16, 480f, 15f, 0.8f, row.Thread.color);
                PlayUnlessSkipping(SfxId.FateThreadTied);
            }
            else
            {
                row.Thread.Wave = 6f;
                row.Thread.Frayed = true;
            }

            yield return Pause(0.15f);
        }

        // the final grade appears
        private IEnumerator CarveVerdict()
        {
            Color color = result.Verdict.color;
            sigil.SetColor(color);

            int strokes = Mathf.Max(1, result.Verdict.strokes);
            float strokeTime = Mathf.Clamp(0.9f / strokes, 0.07f, 0.2f);

            for (int i = 0; i < strokes; i++)
            {
                int stroke = i;
                PlayUnlessSkipping(SfxId.RuneCarve);
                shake = Mathf.Max(shake, 5f);
                yield return Step(strokeTime, k => sigil.Carve = (stroke + EaseOut(k)) / strokes);
            }

            yield return Pause(0.25f);

            GameAudio.Play(SfxId.Verdict);
            flash = 1f;
            shock = 0f;
            bump = 1f;
            shake = 14f + result.VerdictIndex * 5f;
            particles.Burst(sigilCenter, sigilSize * 0.45f, 24 + result.VerdictIndex * 18, 900f, 22f, 1.5f, color);

            yield return Step(0.3f, k =>
            {
                verdictText.alpha = Mathf.Clamp01(k * 2f);
                verdictText.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, EaseOut(k));
                sigil.Root.localScale = Vector3.one * (1f + bump * bump * 0.2f * (1f - k));
            });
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

        // dont spam sounds when skipping
        private void PlayUnlessSkipping(SfxId id)
        {
            if (!skipping) GameAudio.Play(id);
        }

        private static float EaseOut(float k) => 1f - (1f - k) * (1f - k) * (1f - k);

        private static float EaseOutBack(float k)
        {
            float shifted = k - 1f;
            return 1f + 2.70158f * shifted * shifted * shifted + 1.70158f * shifted * shifted;
        }
    }
}
