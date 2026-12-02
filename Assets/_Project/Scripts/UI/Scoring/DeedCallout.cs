using Project.Scoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // the popup text for each style move (like a kill name and points)
    public class DeedCallout : MonoBehaviour
    {
        private const float PopTime = 0.12f;
        private const float FlyTime = 0.32f;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image band;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI detail;
        [SerializeField] private Vector2 firstSlot = new Vector2(430f, -50f);
        [SerializeField] private float slotSpacing = 84f;
        [SerializeField] private float titleSize = 34f;
        [SerializeField] private float majorTitleSize = 42f;

        private Vector2 home;
        private float clock;
        private float hold;
        private float popScale;

        public bool Active { get; private set; }
        public bool Flying { get { return Active && clock >= PopTime + hold; } }
        public int Slot { get; private set; }
        public int Renown { get; private set; }
        public float Age { get { return clock; } }

        // set colours and font from the world theme
        public void Setup(WorldTheme theme)
        {
            Color color = theme.Backdrop;
            color.a = band.color.a;
            band.color = color;
            detail.color = theme.ThreadColor;
            Dismiss();
        }

        // show a new callout
        public void Show(DeedReport report, int slot, Color color)
        {
            Active = true;
            Slot = slot;
            Renown = report.Renown;
            clock = 0f;
            hold = report.IsMajor ? 0.95f : 0.6f;
            popScale = report.IsMajor ? 1.9f : 1.45f;
            home = firstSlot + Vector2.down * slot * slotSpacing;

            title.color = report.IsRepeat ? Color.Lerp(color, Color.gray, 0.6f) : color;
            title.text = $"{report.Title}  <color=#FFFFFF><size=75%>+{report.Renown:N0}</size></color>";
            title.fontSize = report.IsMajor ? majorTitleSize : titleSize;
            detail.text = report.Detail;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Place(home, popScale, 1f);
        }

        // animate in, hold, then fade, returns false when finished
        public bool Tick(float deltaTime, Vector2 target)
        {
            if (!Active) return false;

            clock += deltaTime;

            if (clock < PopTime)
            {
                float k = clock / PopTime;
                Place(home, Mathf.Lerp(popScale, 1f, k * (2f - k)), 1f);
                return false;
            }

            if (!Flying)
            {
                Place(home, 1f, 1f);
                return false;
            }

            float flight = (clock - PopTime - hold) / FlyTime;
            if (flight >= 1f)
            {
                Dismiss();
                return true;
            }

            float eased = flight * flight;
            float inverse = 1f - eased;
            Vector2 bend = new Vector2(home.x + 160f, Mathf.Lerp(home.y, target.y, 0.6f));
            Vector2 position = inverse * inverse * home + 2f * inverse * eased * bend + eased * eased * target;
            Place(position, Mathf.Lerp(1f, 0.15f, eased), 1f - eased * 0.5f);
            return false;
        }

        // fade it out early
        public void Dismiss()
        {
            Active = false;
            gameObject.SetActive(false);
        }

        private void Place(Vector2 position, float scale, float alpha)
        {
            ((RectTransform)transform).anchoredPosition = position;
            transform.localScale = new Vector3(scale, scale, 1f);
            group.alpha = alpha;
        }
    }
}
