using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // draws a wavy thread line in the UI, wobbles when plucked
    [RequireComponent(typeof(CanvasRenderer))]
    public class ThreadGraphic : MaskableGraphic
    {
        private const int Segments = 64;

        [Header("Art")]
        [SerializeField] private Sprite sprite;
        [SerializeField, Min(1f)] private float pixelSize = 4f;
        [SerializeField] private Image fray;
        [SerializeField] private Image knot;
        [SerializeField, Range(0f, 1f)] private float knotPosition = 0.95f;

        [Header("Path, relative to this object")]
        [SerializeField] private Vector2 start;
        [SerializeField] private Vector2 bend;
        [SerializeField] private Vector2 end;
        [SerializeField, Range(0f, 1f)] private float progress = 1f;

        private float wave;
        private float pluck;
        private bool frayed;
        private float clock;
        private Vector2 tip;
        private bool tied;

        public override Texture mainTexture { get { return sprite != null ? sprite.texture : s_WhiteTexture; } }

        public float Progress
        {
            get => progress;
            set
            {
                if (Mathf.Approximately(progress, value)) return;
                progress = value;
                SetVerticesDirty();
            }
        }

        public float Wave
        {
            get => wave;
            set
            {
                wave = value;
                SetVerticesDirty();
            }
        }

        public bool Frayed
        {
            get => frayed;
            set
            {
                frayed = value;
                if (fray != null) fray.enabled = value;
                SetVerticesDirty();
            }
        }

        public bool Tied
        {
            get => tied;
            set
            {
                tied = value;
                if (knot != null) knot.enabled = value;
            }
        }

        // make it wobble
        public void Pluck(float strength)
        {
            pluck = Mathf.Max(pluck, strength);
            SetVerticesDirty();
        }

        // point along the thread from 0 to 1
        public Vector2 Evaluate(float t)
        {
            float u = 1f - t;
            return u * u * start + 2f * u * t * bend + t * t * end;
        }

        void Update()
        {
            if (progress <= 0f || (pluck <= 0.01f && wave <= 0f)) return;

            clock += Time.unscaledDeltaTime;
            pluck *= Mathf.Exp(-6f * Time.unscaledDeltaTime);
            if (pluck <= 0.01f) pluck = 0f;
            SetVerticesDirty();
        }

        void LateUpdate()
        {
            if (frayed && fray != null) PlaceArt(fray, tip);
            if (tied && knot != null) PlaceArt(knot, Displaced(knotPosition));
        }

        private void PlaceArt(Image art, Vector2 position)
        {
            if (art.sprite == null) return;

            RectTransform rect = art.rectTransform;
            Vector2 size = art.sprite.rect.size;
            Vector2 corner = position - Vector2.Scale(size * pixelSize, rect.pivot);
            corner.x = Mathf.Round(corner.x / pixelSize) * pixelSize;
            corner.y = Mathf.Round(corner.y / pixelSize) * pixelSize;

            rect.sizeDelta = size * pixelSize;
            rect.anchoredPosition = corner + Vector2.Scale(rect.sizeDelta, rect.pivot);
            art.color = color;
        }

        private Vector2 Displaced(float t)
        {
            Vector2 tangent = 2f * (1f - t) * (bend - start) + 2f * t * (end - bend);
            Vector2 normal = tangent.sqrMagnitude > 0.0001f ? new Vector2(-tangent.y, tangent.x).normalized : Vector2.up;
            float envelope = Mathf.Sin(t * Mathf.PI);
            float slow = Mathf.Sin(t * 9f + clock * 5f) * wave;
            float fast = Mathf.Sin(t * Mathf.PI * 3f) * Mathf.Sin(clock * 60f) * pluck;
            return Evaluate(t) + normal * (slow + fast) * envelope;
        }

        // build the thread out of quads
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            float reach = Mathf.Clamp01(progress);
            if (reach <= 0f || sprite == null) return;

            int count = Mathf.Max(1, Mathf.CeilToInt(Segments * reach));
            int direction = end.x >= start.x ? 1 : -1;
            Vector2 previous = Displaced(0f);
            int firstColumn = Mathf.FloorToInt(previous.x / pixelSize);
            int column = firstColumn;
            tip = previous;

            for (int i = 1; i <= count; i++)
            {
                Vector2 next = Displaced(reach * i / count);
                float run = next.x - previous.x;

                while (run * direction > 0f)
                {
                    float center = (column + 0.5f) * pixelSize;
                    if ((center - next.x) * direction > 0f) break;

                    float height = Mathf.Lerp(previous.y, next.y, (center - previous.x) / run);
                    AddColumn(vh, column, (column - firstColumn) * direction, height);
                    tip = new Vector2((column + (direction > 0 ? 1 : 0)) * pixelSize, height);
                    column += direction;
                }

                previous = next;
            }
        }

        private void AddColumn(VertexHelper vh, int column, int step, float height)
        {
            Rect art = sprite.rect;
            float rows = art.height;
            float left = column * pixelSize;
            float bottom = Mathf.Round(height / pixelSize - rows * 0.5f) * pixelSize;
            float top = bottom + rows * pixelSize;
            float u = (art.x + Mathf.Repeat(step, art.width) + 0.5f) / sprite.texture.width;
            float v0 = art.yMin / sprite.texture.height;
            float v1 = art.yMax / sprite.texture.height;

            int first = vh.currentVertCount;
            vh.AddVert(new Vector3(left, bottom), color, new Vector2(u, v0));
            vh.AddVert(new Vector3(left, top), color, new Vector2(u, v1));
            vh.AddVert(new Vector3(left + pixelSize, top), color, new Vector2(u, v1));
            vh.AddVert(new Vector3(left + pixelSize, bottom), color, new Vector2(u, v0));
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
