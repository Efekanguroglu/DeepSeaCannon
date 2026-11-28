using System.IO;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools.Art
{
    /// <summary>İşaretli uzaklık: noktanın şekle uzaklığı (içeride negatif), dünya biriminde.</summary>
    public delegate float Sdf(Vector2 p);

    /// <summary>Çizimlerde kullanılan temel şekiller ve birleştirme işlemleri.</summary>
    public static class Shape
    {
        public static Sdf Circle(Vector2 c, float r) => p => (p - c).magnitude - r;

        public static Sdf Ellipse(Vector2 c, Vector2 radii) => p =>
        {
            Vector2 q = p - c;
            float k = new Vector2(q.x / radii.x, q.y / radii.y).magnitude;
            return (k - 1f) * Mathf.Min(radii.x, radii.y);
        };

        /// <summary>Köşeleri yuvarlatılmış, istenirse döndürülmüş kutu (size: tam boyut).</summary>
        public static Sdf Box(Vector2 c, Vector2 size, float round = 0f, float angle = 0f) => p =>
        {
            Vector2 q = Rotate(p - c, -angle);
            Vector2 half = size * 0.5f;
            Vector2 d = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)) - half + new Vector2(round, round);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude
                 + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
        };

        public static Sdf Segment(Vector2 a, Vector2 b, float radius) => Taper(a, b, radius, radius);

        /// <summary>Kalınlığı a'dan b'ye değişen çubuk (yosun, dal).</summary>
        public static Sdf Taper(Vector2 a, Vector2 b, float ra, float rb) => p =>
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - Mathf.Lerp(ra, rb, h);
        };

        /// <summary>Köşe noktalarıyla çokgen (içbükey olabilir).</summary>
        public static Sdf Polygon(params Vector2[] v) => p =>
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-6f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        };

        /// <summary>Noktalardan geçen, sabit kalınlıkta çizgi (spiral, kıvrım).</summary>
        public static Sdf Polyline(float radius, params Vector2[] points) => p =>
        {
            float d = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 pa = p - points[i], ba = points[i + 1] - points[i];
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
                d = Mathf.Min(d, (pa - ba * h).magnitude);
            }
            return d - radius;
        };

        public static Sdf Union(params Sdf[] shapes) => p =>
        {
            float d = float.MaxValue;
            foreach (Sdf s in shapes) d = Mathf.Min(d, s(p));
            return d;
        };

        public static Sdf SmoothUnion(Sdf a, Sdf b, float k) => p =>
        {
            float da = a(p), db = b(p);
            float h = Mathf.Clamp01(0.5f + 0.5f * (db - da) / k);
            return Mathf.Lerp(db, da, h) - k * h * (1f - h);
        };

        public static Sdf Subtract(Sdf a, Sdf b) => p => Mathf.Max(a(p), -b(p));
        public static Sdf Intersect(Sdf a, Sdf b) => p => Mathf.Max(a(p), b(p));
        public static Sdf Inflate(Sdf a, float r) => p => a(p) - r;
        public static Sdf Move(Sdf a, Vector2 t) => p => a(p - t);

        /// <summary>Şeklin kenarı boyunca w kalınlığında bant.</summary>
        public static Sdf Ring(Sdf a, float w) => p => Mathf.Abs(a(p)) - w * 0.5f;

        /// <summary>Merkezden dışa açılan spiral noktaları (Van Gogh kıvrımı için).</summary>
        public static Vector2[] Spiral(Vector2 center, float r0, float r1, float turns, int steps, float startAngle = 0f)
        {
            var pts = new Vector2[steps];
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)(steps - 1);
                float a = startAngle + t * turns * Mathf.PI * 2f;
                float r = Mathf.Lerp(r0, r1, t);
                pts[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return pts;
        }

        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }
    }

    /// <summary>Bir parçanın cel-shading ayarı (değerler dünya birimi).</summary>
    public struct Style
    {
        public float Outline;     // dış çizgi kalınlığı; 0 = çizgisiz
        public float Shadow;      // gölge bandı genişliği
        public float Rim;         // kenar parlaması genişliği
        public float RimStrength; // 0–1

        public Style(float outline, float shadow, float rim = 0.035f, float rimStrength = 0.55f)
        {
            Outline = outline;
            Shadow = shadow;
            Rim = rim;
            RimStrength = rimStrength;
        }
    }

    /// <summary>
    /// Bir sprite'ın çizildiği tuval. Koordinatlar dünya birimidir; (0,0) sprite'ın pivotu.
    /// Her parça aynı kuralla boyanır: lacivert dış çizgi, sağ alta düşen soğuk gölge bandı, sol üstte ışık.
    /// </summary>
    public sealed class ArtCanvas
    {
        static readonly Vector2 ToLight = new Vector2(-0.55f, 0.83f).normalized; // sol üst

        readonly int _w, _h;
        readonly float _ppu;
        readonly Vector2 _min;
        readonly Color[] _px;

        public Color OutlineColor = new Color(0.10f, 0.08f, 0.18f, 1f);
        public Color ShadowTint = new Color(0.70f, 0.66f, 0.86f, 1f);
        public Color RimColor = new Color(0.78f, 0.96f, 1f, 1f);

        /// <summary>Açıksa her şey düz siyah çizilir (siluet sayfası için).</summary>
        public bool Silhouette;

        public ArtCanvas(Rect area, float ppu)
        {
            _ppu = ppu;
            _min = area.min;
            _w = Mathf.Max(1, Mathf.CeilToInt(area.width * ppu));
            _h = Mathf.Max(1, Mathf.CeilToInt(area.height * ppu));
            _px = new Color[_w * _h];
        }

        public int Width => _w;
        public int Height => _h;

        float Coverage(float d) => Mathf.Clamp01(0.5f - d * _ppu);

        Vector2 PointAt(int x, int y) => _min + new Vector2((x + 0.5f) / _ppu, (y + 0.5f) / _ppu);

        void Over(int i, Color c, float a)
        {
            if (Silhouette) c = new Color(0f, 0f, 0f, c.a);
            a *= c.a;
            if (a <= 0f) return;
            Color d = _px[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 0f) return;
            float k = d.a * (1f - a);
            _px[i] = new Color(
                (c.r * a + d.r * k) / outA,
                (c.g * a + d.g * k) / outA,
                (c.b * a + d.b * k) / outA,
                outA);
        }

        /// <summary>Su altı fırçası: anime çizgi + cel gölge, Van Gogh fırça darbeleri, gerçekçi doku ve su ışığı.</summary>
        public float Brush = 1f;
        /// <summary>Yosun ve kir lekelerinin yoğunluğu (0: yok).</summary>
        public float Weathering = 1f;
        /// <summary>Kostik (su ışığı) desenlerinin gücü.</summary>
        public float Caustics = 1f;
        /// <summary>Su altı renk ayarı: biraz soluk ve deniz rengine kayık.</summary>
        public Color WaterTint = new Color(0.86f, 0.97f, 1f, 1f);
        public Color AlgaeColor = new Color(0.20f, 0.36f, 0.28f, 1f);
        /// <summary>Renklerin ne kadar soldurulacağı (0: hiç).</summary>
        public float Desaturate = 0.18f;
        public int Seed = 7;

        static float Noise(float x, float y) => Mathf.PerlinNoise(x + 37.1f, y + 11.7f);

        Vector2 Gradient(Sdf shape, Vector2 p)
        {
            float e = 0.5f / _ppu;
            float dx = shape(p + new Vector2(e, 0f)) - shape(p - new Vector2(e, 0f));
            float dy = shape(p + new Vector2(0f, e)) - shape(p - new Vector2(0f, e));
            Vector2 g = new Vector2(dx, dy);
            return g.sqrMagnitude > 1e-12f ? g.normalized : Vector2.up;
        }

        Color Grade(Color c)
        {
            if (Silhouette) return c;
            float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            Color g = Color.Lerp(c, new Color(l, l, l, c.a), Desaturate); // biraz soluk
            g = new Color(g.r * WaterTint.r, g.g * WaterTint.g, g.b * WaterTint.b, c.a);
            return g;
        }

        /// <summary>Parça: renkli ve yer yer incelen çizgi, iki kademeli yumuşak gölge, fırça izi, doku, yosun, su ışığı.</summary>
        public void Part(Sdf shape, Color fill, Style style)
        {
            float px = 1f / _ppu;
            Color baseFill = Grade(fill);
            Color shade = Grade(new Color(fill.r * ShadowTint.r, fill.g * ShadowTint.g, fill.b * ShadowTint.b, fill.a));
            Color deep = Color.Lerp(shade, new Color(0.05f, 0.12f, 0.16f, fill.a), 0.35f);
            Color rim = Color.Lerp(baseFill, RimColor, 0.65f);
            rim.a = fill.a;
            // Çizgi rengi: parçanın kendi renginin koyusu, deniz koyuluğuna karışmış (siyah kontur yok)
            Color line = Color.Lerp(new Color(fill.r * 0.32f, fill.g * 0.36f, fill.b * 0.40f, 1f), OutlineColor, 0.55f);
            float outline = style.Outline * 0.75f;
            float seed = Seed * 13.37f;

            for (int y = 0; y < _h; y++)
            {
                for (int x = 0; x < _w; x++)
                {
                    Vector2 p = PointAt(x, y);
                    float d = shape(p);
                    if (d > outline * 1.3f + px) continue;
                    int i = y * _w + x;
                    Vector2 n = Gradient(shape, p);
                    float shadowSide = Mathf.Clamp01(0.5f - Vector2.Dot(n, ToLight) * 0.5f);

                    if (outline > 0f)
                    {
                        // Anime çizgisi: aydınlık tarafta ince, gölge tarafında kalın
                        float w = outline * Mathf.Lerp(0.55f, 1.3f, shadowSide);
                        Over(i, line, Coverage(d - w));
                    }
                    float cov = Coverage(d);
                    if (cov <= 0f) continue;
                    if (Silhouette) { Over(i, fill, cov); continue; }

                    Color c = baseFill;
                    float shadow = 0f;
                    if (style.Shadow > 0f)
                    {
                        // İki kademeli yumuşak cel gölge
                        float s1 = 1f - Coverage(shape(p - ToLight * style.Shadow));
                        float s2 = 1f - Coverage(shape(p - ToLight * style.Shadow * 2.2f));
                        shadow = Mathf.SmoothStep(0f, 1f, s1);
                        c = Color.Lerp(baseFill, shade, shadow * 0.85f);
                        c = Color.Lerp(c, deep, Mathf.SmoothStep(0f, 1f, s2) * 0.35f);
                    }

                    // Van Gogh fırçası: biçimin çevresi boyunca uzanan kısa darbeler
                    Vector2 t = new Vector2(-n.y, n.x);
                    float along = Vector2.Dot(p, t) * 3.2f;
                    float across = Vector2.Dot(p, n) * 34f;
                    float stroke = Noise(along + seed, across) - 0.5f;
                    float grain = Noise(p.x * 40f + seed, p.y * 40f) - 0.5f;
                    float lum = 1f + (stroke * 0.16f + grain * 0.07f) * Brush;
                    c = new Color(c.r * lum, c.g * lum, c.b * lum, c.a);

                    // Gerçekçi yıpranma: alt kısımlarda yosun ve kir lekeleri
                    if (Weathering > 0f)
                    {
                        float low = Mathf.Clamp01(1f - (p.y - _min.y) / Mathf.Max(0.3f, _h / _ppu * 0.6f));
                        float patch = Noise(p.x * 5f + seed * 0.3f, p.y * 5f);
                        float algae = Mathf.SmoothStep(0.55f, 0.75f, patch) * low * 0.55f * Weathering;
                        c = Color.Lerp(c, Grade(AlgaeColor), algae * (0.6f + 0.4f * shadow));
                        float speck = Noise(p.x * 26f, p.y * 26f + seed);
                        if (speck > 0.78f) c = Color.Lerp(c, Grade(new Color(0.85f, 0.88f, 0.82f, 1f)), (speck - 0.78f) * 1.6f * low * Weathering);
                    }

                    // Kenar ışığı (yukarıdan gelen su ışığı, soğuk)
                    if (style.Rim > 0f && style.RimStrength > 0f)
                    {
                        float r = (1f - Coverage(shape(p + ToLight * style.Rim))) * (1f - shadow) * style.RimStrength;
                        c = Color.Lerp(c, rim, r);
                    }

                    // Kostik: aydınlık yüzeylerde kıvrımlı ışık ağları
                    if (Caustics > 0f)
                    {
                        float k1 = Noise(p.x * 3.4f + seed, p.y * 3.4f);
                        float k2 = Noise(p.x * 3.4f + 5.2f, p.y * 3.4f + seed);
                        float web = Mathf.Clamp01(1f - Mathf.Abs(k1 - k2) * 14f);
                        float lit = (1f - shadow) * Mathf.Clamp01(Vector2.Dot(n, ToLight) * 0.5f + 0.6f);
                        c = Color.Lerp(c, Color.Lerp(c, RimColor, 0.6f), web * lit * 0.28f * Caustics);
                    }

                    c.a = fill.a;
                    Over(i, c, cov);
                }
            }
        }

        /// <summary>Düz renk (çizgi, desen, delik). clip verilirse yalnızca onun içine boyar.</summary>
        public void Ink(Sdf shape, Color color, Sdf clip = null)
        {
            float px = 1f / _ppu;
            for (int y = 0; y < _h; y++)
            {
                for (int x = 0; x < _w; x++)
                {
                    Vector2 p = PointAt(x, y);
                    float d = shape(p);
                    if (d > px) continue;
                    float cov = Coverage(d);
                    if (clip != null) cov *= Coverage(clip(p));
                    if (cov > 0f) Over(y * _w + x, color, cov);
                }
            }
        }

        /// <summary>Kenara doğru yumuşakça sönen ışıltı.</summary>
        public void Glow(Vector2 center, float radius, Color color)
        {
            for (int y = 0; y < _h; y++)
            {
                for (int x = 0; x < _w; x++)
                {
                    float t = 1f - (PointAt(x, y) - center).magnitude / radius;
                    if (t <= 0f) continue;
                    Over(y * _w + x, color, t * t);
                }
            }
        }

        /// <summary>PNG olarak kaydeder ve sprite olarak içe aktarır. pivot: dünya biriminde, tuvalin pivotuna göre (0,0).</summary>
        public void SaveSprite(string assetPath, Vector2 pivot)
        {
            var texture = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            texture.SetPixels(_px);
            texture.Apply();
            string folder = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder)) Directory.CreateDirectory(folder);
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = _ppu;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2((pivot.x - _min.x) * _ppu / _w, (pivot.y - _min.y) * _ppu / _h);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        /// <summary>Ham PNG olarak kaydeder (içe aktarmadan; ör. proje dışındaki Docs klasörüne).</summary>
        public void SavePng(string fullPath, Color background)
        {
            var texture = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            var flat = new Color[_px.Length];
            for (int i = 0; i < _px.Length; i++) flat[i] = Color.Lerp(background, new Color(_px[i].r, _px[i].g, _px[i].b, 1f), _px[i].a);
            texture.SetPixels(flat);
            texture.Apply();
            string folder = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder)) Directory.CreateDirectory(folder);
            File.WriteAllBytes(fullPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}
