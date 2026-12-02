using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // helper functions for building UI from code
    public static class RetroUi
    {
        public const string DitherShaderName = "Ultrakillstyle/UIDither";
        private const string FontResourcePath = "Fonts/Pixelta SDF";

        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int EdgeXId = Shader.PropertyToID("_EdgeFadeX");
        private static readonly int EdgeYId = Shader.PropertyToID("_EdgeFadeY");
        private static readonly int ScanlineId = Shader.PropertyToID("_ScanlineStrength");

        // new screen space canvas
        public static Canvas CreateOverlayCanvas(Transform parent, string name, int sortingOrder)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        // empty ui object
        public static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // set anchor, pivot, position and size in one go
        public static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // fill the parent
        public static void Stretch(RectTransform rect, float padX = 0f, float padY = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(-padX, -padY);
            rect.offsetMax = new Vector2(padX, padY);
        }

        // loads a ui sprite from Resources/UI
        public static Sprite LoadSprite(string spriteName)
        {
            return Resources.Load<Sprite>("UI/" + spriteName);
        }

        // png image using the dither shader for the retro look (the soft edges are in the png)
        public static Image CreateDitherImage(Transform parent, string name, Shader shader, Color color, Sprite sprite, float scanlines = 0.15f)
        {
            RectTransform rect = CreateRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;

            if (shader == null) shader = Shader.Find(DitherShaderName);
            if (shader != null)
            {
                Material mat = new Material(shader) { name = name + " (Dither)" };
                mat.SetFloat(EdgeXId, 0f);
                mat.SetFloat(EdgeYId, 0f);
                mat.SetFloat(ScanlineId, scanlines);
                image.material = mat;
            }

            return image;
        }

        // give a graphic its own material copy so we can change it
        public static Material OwnMaterial(Graphic graphic)
        {
            Material copy = Object.Instantiate(graphic.material);
            graphic.material = copy;
            return copy;
        }

        // fade value on the dither material
        public static void SetFade(Graphic graphic, float fade)
        {
            if (graphic != null && graphic.material != null && graphic.material.HasProperty(FadeId))
                graphic.material.SetFloat(FadeId, fade);
        }

        // new text object
        public static TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(parent, name);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font != null ? font : DefaultFont();
            text.fontSize = size;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            text.richText = true;
            return text;
        }

        // pixel style drop shadow on text
        public static void ApplyHardShadow(TextMeshProUGUI text, Color shadow, float offset)
        {
            Material mat = text.fontMaterial;
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, shadow);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, offset);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -offset);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
            text.fontMaterial = mat;
        }

        // the game font
        public static TMP_FontAsset DefaultFont()
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>(FontResourcePath);
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        public static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }
    }
}
