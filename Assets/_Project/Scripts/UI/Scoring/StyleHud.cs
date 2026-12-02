using Project.Audio;
using Project.Scoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // the style meter on the HUD (rank, score, combo strands and callouts)
    public class StyleHud : MonoBehaviour
    {
        private const float IdleAlpha = 0.65f;

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int OrnamentId = Shader.PropertyToID("_Ornament");
        private static readonly int ClockId = Shader.PropertyToID("_Clock");

        [Header("Crest")]
        [SerializeField] private RectTransform crest;
        [SerializeField] private CanvasGroup crestGroup;
        [SerializeField] private SigilView sigil;
        [SerializeField] private UiParticles particles;
        [SerializeField] private TextMeshProUGUI tierText;
        [SerializeField] private TextMeshProUGUI renownText;
        [SerializeField] private TextMeshProUGUI multiplierText;
        [SerializeField] private TextMeshProUGUI cutText;
        [Tooltip("Left and right strand for each thread, inner pair first.")]
        [SerializeField] private ThreadGraphic[] strands = new ThreadGraphic[0];

        [Header("Other")]
        [SerializeField] private DeedCallout[] callouts = new DeedCallout[0];
        [SerializeField] private Image aura;

        private LevelRun run;
        private WorldTheme theme;
        private StyleMeter meter;
        private Material auraMaterial;
        private Vector2 crestHome;
        private float crestSize;

        private Color tierColor;
        private float shownFill;
        private float shownRenown;
        private float carve = 1f;
        private float flash;
        private float shock = 1f;
        private float crestPunch;
        private float textPunch;
        private float shake;
        private float cutTimer;
        private float auraAmount;

        void Awake()
        {
            if (run == null) crestGroup.alpha = 0f;
            aura.enabled = false;
        }

        // connect to the level run events
        public void Bind(LevelRun owner)
        {
            Unbind();
            run = owner;
            theme = run.Theme;
            meter = run.Meter;

            crestHome = crest.anchoredPosition;
            crestSize = sigil.Root.rect.width;
            sigil.Setup(theme.RingSprite);
            particles.Configure(theme.ParticleGravity, theme.ParticleAspect);

            auraMaterial = RetroUi.OwnMaterial(aura);
            auraMaterial.SetFloat(OrnamentId, (float)theme.Ornament);

            cutText.text = theme.BraidCutLabel;
            cutText.color = theme.CutColor;
            cutText.alpha = 0f;

            foreach (ThreadGraphic strand in strands)
            {
                strand.color = theme.ThreadColor;
                strand.Progress = 0f;
            }

            foreach (DeedCallout callout in callouts) callout.Setup(theme);

            meter.Promoted += OnPromoted;
            meter.Demoted += OnDemoted;
            meter.BraidGrew += OnBraidGrew;
            meter.BraidCut += OnBraidCut;
            run.DeedDone += OnDeedDone;

            ApplyTier(0);
            crestGroup.alpha = 0f;
        }

        void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (meter != null)
            {
                meter.Promoted -= OnPromoted;
                meter.Demoted -= OnDemoted;
                meter.BraidGrew -= OnBraidGrew;
                meter.BraidCut -= OnBraidCut;
            }

            if (run != null) run.DeedDone -= OnDeedDone;
        }

        // rank went up
        private void OnPromoted(int tier)
        {
            ApplyTier(tier);
            carve = 0f;
            flash = 1f;
            shock = 0f;
            crestPunch = 1f;
            textPunch = 1f;
            shake = 6f + tier * 2f;
            shownFill = 0f;
            particles.Burst(Vector2.zero, crestSize * 0.45f, 18 + tier * 8, 420f + tier * 70f, 13f, 1f, tierColor);
            GameAudio.Play(SfxId.StyleRankUp);
        }

        // rank went down
        private void OnDemoted(int tier)
        {
            ApplyTier(tier);
            shownFill = 1f;
            GameAudio.Play(SfxId.StyleRankDown);
        }

        // combo got a new strand
        private void OnBraidGrew(int count)
        {
            foreach (ThreadGraphic strand in strands) strand.Pluck(9f);
        }

        // combo got broken (took damage)
        private void OnBraidCut(int lost)
        {
            cutTimer = 1f;
            shake = Mathf.Max(shake, 12f);

            float width = crestSize * 0.5f + 100f;
            particles.Burst(new Vector2(-width, -30f), 10f, 4 + lost * 3, 260f, 9f, 0.7f, theme.CutColor);
            particles.Burst(new Vector2(width, -30f), 10f, 4 + lost * 3, 260f, 9f, 0.7f, theme.CutColor);
            GameAudio.Play(SfxId.BraidCut);
        }

        // show a callout for the move
        private void OnDeedDone(DeedReport report)
        {
            DeedCallout callout = FindCallout();
            callout.Show(report, FindSlot(callout), Color.Lerp(tierColor, Color.white, 0.25f));
        }

        // reuse a free callout
        private DeedCallout FindCallout()
        {
            DeedCallout oldest = callouts[0];
            foreach (DeedCallout callout in callouts)
            {
                if (!callout.Active) return callout;
                if (callout.Age > oldest.Age) oldest = callout;
            }

            oldest.Dismiss();
            return oldest;
        }

        // pick which line the callout goes on
        private int FindSlot(DeedCallout incoming)
        {
            for (int slot = 0; slot < callouts.Length; slot++)
            {
                bool taken = false;
                foreach (DeedCallout callout in callouts)
                    taken |= callout != incoming && callout.Active && !callout.Flying && callout.Slot == slot;

                if (!taken) return slot;
            }
            return 0;
        }

        // update the rank name and colours
        private void ApplyTier(int tier)
        {
            WorldTheme.Tier data = theme.Tiers[tier];
            tierColor = data.color;
            sigil.SetColor(tierColor);
            sigil.SetGlyph(data.glyph);
            tierText.text = data.name;
            tierText.color = tierColor;
        }

        // animate everything each frame
        void Update()
        {
            if (run == null) return;

            float dt = Time.unscaledDeltaTime;

            int inFlight = TickCallouts(dt);
            TickNumbers(dt, meter.Renown - inFlight);
            TickCrest(dt);
            TickStrands(dt);
            TickAura(dt);
        }

        private int TickCallouts(float dt)
        {
            Vector2 target = new Vector2(0f, ((RectTransform)transform).rect.height * 0.5f + crestHome.y);
            int inFlight = 0;

            foreach (DeedCallout callout in callouts)
            {
                if (callout.Tick(dt, target))
                {
                    crestPunch = Mathf.Max(crestPunch, 0.6f);
                    flash = Mathf.Max(flash, 0.45f);
                    particles.Burst(Vector2.zero, crestSize * 0.4f, 6, 260f, 9f, 0.5f, tierColor);
                    foreach (ThreadGraphic strand in strands) strand.Pluck(5f);
                    GameAudio.Play(SfxId.DeedLand);
                }

                if (callout.Active) inFlight += callout.Renown;
            }

            return inFlight;
        }

        // score counts up instead of jumping
        private void TickNumbers(float dt, int targetRenown)
        {
            shownRenown = Mathf.Lerp(shownRenown, targetRenown, 1f - Mathf.Exp(-14f * dt));
            if (Mathf.Abs(shownRenown - targetRenown) < 1f) shownRenown = targetRenown;

            renownText.SetText("<size=45%>" + theme.RenownLabel + "</size>\n{0:0}", shownRenown);
            multiplierText.SetText("<size=45%>THREADS {0}/{1}</size>\nx{2:2}", meter.Strands, run.Config.MaxStrands, meter.Multiplier);
            multiplierText.color = meter.Strands > 0 ? theme.ThreadColor : Color.white;
        }

        private void TickCrest(float dt)
        {
            shownFill = Mathf.Lerp(shownFill, meter.TierFill, 1f - Mathf.Exp(-12f * dt));
            carve = Mathf.MoveTowards(carve, 1f, dt * 3.5f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
            shock = Mathf.MoveTowards(shock, 1f, dt * 2.2f);
            crestPunch = Mathf.MoveTowards(crestPunch, 0f, dt * 4f);
            textPunch = Mathf.MoveTowards(textPunch, 0f, dt * 3f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 30f);
            cutTimer = Mathf.MoveTowards(cutTimer, 0f, dt);

            sigil.Fill = shownFill;
            sigil.Flash = flash;
            sigil.Carve = carve;
            sigil.SetShock(shock, tierColor);

            float beat = meter.Tier >= theme.Tiers.Count - 1 ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 0.05f : 0f;
            sigil.Root.localScale = Vector3.one * (1f + crestPunch * crestPunch * 0.3f + beat);
            tierText.rectTransform.localScale = Vector3.one * (1f + textPunch * textPunch * 0.9f);
            crest.anchoredPosition = crestHome + Random.insideUnitCircle * shake;
            cutText.alpha = Mathf.Clamp01(cutTimer * 2f);

            float targetAlpha = meter.IsCold ? IdleAlpha : 1f;
            if (cutTimer > 0f) targetAlpha = 1f;
            crestGroup.alpha = Mathf.MoveTowards(crestGroup.alpha, targetAlpha, dt * 4f);
        }

        private void TickStrands(float dt)
        {
            for (int i = 0; i < strands.Length; i++)
            {
                bool held = i / 2 < meter.Strands;
                ThreadGraphic strand = strands[i];
                strand.Progress = Mathf.MoveTowards(strand.Progress, held ? 1f : 0f, dt * 5f);
                strand.color = held ? theme.ThreadColor : theme.CutColor;
            }
        }

        private void TickAura(float dt)
        {
            int last = theme.Tiers.Count - 1;
            float target = meter.Tier >= 2 && last > 1 ? (meter.Tier - 1f) / (last - 1f) : 0f;
            auraAmount = Mathf.MoveTowards(auraAmount, target, dt * 1.5f);
            aura.enabled = auraAmount > 0.01f;
            if (!aura.enabled) return;

            aura.color = tierColor;
            auraMaterial.SetFloat(IntensityId, auraAmount);
            auraMaterial.SetFloat(ClockId, Time.unscaledTime);
        }
    }
}
