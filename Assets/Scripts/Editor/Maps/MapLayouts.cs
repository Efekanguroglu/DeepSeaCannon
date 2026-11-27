using UnityEngine;

namespace CannonDeepSea.EditorTools.Maps
{
    /// <summary>
    /// Harita şekilleri. Her şekil, piksel biriminde işaretli mesafe döndürür (eksi = katı zemin).
    /// Yalnızca sol yarı tanımlanır; sağ yarı aynası olur, böylece iki taraf da adil başlar.
    /// Her iki kenarda üs kurmak için düz bir yayla bırakılır (x &lt; ~45 piksel).
    /// </summary>
    internal static class MapLayouts
    {
        public const int Width = 320;
        public const int Height = 180;
        public const float Center = Width * 0.5f;

        public delegate float Layout(float x, float y);

        public static readonly Layout[] All =
        {
            Lagoon, CoralGarden, KelpForest, SunkenHarbor, VolcanicTrench,
            PolarSea, CrystalCaves, GlowingAbyss, RockArches, KrakenPit
        };

        // 1) Sığ Lagün: iki yüksek kıyı, ortada geniş vadi
        static float Lagoon(float x, float y)
        {
            float h = Bank(x, 98f, 50f, 40f, 125f) + N(x, 0f, 0.02f, 1f) * 10f + N(x, 0f, 0.09f, 2f) * 3f;
            return Ground(y, h);
        }

        // 2) Mercan Bahçesi: alçak resif, ortada mantar biçimli mercan kuleleri
        static float CoralGarden(float x, float y)
        {
            float h = Bank(x, 88f, 52f, 45f, 100f) + N(x, 0f, 0.05f, 3f) * 5f;
            float d = Ground(y, h);
            d = SmoothUnion(d, Mushroom(x, y, 82f, 52f, 74f, 15f, 4f), 6f);
            d = SmoothUnion(d, Mushroom(x, y, 132f, 52f, 96f, 17f, 5f), 6f);
            return d + N(x, y, 0.08f, 4f) * 3f;
        }

        // 3) Yosun Ormanı: iki yayla, aralarında uzun ince kaya sütunları
        static float KelpForest(float x, float y)
        {
            float h = Bank(x, 92f, 44f, 42f, 95f) + N(x, 0f, 0.04f, 5f) * 5f;
            float d = Ground(y, h);
            d = SmoothUnion(d, Box(x, y, 70f, 70f, 5f, 40f, 4f), 5f);
            d = SmoothUnion(d, Box(x, y, 108f, 78f, 6f, 48f, 5f), 5f);
            d = SmoothUnion(d, Box(x, y, 146f, 64f, 5f, 34f, 4f), 5f);
            return d + N(x, y, 0.1f, 6f) * 2.5f;
        }

        // 4) Batık Liman: düz dip, iskeleler ve ortada içi oyuk batık gemi gövdesi
        static float SunkenHarbor(float x, float y)
        {
            float h = Bank(x, 72f, 42f, 50f, 95f) + N(x, 0f, 0.05f, 7f) * 3f;
            float d = Ground(y, h);
            d = Union(d, Box(x, y, 62f, 96f, 20f, 2.5f, 1f));                 // iskele tahtası
            d = Union(d, Box(x, y, 52f, 82f, 2.2f, 14f, 1f));                 // iskele direkleri
            d = Union(d, Box(x, y, 72f, 78f, 2.2f, 18f, 1f));
            float hull = Box(x, y, Center, 70f, 46f, 22f, 9f);                 // gemi gövdesi
            hull = Subtract(hull, Circle(x, y, Center, 50f, 17f));              // kemerli kapı
            hull = Subtract(hull, Circle(x, y, Center - 26f, 78f, 5f));          // lumbozlar
            d = Union(d, hull);
            return d + N(x, y, 0.09f, 8f) * 1.5f;
        }

        // 5) Volkan Hendeği: yüksek yaylalar, derin hendek, dipte ağzı oyuk volkan
        static float VolcanicTrench(float x, float y)
        {
            float h = Bank(x, 110f, 18f, 45f, 112f) + N(x, 0f, 0.05f, 9f) * 6f;
            float d = Ground(y, h);
            float cone = Ground(y, 70f - Mathf.Abs(x - Center) * 0.95f);
            cone = Subtract(cone, Circle(x, y, Center, 72f, 9f));
            d = SmoothUnion(d, cone, 8f);
            return d + N(x, y, 0.07f, 10f) * 3f;
        }

        // 6) Buzul Denizi: buz tabanı, sarkıtlı buz tavanı, ortada yüzen buz kütlesi
        static float PolarSea(float x, float y)
        {
            float h = Bank(x, 72f, 42f, 45f, 115f) + N(x, 0f, 0.04f, 11f) * 4f;
            float d = Ground(y, h);
            float ceiling = Ceiling(y, 162f + N(x, 0f, 0.05f, 12f) * 6f);
            ceiling = SmoothUnion(ceiling, Ellipse(x, y, 66f, 156f, 6f, 20f), 4f);
            ceiling = SmoothUnion(ceiling, Ellipse(x, y, 118f, 158f, 5f, 16f), 4f);
            d = Union(d, ceiling);
            d = Union(d, Ellipse(x, y, Center, 104f, 26f, 8f));
            return d + N(x, y, 0.08f, 13f) * 1.5f;
        }

        // 7) Kristal Mağaralar: tavanlı mağara, tabandan ve tavandan çıkan kristal sivrileri
        static float CrystalCaves(float x, float y)
        {
            float h = Bank(x, 80f, 50f, 45f, 105f) + N(x, 0f, 0.05f, 14f) * 4f;
            float d = Ground(y, h);
            d = Union(d, Ceiling(y, 170f + N(x, 0f, 0.06f, 15f) * 5f));
            d = Union(d, Spike(x, y, 96f, 52f, 9f, 38f, 0.18f));
            d = Union(d, Spike(x, y, 128f, 50f, 8f, 46f, -0.12f));
            d = Union(d, Spike(x, y, 150f, 52f, 6f, 24f, 0.08f));
            // Tavandan sarkan sivri: noktayı (112, 170) etrafında çevirip yukarı bakan sivriyi kullanır
            d = Union(d, Spike(224f - x, 340f - y, 112f, 170f, 7f, 26f, 0f));
            return d;
        }

        // 8) Işıltılı Uçurum: yüzen adalar, çok aşağıda dip
        static float GlowingAbyss(float x, float y)
        {
            float d = Ground(y, 16f + N(x, 0f, 0.05f, 16f) * 5f);
            float baseIsland = SmoothUnion(Box(x, y, 26f, 86f, 34f, 8f, 6f), Ellipse(x, y, 24f, 74f, 24f, 14f), 6f);
            d = Union(d, baseIsland);
            d = Union(d, SmoothUnion(Ellipse(x, y, 98f, 116f, 16f, 5f), Ellipse(x, y, 98f, 110f, 9f, 7f), 4f));
            d = Union(d, SmoothUnion(Ellipse(x, y, Center, 90f, 30f, 8f), Ellipse(x, y, Center, 80f, 16f, 12f), 6f));
            return d + N(x, y, 0.08f, 17f) * 2f;
        }

        // 9) Kaya Kemerleri: ortada iki tarafı bağlayan büyük doğal kemer
        static float RockArches(float x, float y)
        {
            float h = Bank(x, 90f, 40f, 45f, 112f) + N(x, 0f, 0.05f, 18f) * 5f;
            float d = Ground(y, h);
            float arch = Subtract(Ellipse(x, y, Center, 36f, 72f, 82f), Ellipse(x, y, Center, 36f, 54f, 64f));
            arch = Subtract(arch, Ground(y, 40f)); // yalnızca üst yarı
            d = SmoothUnion(d, arch, 6f);
            d = SmoothUnion(d, Circle(x, y, 64f, 88f, 7f), 3f); // zemine oturan kaya
            return d + N(x, y, 0.07f, 19f) * 2.5f;
        }

        // 10) Kraken Çukuru: yüksek yarlar, ortada dev çukur, kıvrılan dokunaç sırtları
        static float KrakenPit(float x, float y)
        {
            float h = Bank(x, 116f, 72f, 40f, 82f) + N(x, 0f, 0.05f, 20f) * 5f;
            float d = Ground(y, h);
            d = Subtract(d, Circle(x, y, Center, 58f, 46f));
            d = Union(d, Tentacle(x, y));
            return d + N(x, y, 0.08f, 21f) * 2f;
        }

        // ---------- Yardımcılar ----------

        static float N(float x, float y, float frequency, float seed)
            => Mathf.PerlinNoise(x * frequency + seed * 13.1f, y * frequency + seed * 7.7f) - 0.5f;

        /// <summary>Kenarda yayla, ortada vadi: x &lt; bankEnd düz yüksek, x &gt; valleyStart düz alçak.</summary>
        static float Bank(float x, float bankHeight, float valleyHeight, float bankEnd, float valleyStart)
            => Mathf.Lerp(bankHeight, valleyHeight, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(bankEnd, valleyStart, x)));

        static float Ground(float y, float height) => y + 0.5f - height;
        static float Ceiling(float y, float height) => height - (y + 0.5f);

        static float Circle(float x, float y, float cx, float cy, float r)
            => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        }

        static float Box(float x, float y, float cx, float cy, float hx, float hy, float round)
        {
            float dx = Mathf.Abs(x - cx) - hx + round;
            float dy = Mathf.Abs(y - cy) - hy + round;
            float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - round;
        }

        /// <summary>Tabanı (cx, baseY) olan, yukarı doğru incelen ve hafif eğik sivri.</summary>
        static float Spike(float x, float y, float cx, float baseY, float halfWidth, float height, float lean)
        {
            float v = (y - baseY) / height;                       // 0 tabanda, 1 uçta
            float centerX = cx + lean * (y - baseY);
            float w = halfWidth * (1f - Mathf.Clamp01(v));
            float side = Mathf.Abs(x - centerX) - w;
            float vertical = Mathf.Max(baseY - 4f - y, y - (baseY + height));
            return Mathf.Max(side, vertical);
        }

        static float Mushroom(float x, float y, float cx, float groundY, float capY, float capRadius, float stemHalfWidth)
        {
            float stem = Box(x, y, cx, (groundY + capY) * 0.5f, stemHalfWidth, (capY - groundY) * 0.5f, 1f);
            float cap = Ellipse(x, y, cx, capY, capRadius, capRadius * 0.55f);
            return SmoothUnion(stem, cap, 3f);
        }

        // Dipten çıkıp yukarıda kıvrılan, giderek incelen dokunaç (çemberler zinciri)
        static float Tentacle(float x, float y)
        {
            float best = float.MaxValue;
            const int steps = 26;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float px = 104f + 38f * t + 10f * Mathf.Sin(t * Mathf.PI * 1.5f);
                float py = 10f + 92f * t;
                if (t > 0.75f)
                {
                    float k = (t - 0.75f) / 0.25f;               // uçta kıvrılma
                    px += Mathf.Sin(k * Mathf.PI) * 14f;
                    py -= k * k * 10f;
                }
                float r = Mathf.Lerp(10f, 2.5f, t);
                best = Mathf.Min(best, Circle(x, y, px, py, r));
            }
            return best;
        }

        static float Union(float a, float b) => Mathf.Min(a, b);
        static float Subtract(float a, float b) => Mathf.Max(a, -b);

        static float SmoothUnion(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }
    }
}
