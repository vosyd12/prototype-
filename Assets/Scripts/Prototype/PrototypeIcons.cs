using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public static class PrototypeIcons
    {
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static Sprite Get(string id)
        {
            if (sprites.TryGetValue(id, out Sprite sprite) && sprite != null)
                return sprite;
            var texture = GameData.Texture(id);
            if (texture == null)
                return PrototypeUi.Rounded;
            // Legacy 64px pixel art stays crisp; the new antialiased 128px illustrations need smooth minification.
            texture.filterMode = texture.width >= 128 ? FilterMode.Bilinear : FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 64);
            sprites[id] = sprite;
            return sprite;
        }
    }
}
