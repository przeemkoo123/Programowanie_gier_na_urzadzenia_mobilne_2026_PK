using UnityEngine;

namespace PostApoRobot
{
    /// <summary>
    /// Pomocnicze narzędzie do generowania miękkich tekstur radialnych (cień, poświata)
    /// bez konieczności podpinania zewnętrznych assetów.
    /// </summary>
    public static class ProceduralSpriteUtility
    {
        private static Sprite cachedSoftDiscSprite;

        /// <summary>
        /// Zwraca buforowany miękki biały dysk 1x1 jednostkę o płynnym zanikaniu alfa ku krawędziom.
        /// </summary>
        public static Sprite GetSoftDiscSprite()
        {
            if (cachedSoftDiscSprite != null)
            {
                return cachedSoftDiscSprite;
            }

            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ProceduralSoftDisc",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(1f - dist);
                    float alpha = t * t * (3f - 2f * t);
                    alpha *= t;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);

            cachedSoftDiscSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit: size);
            cachedSoftDiscSprite.name = "ProceduralSoftDiscSprite";
            return cachedSoftDiscSprite;
        }
    }
}
