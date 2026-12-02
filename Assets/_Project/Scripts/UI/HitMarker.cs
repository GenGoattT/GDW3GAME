using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // the X on the crosshair when you hit something, red when it kills
    public class HitMarker : MonoBehaviour
    {
        private const float OutlineWidth = 4f;

        private static HitMarker instance;

        [SerializeField] private Image[] arms = new Image[0];
        [SerializeField] private Sprite hitSprite;
        [SerializeField] private Sprite killSprite;
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField] private Color killColor = new Color(1f, 0.28f, 0.2f);
        [SerializeField] private float hitTime = 0.16f;
        [SerializeField] private float killTime = 0.34f;

        private float duration;
        private float timer;
        private bool isKill;

        // other scripts call this on a hit
        public static void Show(bool killed)
        {
            if (instance != null) instance.Begin(killed);
        }

        private void Awake()
        {
            instance = this;
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // restart the marker animation
        private void Begin(bool killed)
        {
            if (isKill && timer > 0f && !killed) return;

            isKill = killed;
            duration = killed ? killTime : hitTime;
            timer = duration;
            transform.localRotation = Quaternion.Euler(0f, 0f, killed ? 0f : Random.Range(-6f, 6f));

            foreach (Image arm in arms) arm.sprite = killed ? killSprite : hitSprite;
            SetVisible(true);
            Place();
        }

        // shrink and fade the marker
        private void Update()
        {
            if (timer <= 0f) return;

            timer = Mathf.Max(0f, timer - Time.unscaledDeltaTime);
            if (timer <= 0f) SetVisible(false);
            else Place();
        }

        private void Place()
        {
            float strength = timer / duration;
            float spread = 1f - strength * strength;
            float inner = Mathf.Lerp(14f, isKill ? 34f : 20f, spread);
            float length = (isKill ? 26f : 16f) * Mathf.Lerp(0.5f, 1f, strength);
            float width = isKill ? 9f : 6f;

            Color tint = isKill ? killColor : hitColor;
            tint.a *= Mathf.Clamp01(strength * 2f);

            for (int i = 0; i < arms.Length; i++)
            {
                float angle = 45f + i * 90f;
                float radians = angle * Mathf.Deg2Rad;
                RectTransform rect = arms[i].rectTransform;
                rect.anchoredPosition = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (inner - OutlineWidth);
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                rect.sizeDelta = new Vector2(length + OutlineWidth * 2f, width + OutlineWidth * 2f);
                arms[i].color = tint;
            }
        }

        private void SetVisible(bool visible)
        {
            foreach (Image arm in arms) arm.enabled = visible;
        }
    }
}
