using Project.Scoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // one row on the results screen (the judge, what they score and the grade)
    public class JudgeRow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image band;
        [SerializeField] private Image pip;
        [SerializeField] private TextMeshProUGUI judgeText;
        [SerializeField] private TextMeshProUGUI craftText;
        [SerializeField] private TextMeshProUGUI metricText;
        [SerializeField] private TextMeshProUGUI valueText;
        [SerializeField] private ThreadGraphic guide;
        [SerializeField] private ThreadGraphic thread;
        [SerializeField] private float slideDistance = 140f;

        private Vector2 home;

        public FateThread Metric { get; private set; }
        public ThreadGraphic Guide => guide;
        public ThreadGraphic Thread => thread;

        public string Value
        {
            set => valueText.text = value;
        }

        // fill in the row
        public void Setup(WorldTheme.Judge judge, WorldTheme theme, string metric)
        {
            Metric = judge.thread;
            home = ((RectTransform)transform).anchoredPosition;

            Color bandColor = Color.Lerp(theme.Backdrop, judge.color, 0.32f);
            bandColor.a = band.color.a;
            band.color = bandColor;
            pip.color = judge.color;

            judgeText.text = judge.name;
            judgeText.color = judge.color;
            craftText.text = judge.craft;
            metricText.text = metric;
            valueText.text = string.Empty;

            Color guideColor = judge.color;
            guideColor.a = guide.color.a;
            guide.color = guideColor;
            guide.Progress = 0f;

            thread.color = judge.color;
            thread.Progress = 0f;
            thread.Frayed = false;
            thread.Tied = false;

            Reveal(0f, 0f);
        }

        // slide and fade the row in
        public void Reveal(float alpha, float slide)
        {
            group.alpha = alpha;
            ((RectTransform)transform).anchoredPosition = home + Vector2.left * (1f - slide) * slideDistance;
        }
    }
}
