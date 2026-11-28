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
        /// <summary>
        /// Hücre koordinatında bir daire oyar ve değişen alanı döner.
        /// Hiçbir hücre değişmediyse genişliği 0 olan bir RectInt döner.
        /// </summary>
        public RectInt CarveCircle(Vector2 center, float radius, bool scorchRim, float scorchAmount, float rimWidth)
        {
            float outer = radius + 0.5f + (scorchRim ? rimWidth : 0f);
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - outer));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(center.x + outer));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - outer));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(center.y + outer));
            if (minX > maxX || minY > maxY) return default;

            bool changed = false;

            for (int y = minY; y <= maxY; y++)
            {
                float dy = y + 0.5f - center.y;
                for (int x = minX; x <= maxX; x++)
                {
                    int i = y * Width + x;
                    if (Pixels[i].a == 0) continue;

                    float dx = x + 0.5f - center.x;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);

                    // Kenarda yarım hücrelik yumuşak geçiş: krater çizgisi pürüzsüz görünür.
                    // Yalnızca alfa düşer; renk korunur ki yumuşak kenarlarda siyah sızmasın.
                    byte coverage = (byte)(Mathf.Clamp01(distance - radius + 0.5f) * 255f);
                    if (coverage < Pixels[i].a)
                    {
                        Pixels[i].a = coverage;
                        changed = true;
                    }
                    else if (scorchRim && distance <= outer && Pixels[i].a >= _solidAlpha)
                    {
                        // Yanık izi B kanalında birikir; kenara yaklaştıkça güçlü
                        float falloff = 1f - Mathf.Clamp01((distance - radius) / Mathf.Max(outer - radius, 0.01f));
                        int scorch = Pixels[i].b + Mathf.RoundToInt(scorchAmount * 255f * falloff);
                        Pixels[i].b = (byte)Mathf.Min(255, scorch);
                        changed = true;
                    }
                }
            }

            return changed ? new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1) : default;
        }

        /// <summary>
        /// Yapının altını doldurur: [x0, x1] hücre aralığında topY'den aşağı, katı zemine kadar her sütunu doldurur;
        /// iki yanda 'feather' hücre boyunca tepe eğimle alçalır (yamaca dökülen toprak yığını).
        /// Derinlik (R) yeni yüzeye göre yazılır. Değişen alanı döner.
        /// </summary>
        public RectInt FillMound(int x0, int x1, int topY, int feather, float slope, int maxDepth)
        {
            int minX = Mathf.Max(0, x0 - feather), maxX = Mathf.Min(Width - 1, x1 + feather);
            int minY = int.MaxValue, maxY = int.MinValue;
            bool changed = false;
            for (int x = minX; x <= maxX; x++)
            {
                int outside = x < x0 ? x0 - x : x > x1 ? x - x1 : 0;
                // Yanlarda yumuşak, yuvarlak bir düşüş
                float t = feather > 0 ? outside / (float)feather : 0f;
                int top = topY - Mathf.RoundToInt(slope * feather * t * t);
                if (top >= Height) top = Height - 1;
                int depth = 0;
                for (int y = top; y >= 0 && depth < maxDepth; y--, depth++)
                {
                    int i = y * Width + x;
                    if (Pixels[i].a >= _solidAlpha && depth > 0) break;
                    byte r = (byte)Mathf.Clamp(depth * 255 / 64, 0, 255);
                    Pixels[i] = new Color32(r, Pixels[i].g, 0, 255);
                    changed = true;
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            }
            return changed ? new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1) : default;
        }
    }
}
