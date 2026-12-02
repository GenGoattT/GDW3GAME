using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // the rank icon on the style meter
    public class SigilView : MonoBehaviour
    {
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        [SerializeField] private Image shock;
        [SerializeField] private Image core;
        [SerializeField] private Image band;
        [SerializeField] private Image bandFill;
        [SerializeField] private Image rim;
        [SerializeField] private Image glyph;

        private Material coreMaterial;
        private Material bandMaterial;
        private Material fillMaterial;
        private Material glyphMaterial;

        public RectTransform Root { get { return (RectTransform)transform; } }

        public float Fill
        {
            set => fillMaterial.SetFloat(FillId, value);
        }

        public float Flash
        {
            set
            {
                bandMaterial.SetFloat(FlashId, value);
                fillMaterial.SetFloat(FlashId, value);
                coreMaterial.SetFloat(BrightnessId, value * 0.5f);
                core.enabled = value > 0f;
            }
        }

        public float Carve
        {
            set => glyphMaterial.SetFloat(ProgressId, value);
        }

        public void Setup(Sprite ring)
        {
            coreMaterial = RetroUi.OwnMaterial(core);
            bandMaterial = RetroUi.OwnMaterial(band);
            fillMaterial = RetroUi.OwnMaterial(bandFill);
            glyphMaterial = RetroUi.OwnMaterial(glyph);

            band.sprite = ring;
            bandFill.sprite = ring;
            shock.sprite = ring;
            shock.enabled = false;

            Fill = 0f;
            Flash = 0f;
        }

        public void SetGlyph(Sprite sprite)
        {
            glyph.sprite = sprite;
        }

        public void SetColor(Color color)
        {
            Tint(core, color);
            Tint(band, color);
            Tint(bandFill, color);
            Tint(rim, color);
            Tint(glyph, Color.Lerp(color, Color.white, 0.35f));
        }

        // flash effect when the rank changes
        public void SetShock(float k, Color color)
        {
            shock.enabled = k > 0f && k < 1f;
            if (!shock.enabled) return;

            float eased = 1f - (1f - k) * (1f - k);
            color.a = 1f - k;
            shock.color = color;
            shock.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 2.4f, eased);
        }

        private static void Tint(Graphic graphic, Color color)
        {
            color.a = graphic.color.a;
            graphic.color = color;
        }
    }
}
