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
        static Sprite roundedBorder;
        public static readonly Vector2 MenuButtonSize = new Vector2(64, 64);
        public const float CompactButtonHeight = 48;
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
        public static void ButtonStyle(Button button, bool solidOutline = true)
        {
            if (solidOutline)
            {
                var outline = button.GetComponent<Outline>();
                if (outline == null)
                    outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = ButtonBorder;
                outline.effectDistance = new Vector2(2.5f, -2.5f);
                outline.useGraphicAlpha = false;
            }
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.88f, .94f, 1f);
            colors.pressedColor = new Color(.74f, .85f, .96f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(.87f, .90f, .93f);
            colors.fadeDuration = .08f;
            button.colors = colors;
        }

        // 반투명 면 뒤를 채우지 않는, 중앙이 투명한 독립 테두리다.
        public static Image AddSurfaceBorder(Image surface, Color color)
        {
            if (roundedBorder == null)
            {
                const int size = 32;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.name = "RuntimeUIBorder";
                texture.hideFlags = HideFlags.HideAndDontSave;
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var q = new Vector2(Mathf.Abs(x + .5f - 16) - 8, Mathf.Abs(y + .5f - 16) - 8);
                        float distance = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude
                            + Mathf.Min(Mathf.Max(q.x, q.y), 0) - 8;
                        float alpha = Mathf.Clamp01(.5f - distance) - Mathf.Clamp01(.5f - distance - 2);
                        pixels[y * size + x] = new Color(1, 1, 1, alpha);
                    }
                texture.SetPixels(pixels);
                texture.Apply();
                roundedBorder = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
                    SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
                roundedBorder.hideFlags = HideFlags.HideAndDontSave;
            }
            var go = new GameObject("SurfaceBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(surface.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var border = go.GetComponent<Image>();
            border.sprite = roundedBorder;
            border.type = Image.Type.Sliced;
            border.color = color;
            border.raycastTarget = false;
            return border;
        }

        public static void FitButtonText(Text text, int preferredSize, int minimumSize = 12)
        {
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.fontSize = preferredSize;
            // 명시한 줄바꿈만 사용하고 OS 글꼴 차이는 실제 글자 폭으로 보정한다.
            while (text.fontSize > minimumSize && (text.preferredWidth > text.rectTransform.rect.width
                || text.preferredHeight > text.rectTransform.rect.height))
                text.fontSize--;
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
