using UnityEngine;

namespace CannonDeepSea.TerrainSystem
{
    /// <summary>
    /// Zeminin saf veri modeli: her hücre bir piksel (renk + katı/boş).
    /// MonoBehaviour değildir; görüntüden ve fizikten bağımsızdır.
    /// </summary>
    public sealed class TerrainGrid
    {
        public int Width { get; }
        public int Height { get; }
        public Color32[] Pixels { get; }

        readonly byte _solidAlpha;

        public TerrainGrid(int width, int height, Color32[] pixels, float solidAlphaThreshold)
        {
            Width = width;
            Height = height;
            Pixels = (Color32[])pixels.Clone();
            _solidAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(solidAlphaThreshold * 255f), 1, 255);
        }

        public static TerrainGrid FromTexture(Texture2D texture, float solidAlphaThreshold)
        {
            return new TerrainGrid(texture.width, texture.height, texture.GetPixels32(), solidAlphaThreshold);
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public bool IsSolid(int x, int y) => InBounds(x, y) && Pixels[y * Width + x].a >= _solidAlpha;

        /// <summary>
        /// Hücre koordinatında bir daire oyar ve değişen alanı döner.
        /// Hiçbir hücre silinmediyse genişliği 0 olan bir RectInt döner.
        /// </summary>
        public RectInt CarveCircle(Vector2 center, float radius, bool tintRim, Color32 rimColor, float rimWidth)
        {
            float outer = radius + (tintRim ? rimWidth : 0f);
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - outer));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(center.x + outer));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - outer));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(center.y + outer));
            if (minX > maxX || minY > maxY) return default;

            float inner2 = radius * radius;
            float outer2 = outer * outer;
            bool removedAny = false;
            var empty = new Color32(0, 0, 0, 0);

            for (int y = minY; y <= maxY; y++)
            {
                float dy = y + 0.5f - center.y;
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x + 0.5f - center.x;
                    float d2 = dx * dx + dy * dy;
                    int i = y * Width + x;

                    if (d2 <= inner2)
                    {
                        if (Pixels[i].a != 0)
                        {
                            Pixels[i] = empty;
                            removedAny = true;
                        }
                    }
                    else if (tintRim && d2 <= outer2 && Pixels[i].a >= _solidAlpha)
                    {
                        Pixels[i] = Color32.Lerp(Pixels[i], rimColor, 0.5f);
                    }
                }
            }

            return removedAny ? new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1) : default;
        }
    }
}
