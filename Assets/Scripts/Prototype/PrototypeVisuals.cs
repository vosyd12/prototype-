using UnityEngine;

namespace MallowSpellpack
{
    public sealed class PrototypeVisuals
    {
        readonly Texture2D texture;
        readonly Texture2D squareTexture;
        readonly Sprite circle;
        readonly Sprite square;
        readonly Material material;
        public PrototypeVisuals()
        {
            texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01(31.5f - distance));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            circle = Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64);
            squareTexture = new Texture2D(1, 1);
            squareTexture.SetPixel(0, 0, Color.white);
            squareTexture.Apply();
            square = Sprite.Create(squareTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
            material = new Material(Shader.Find("Sprites/Default"));
        }
        public SpriteRenderer Shape(string name, Transform parent, Vector3 position, Vector2 scale,
            Color color, int order = 0, bool round = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = round ? circle : square;
            renderer.sharedMaterial = material;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
        public static Color ElementColor(Element element)
        {
            switch (element)
            {
                case Element.Water:
                    return new Color(.22f, .67f, 1f);
                case Element.Fire:
                    return new Color(1f, .4f, .25f);
                case Element.Lightning:
                    return new Color(.98f, .79f, .22f);
                case Element.Wind:
                    return new Color(.32f, .83f, .6f);
                case Element.Earth:
                    return new Color(.65f, .43f, .24f);
                default:
                    return new Color(.65f, .56f, .86f);
            }
        }
        public void Dispose()
        {
            Object.Destroy(circle);
            Object.Destroy(square);
            Object.Destroy(texture);
            Object.Destroy(squareTexture);
            Object.Destroy(material);
        }
    }
}
