using UnityEngine;
using UnityEngine.UI;

namespace MallowSpellpack
{
    // 두 런타임 HUD가 같은 기준 폭·안전 영역·표면 스타일을 사용한다.
    public static class PrototypeUi
    {
        public static readonly Color Ink = new Color(.08f, .16f, .25f);
        public static readonly Color Muted = new Color(.30f, .39f, .48f);
        public static readonly Color Blue = new Color(.12f, .32f, .62f);
        public static readonly Color Surface = new Color(.97f, .985f, 1f);
        public static readonly Color Line = new Color(.80f, .86f, .91f);
        public static readonly Color ButtonBorder = new Color(.08f, .16f, .25f);
        static Sprite rounded;
        public static readonly Rect BattleDesign = new Rect(12, 192, 432, 592);
        public static Rect PortraitPixels
        {
            get
            {
                Rect safe = Screen.safeArea;
                if (safe.width <= 0 || safe.height <= 0)
                    safe = new Rect(0, 0, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
                float width = Mathf.Min(safe.width, safe.height * 9f / 16f), height = width * 16f / 9f;
                return new Rect(safe.center.x - width * .5f, safe.center.y - height * .5f, width, height);
            }
        }
        public static Rect BattleCameraRect
        {
            get
            {
                Rect p = PortraitPixels;
                float scale = p.width / 540f;
                return new Rect((p.x + BattleDesign.x * scale) / Mathf.Max(1, Screen.width), (p.y + BattleDesign.y * scale) / Mathf.Max(1, Screen.height), BattleDesign.width * scale / Mathf.Max(1, Screen.width), BattleDesign.height * scale / Mathf.Max(1, Screen.height));
            }
        }

        public static Sprite Rounded
        {
            get
            {
                if (rounded != null)
                    return rounded;
                const int size = 32, radius = 8;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.name = "RuntimeUIRounded";
                texture.hideFlags = HideFlags.HideAndDontSave;
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(radius - x - .5f, x + .5f - (size - radius));
                        float dy = Mathf.Max(radius - y - .5f, y + .5f - (size - radius));
                        float alpha = 1 - Mathf.Clamp01(new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude - radius + .5f);
                        pixels[y * size + x] = new Color(1, 1, 1, alpha);
                    }
                texture.SetPixels(pixels);
                texture.Apply();
                rounded = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
                    SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                rounded.name = "RuntimeUIRounded";
                rounded.hideFlags = HideFlags.HideAndDontSave;
                return rounded;
            }
        }

        public static void SurfaceStyle(Image image, Color color)
        {
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
        }
        public static void ButtonStyle(Button button)
        {
            var outline = button.GetComponent<Outline>();
            if (outline == null)
            {
                outline = button.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = ButtonBorder;
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            outline.useGraphicAlpha = false;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.88f, .94f, 1f);
            colors.pressedColor = new Color(.74f, .85f, .96f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(.87f, .90f, .93f);
            colors.fadeDuration = .08f;
            button.colors = colors;
        }

        public static void IconStyle(Image image)
        {
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = ButtonBorder;
            outline.effectDistance = new Vector2(1, -1);
            outline.useGraphicAlpha = true;
        }
        public static void TextStyle(Text text)
        {
            text.color = Ink;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1.08f;
        }
        public static void FitPortrait(Canvas canvas, RectTransform viewport, Camera camera)
        {
            Rect pixels = PortraitPixels;
            float xMin = pixels.xMin, xMax = pixels.xMax, yMin = pixels.yMin, yMax = pixels.yMax;
            canvas.scaleFactor = Mathf.Max(.1f, Mathf.Min((xMax - xMin) / 540f, (yMax - yMin) / 960f));
            viewport.anchorMin = new Vector2(xMin / Mathf.Max(1, Screen.width), yMin / Mathf.Max(1, Screen.height));
            viewport.anchorMax = new Vector2(xMax / Mathf.Max(1, Screen.width), yMax / Mathf.Max(1, Screen.height));
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
        }
    }
}
