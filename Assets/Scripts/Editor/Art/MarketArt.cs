using CannonDeepSea.Art;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools.Art
{
    /// <summary>
    /// Batık Pazarı (mağaza) ve menü arayüzünün çizimleri: tente, raflı tezgâh, tabela,
    /// dükkâncı Bay Yengeç, fiyat etiketi, harita rulosu ve dokuz parçalı panel/kart/düğme/balon sprite'ları.
    /// Menü: Cannon DeepSea > Çizimler > Pazar ve Arayüz Çizimlerini Üret.
    /// </summary>
    public static class MarketArt
    {
        const string Root = "Assets/Sprites/Art/";
        const float Ppu = 128f;

        static readonly Style Big = new Style(0.032f, 0.2f, 0.045f, 0.55f);
        static readonly Style Medium = new Style(0.028f, 0.11f, 0.035f, 0.55f);
        static readonly Style Small = new Style(0.022f, 0.045f, 0.02f, 0.5f);
        static Style Flat(float outline) => new Style(outline, 0f, 0f, 0f);
        static Color A(Color c, float a) { c.a = a; return c; }
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        static Vector2 V(float x, float y) => new Vector2(x, y);

        // Pazarın sıcak renkleri (deniz paletinin yanında tezgâh sıcak dursun)
        static readonly Color Canvas = C(0.80f, 0.36f, 0.30f);
        static readonly Color Cream = C(0.95f, 0.86f, 0.66f);
        static readonly Color Beam = C(0.86f, 0.62f, 0.36f);
        static readonly Color Frame = C(0.40f, 0.26f, 0.20f);
        static readonly Color FrameLight = C(0.56f, 0.38f, 0.27f);
        static readonly Color Back = C(0.10f, 0.25f, 0.29f);
        static readonly Color Shelf = C(0.74f, 0.52f, 0.33f);
        static readonly Color CrabRed = C(0.88f, 0.36f, 0.30f);
        static readonly Color CrabLight = C(0.99f, 0.60f, 0.46f);
        static readonly Color CrabDark = C(0.62f, 0.20f, 0.18f);
        static readonly Color Straw = C(0.90f, 0.74f, 0.44f);
        static readonly Color Apron = C(0.16f, 0.31f, 0.33f);

        static ArtPalette P;

        [MenuItem("Cannon DeepSea/Çizimler/Pazar ve Arayüz Çizimlerini Üret")]
        public static void Generate()
        {
            P = BuildingArt.LoadPalette();

            Save("Pazar/Tente", new Rect(-3.95f, -0.62f, 7.9f, 1.24f), Awning);
            Save("Pazar/Tezgah", new Rect(-3.2f, -2.07f, 6.4f, 4.14f), Stall);
            Save("Pazar/Tabela", new Rect(-1.5f, -0.32f, 3.0f, 0.64f), Sign);
            Save("Pazar/BayYengec", new Rect(-1.65f, -1.7f, 3.3f, 3.4f), Shopkeeper);
            Save("Pazar/Tezgah On", new Rect(-1.95f, -0.82f, 3.9f, 1.86f), Counter);
            Save("Pazar/Etiket", new Rect(-0.34f, -0.24f, 0.68f, 0.58f), Tag);
            Save("Pazar/Vitrin", new Rect(-0.7f, -0.7f, 1.4f, 1.4f), c => c.Glow(V(0f, 0f), 0.68f, A(P.glowWarm, 0.55f)));
            Save("Arayuz/HaritaRulosu", new Rect(-0.42f, -0.42f, 0.84f, 0.84f), MapScroll);

            Slice("Arayuz/Panel", 0.22f, 0.03f, C(0.06f, 0.17f, 0.22f), 0.94f, C(0.47f, 0.86f, 0.78f), null);
            Slice("Arayuz/Kart", 0.15f, 0.022f, C(0.11f, 0.27f, 0.32f), 0.96f, C(0.36f, 0.64f, 0.63f), null);
            Slice("Arayuz/KartSecili", 0.15f, 0.03f, C(0.14f, 0.33f, 0.36f), 0.98f, C(0.98f, 0.84f, 0.48f), null);
            Slice("Arayuz/Dugme", 0.16f, 0.026f, C(0.12f, 0.31f, 0.36f), 0.97f, C(0.93f, 0.84f, 0.62f), C(0.17f, 0.40f, 0.44f));
            Slice("Arayuz/Balon", 0.2f, 0.035f, C(0.99f, 0.95f, 0.85f), 1f, C(0.42f, 0.27f, 0.20f), null);
            Save("Arayuz/BalonKuyrugu", new Rect(-0.3f, -0.36f, 0.6f, 0.4f), BubbleTail);
            Save("Arayuz/AkintiOku", new Rect(-0.5f, -0.3f, 1f, 0.6f), CurrentArrow);
            Save("Arayuz/IkonDaire", new Rect(-0.42f, -0.42f, 0.84f, 0.84f), IconDisk);

            AssetDatabase.SaveAssets();
            Debug.Log("[Çizimler] Pazar ve arayüz çizimleri üretildi.");
        }

        static ArtCanvas New(Rect area) => new ArtCanvas(area, Ppu)
        {
            OutlineColor = P.outline,
            ShadowTint = P.shadowTint,
            RimColor = P.rim,
            Weathering = 0.15f,
            Caustics = 0.25f,
            Desaturate = 0.04f,
            WaterTint = new Color(0.97f, 1f, 1f, 1f)
        };

        static void Save(string name, Rect area, System.Action<ArtCanvas> draw)
        {
            ArtCanvas c = New(area);
            draw(c);
            c.SaveSprite(Root + name + ".png", Vector2.zero);
        }

        /// <summary>Dokuz parçalı, düz boyalı yuvarlak kutu (kenarlık + dolgu, isteğe bağlı üst yarı açık ton).</summary>
        static void Slice(string name, float round, float border, Color fill, float alpha, Color edge, Color? top)
        {
            var area = new Rect(-0.5f, -0.5f, 1f, 1f);
            var c = new ArtCanvas(area, Ppu);
            Sdf box = Shape.Box(V(0f, 0f), V(0.97f, 0.97f), round);
            c.Ink(box, A(fill, alpha));
            if (top.HasValue)
                c.Ink(Shape.Intersect(Shape.Inflate(box, -border), Shape.Box(V(0f, 0.26f), V(1f, 0.48f))), A(top.Value, alpha));
            c.Ink(Shape.Ring(Shape.Inflate(box, -border * 0.5f), border), edge);
            string path = Root + name + ".png";
            c.SaveSprite(path, Vector2.zero);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            float px = (round + border) * Ppu + 4f;
            importer.spriteBorder = new Vector4(px, px, px, px);
            importer.SaveAndReimport();
        }

        // ---------------- Tente ----------------

        static void Awning(ArtCanvas c)
        {
            const float top = 0.26f, bottom = -0.2f, left = -3.72f, right = 3.62f;
            const float stripe = 0.5f;

            // Kumaş: altı fistolu, sol ucu rüzgârda kıvrılmış gibi eğik
            var scallops = new System.Collections.Generic.List<Sdf>
            {
                Shape.Polygon(V(left, top), V(right, top), V(right, bottom), V(left + 0.42f, bottom))
            };
            for (float x = left + 0.42f + stripe * 0.5f; x < right; x += stripe)
                scallops.Add(Shape.Circle(V(x, bottom), stripe * 0.5f));
            Sdf canvas = Shape.Intersect(Shape.Union(scallops.ToArray()), Shape.Box(V((left + right) * 0.5f, 0f), V(right - left, 1.2f)));
            c.Part(canvas, Canvas, Big);
            Sdf inside = Shape.Inflate(canvas, -0.03f);
            for (float x = left + 0.42f + stripe; x < right; x += stripe * 2f)
            {
                Sdf band = Shape.Polygon(V(x - 0.18f, top), V(x + stripe - 0.18f, top), V(x + stripe, bottom - 0.3f), V(x, bottom - 0.3f));
                c.Ink(Shape.Intersect(band, inside), A(Cream, 0.95f));
            }
            // Kumaş kıvrımı: her şeridin sağında yumuşak gölge, solunda ışık
            for (float x = left + 0.42f; x < right; x += stripe)
            {
                c.Ink(Shape.Intersect(Shape.Polygon(V(x + 0.3f, top), V(x + 0.32f, top), V(x + 0.5f, bottom - 0.3f), V(x + 0.42f, bottom - 0.3f)), inside), A(P.outline, 0.16f));
                c.Ink(Shape.Intersect(Shape.Polygon(V(x - 0.12f, top), V(x - 0.08f, top), V(x + 0.06f, bottom - 0.3f), V(x + 0.02f, bottom - 0.3f)), inside), A(Color.white, 0.12f));
            }
            // Fisto kenarında hafif koyu bant
            c.Ink(Shape.Intersect(inside, Shape.Box(V(0f, bottom - 0.2f), V(8f, 0.14f))), A(P.outline, 0.18f));

            // Kiriş
            Sdf beam = Shape.Box(V(-0.02f, 0.39f), V(7.78f, 0.24f), 0.05f);
            c.Part(beam, Beam, Medium);
            Sdf beamIn = Shape.Inflate(beam, -0.03f);
            for (float x = -3.6f; x < 3.8f; x += 0.9f)
                c.Ink(Shape.Box(V(x, 0.39f), V(0.012f, 0.24f)), A(Frame, 0.45f), beamIn);
            c.Ink(Shape.Box(V(0f, 0.47f), V(7.8f, 0.03f)), A(Color.white, 0.25f), beamIn);
            foreach (float x in new[] { -3.72f, 3.68f })
            {
                c.Part(Shape.Circle(V(x, 0.39f), 0.1f), P.brass, Small);
                c.Ink(Shape.Circle(V(x - 0.02f, 0.41f), 0.035f), A(Color.white, 0.6f));
            }
            // Kirişte midye kabukları ve sarkan bir yosun
            foreach (Vector3 b in new[] { new Vector3(2.9f, 0.31f, 0.05f), new Vector3(3.02f, 0.29f, 0.035f), new Vector3(-2.4f, 0.32f, 0.04f) })
                c.Part(Shape.Circle(V(b.x, b.y), b.z), P.stoneLight, Flat(0.012f));
            c.Part(Shape.Polyline(0.022f, V(3.3f, 0.3f), V(3.34f, 0.1f), V(3.28f, -0.1f), V(3.33f, -0.3f), V(3.29f, -0.46f)), P.seaweed, Small);
            c.Part(Shape.Box(V(3.38f, -0.18f), V(0.14f, 0.04f), 0.02f, 30f), P.seaweedLight, Flat(0.01f));
        }

        // ---------------- Tezgâh ----------------

        static void Stall(ArtCanvas c)
        {
            Sdf back = Shape.Box(V(0f, 0f), V(6.1f, 3.86f), 0.12f);
            c.Part(back, Back, Flat(0f));
            // Arka tahtalar ve derin köşe gölgesi
            for (float x = -2.6f; x < 3f; x += 0.65f)
                c.Ink(Shape.Box(V(x, 0f), V(0.014f, 3.9f)), A(P.outline, 0.22f), back);
            c.Glow(V(0f, 0.2f), 2.6f, A(C(0.2f, 0.42f, 0.44f), 0.35f));

            // Raflar (gölgeleriyle)
            foreach (float y in new[] { 0.62f, -0.64f })
            {
                c.Ink(Shape.Box(V(0f, y - 0.12f), V(5.8f, 0.1f)), A(P.outline, 0.35f));
                c.Part(Shape.Box(V(0f, y), V(5.86f, 0.13f), 0.03f), Shelf, Medium);
                c.Ink(Shape.Box(V(0f, y + 0.045f), V(5.8f, 0.02f)), A(Color.white, 0.25f));
                foreach (float x in new[] { -2.4f, 2.4f })
                    c.Part(Shape.Polygon(V(x - 0.12f, y - 0.06f), V(x + 0.12f, y - 0.06f), V(x, y - 0.3f)), FrameLight, Small);
            }

            TopShelf(c, 0.685f);
            BottomShelf(c, -1.86f);

            // İnce krem iç çerçeve ve kalın ahşap dış çerçeve
            c.Ink(Shape.Ring(Shape.Box(V(0f, 0f), V(5.84f, 3.62f), 0.09f), 0.035f), A(Cream, 0.85f));
            Sdf frame = Shape.Ring(Shape.Box(V(0f, 0f), V(6.12f, 3.92f), 0.16f), 0.24f);
            c.Part(frame, Frame, Big);
            Sdf frameIn = Shape.Inflate(frame, -0.03f);
            c.Ink(Shape.Ring(Shape.Box(V(0f, 0f), V(6.12f, 3.92f), 0.16f), 0.025f), A(FrameLight, 0.8f), frameIn);
            foreach (Vector2 k in new[] { V(-2.95f, 1.86f), V(2.95f, 1.86f), V(-2.95f, -1.86f), V(2.95f, -1.86f) })
            {
                c.Part(Shape.Box(k, V(0.34f, 0.34f), 0.06f), P.brass, Small);
                c.Ink(Shape.Circle(k, 0.04f), P.brassDark);
            }
            for (float x = -2.2f; x < 2.4f; x += 0.73f)
            {
                c.Ink(Shape.Circle(V(x, 1.9f), 0.028f), P.brassDark);
                c.Ink(Shape.Circle(V(x, -1.9f), 0.028f), P.brassDark);
            }
            // Alt köşelerde mercan ve midye
            c.Part(Shape.Union(
                Shape.Taper(V(-2.8f, -2.0f), V(-2.68f, -1.62f), 0.06f, 0.03f),
                Shape.Taper(V(-2.74f, -1.84f), V(-2.52f, -1.7f), 0.04f, 0.025f),
                Shape.Circle(V(-2.67f, -1.6f), 0.04f), Shape.Circle(V(-2.5f, -1.69f), 0.032f)), P.coral, Small);
            foreach (Vector3 b in new[] { new Vector3(2.62f, -1.96f, 0.06f), new Vector3(2.48f, -1.98f, 0.04f), new Vector3(2.74f, -1.9f, 0.035f) })
                c.Part(Shape.Circle(V(b.x, b.y), b.z), P.stoneLight, Flat(0.012f));
        }

        static void Jar(ArtCanvas c, float x, float floor, Color liquid, float h)
        {
            Sdf glass = Shape.Box(V(x, floor + h * 0.5f), V(0.44f, h), 0.12f);
            c.Part(glass, A(C(0.55f, 0.75f, 0.76f), 1f), Small);
            c.Ink(Shape.Intersect(Shape.Inflate(glass, -0.03f), Shape.Box(V(x, floor + h * 0.3f), V(1f, h * 0.6f))), A(liquid, 0.95f));
            c.Ink(Shape.Box(V(x - 0.12f, floor + h * 0.58f), V(0.05f, h * 0.55f), 0.025f), A(Color.white, 0.45f));
            c.Part(Shape.Box(V(x, floor + h + 0.04f), V(0.3f, 0.12f), 0.03f), FrameLight, Small);
            c.Ink(Shape.Box(V(x, floor + h * 0.62f), V(0.26f, 0.16f), 0.02f), A(Cream, 0.9f));
            c.Ink(Shape.Box(V(x, floor + h * 0.62f), V(0.16f, 0.02f)), A(Frame, 0.7f));
        }

        static void Scallop(ArtCanvas c, float x, float floor, float r, Color color)
        {
            Sdf shell = Shape.Intersect(Shape.Ellipse(V(x, floor + 0.02f), V(r, r * 0.95f)), Shape.Box(V(x, floor + r * 0.5f + 0.02f), V(r * 2.2f, r)));
            c.Part(shell, color, Small);
            Sdf inside = Shape.Inflate(shell, -0.015f);
            for (int i = 1; i < 8; i++)
            {
                float a = Mathf.PI * i / 8f;
                c.Ink(Shape.Segment(V(x, floor + 0.03f), V(x + Mathf.Cos(a) * r, floor + Mathf.Sin(a) * r), 0.008f), A(P.outline, 0.35f), inside);
            }
            c.Part(Shape.Box(V(x, floor + 0.05f), V(r * 0.5f, 0.08f), 0.02f), color, Flat(0.012f));
        }

        static void TopShelf(ArtCanvas c, float floor)
        {
            Jar(c, -2.4f, floor, C(0.35f, 0.62f, 0.50f), 0.58f);
            Jar(c, -1.65f, floor, C(0.55f, 0.42f, 0.66f), 0.66f);
            Jar(c, 2.42f, floor, C(0.42f, 0.66f, 0.74f), 0.62f);
            Scallop(c, -0.7f, floor, 0.36f, Cream);
            Scallop(c, -0.12f, floor, 0.24f, C(0.92f, 0.78f, 0.64f));
            // Koni kabuk
            Sdf cone = Shape.Polygon(V(0.62f, floor), V(1.08f, floor), V(0.86f, floor + 0.5f));
            c.Part(cone, C(0.90f, 0.82f, 0.66f), Small);
            for (int i = 1; i < 4; i++)
                c.Ink(Shape.Segment(V(0.62f + i * 0.06f, floor + i * 0.12f), V(1.08f - i * 0.06f, floor + i * 0.12f + 0.04f), 0.01f), A(Frame, 0.45f), cone);
            // Küçük pusula
            c.Part(Shape.Circle(V(1.62f, floor + 0.2f), 0.2f), P.brass, Small);
            c.Part(Shape.Circle(V(1.62f, floor + 0.2f), 0.14f), Cream, Flat(0.01f));
            c.Ink(Shape.Polygon(V(1.62f, floor + 0.33f), V(1.66f, floor + 0.2f), V(1.62f, floor + 0.07f), V(1.58f, floor + 0.2f)), CrabDark);
        }

        static void BottomShelf(ArtCanvas c, float floor)
        {
            // Zıpkın: halat sargılı sap, kancalı uç
            Sdf shaft = Shape.Segment(V(-2.6f, floor + 0.5f), V(-0.55f, floor + 0.5f), 0.04f);
            c.Part(shaft, C(0.62f, 0.46f, 0.30f), Small);
            foreach (float x in new[] { -2.1f, -1.75f, -1.4f })
                c.Part(Shape.Box(V(x, floor + 0.5f), V(0.07f, 0.12f), 0.015f), CrabDark, Flat(0.01f));
            Sdf head = Shape.Union(
                Shape.Polygon(V(-0.6f, floor + 0.56f), V(-0.2f, floor + 0.5f), V(-0.6f, floor + 0.44f)),
                Shape.Polyline(0.022f, V(-0.5f, floor + 0.5f), V(-0.32f, floor + 0.72f)),
                Shape.Polyline(0.022f, V(-0.5f, floor + 0.5f), V(-0.32f, floor + 0.28f)));
            c.Part(head, P.metalLight, Small);

            // Sandık
            Sdf chest = Shape.Box(V(1.55f, floor + 0.38f), V(1.3f, 0.74f), 0.06f);
            c.Part(chest, C(0.50f, 0.32f, 0.22f), Medium);
            Sdf lid = Shape.Intersect(chest, Shape.Box(V(1.55f, floor + 0.62f), V(1.4f, 0.26f)));
            c.Ink(lid, A(C(0.60f, 0.40f, 0.27f), 1f));
            c.Ink(Shape.Box(V(1.55f, floor + 0.49f), V(1.3f, 0.03f)), A(P.outline, 0.6f), chest);
            foreach (float x in new[] { 1.05f, 2.05f })
                c.Part(Shape.Box(V(x, floor + 0.38f), V(0.1f, 0.76f), 0.02f), P.brass, Flat(0.012f));
            c.Part(Shape.Box(V(1.55f, floor + 0.44f), V(0.18f, 0.22f), 0.03f), P.brass, Small);
            c.Ink(Shape.Circle(V(1.55f, floor + 0.44f), 0.03f), P.outline);
            c.Glow(V(1.55f, floor + 0.5f), 0.4f, A(P.glowWarm, 0.25f));

            // Dürülü harita şişesi
            Sdf bottle = Shape.SmoothUnion(Shape.Ellipse(V(0.25f, floor + 0.22f), V(0.34f, 0.2f)), Shape.Box(V(0.66f, floor + 0.26f), V(0.3f, 0.09f), 0.03f), 0.05f);
            c.Part(bottle, C(0.45f, 0.66f, 0.56f), Small);
            c.Ink(Shape.Box(V(0.2f, floor + 0.22f), V(0.4f, 0.12f), 0.05f), A(Cream, 0.9f), Shape.Inflate(bottle, -0.03f));
            c.Part(Shape.Box(V(0.84f, floor + 0.26f), V(0.08f, 0.1f), 0.02f), FrameLight, Flat(0.01f));
            c.Ink(Shape.Ellipse(V(0.16f, floor + 0.33f), V(0.18f, 0.03f)), A(Color.white, 0.5f));
        }

        // ---------------- Tabela ----------------

        static void Sign(ArtCanvas c)
        {
            Sdf plate = Shape.Polygon(V(-1.42f, 0.26f), V(1.42f, 0.26f), V(1.28f, -0.26f), V(-1.28f, -0.26f));
            c.Part(Shape.Inflate(plate, 0.04f), Frame, Medium);
            c.Part(plate, C(0.93f, 0.80f, 0.58f), Small);
            c.Ink(Shape.Ring(Shape.Inflate(plate, -0.05f), 0.015f), A(Frame, 0.5f));
            foreach (float x in new[] { -1.25f, 1.25f })
                c.Ink(Shape.Circle(V(x * 0.98f, 0f), 0.03f), P.brassDark);
        }

        // ---------------- Dükkâncı Bay Yengeç ----------------

        static void Shopkeeper(ArtCanvas c)
        {
            // Bacaklar: gövdeden yukarı-dışarı kalkar, dizden kırılıp yere iner
            for (int i = 0; i < 3; i++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 a = V(side * (0.62f + i * 0.1f), -0.5f - i * 0.14f);
                    Vector2 knee = V(side * (1.02f + i * 0.1f), -0.42f - i * 0.16f);
                    Vector2 foot = V(side * (1.16f + i * 0.06f), -1.12f - i * 0.1f);
                    c.Part(Shape.Taper(a, knee, 0.075f, 0.06f), CrabRed, Small);
                    c.Part(Shape.Taper(knee, foot, 0.06f, 0.018f), CrabRed, Small);
                    c.Ink(Shape.Circle(knee, 0.035f), A(CrabDark, 0.6f));
                }
            }

            // Kollar ve kıskaçlar (sağ elde altın)
            foreach (float side in new[] { -1f, 1f })
            {
                c.Part(Shape.Taper(V(side * 0.72f, -0.25f), V(side * 1.1f, 0.05f), 0.1f, 0.08f), CrabRed, Medium);
                Sdf claw = Shape.Subtract(
                    Shape.Ellipse(V(side * 1.17f, 0.36f), V(0.3f, 0.36f)),
                    Shape.Polygon(V(side * 1.17f, 0.42f), V(side * 1.02f, 0.78f), V(side * 1.36f, 0.78f)));
                c.Part(claw, CrabRed, Big);
                c.Ink(Shape.Ellipse(V(side * 1.07f, 0.4f), V(0.07f, 0.16f)), A(CrabLight, 0.75f), claw);
            }
            c.Part(Shape.Circle(V(1.17f, 0.62f), 0.13f), P.brass, Small);
            c.Ink(Shape.Ring(Shape.Circle(V(1.17f, 0.62f), 0.085f), 0.02f), P.brassDark);
            c.Ink(Shape.Ellipse(V(1.13f, 0.67f), V(0.04f, 0.02f)), A(Color.white, 0.8f));

            // Göz sapları ve gözler (şapka siperliği gözlerin üstüne biner)
            foreach (float side in new[] { -1f, 1f })
                c.Part(Shape.Taper(V(side * 0.3f, 0.15f), V(side * 0.4f, 0.7f), 0.075f, 0.06f), CrabRed, Small);

            // Gövde
            Sdf body = Shape.SmoothUnion(Shape.Ellipse(V(0f, -0.3f), V(1.0f, 0.68f)), Shape.Ellipse(V(0f, -0.05f), V(0.78f, 0.5f)), 0.2f);
            c.Part(body, CrabRed, Big);
            Sdf bodyIn = Shape.Inflate(body, -0.03f);
            c.Ink(Shape.Ring(Shape.Ellipse(V(0f, 0.05f), V(0.88f, 0.62f)), 0.05f), A(CrabLight, 0.55f), Shape.Intersect(bodyIn, Shape.Box(V(0f, -0.55f), V(2f, 0.7f))));
            foreach (Vector2 d in new[] { V(-0.55f, 0.08f), V(0.6f, 0.12f), V(-0.3f, 0.22f), V(0.34f, 0.25f) })
                c.Ink(Shape.Circle(d, 0.035f), A(CrabDark, 0.5f), bodyIn);
            // Yanak allığı (anime)
            c.Ink(Shape.Ellipse(V(-0.56f, -0.2f), V(0.13f, 0.06f)), A(C(1f, 0.55f, 0.55f), 0.45f), bodyIn);
            c.Ink(Shape.Ellipse(V(0.56f, -0.2f), V(0.13f, 0.06f)), A(C(1f, 0.55f, 0.55f), 0.45f), bodyIn);
            // Kurnaz gülümseme
            Sdf smile = Shape.Subtract(Shape.Ellipse(V(0.02f, -0.2f), V(0.28f, 0.12f)), Shape.Ellipse(V(0.02f, -0.12f), V(0.3f, 0.1f)));
            c.Part(smile, P.pearl, Flat(0.018f));

            // Önlük: boyun askısı, yuvarlak etek, cep
            foreach (float side in new[] { -1f, 1f })
                c.Part(Shape.Segment(V(side * 0.42f, -0.36f), V(side * 0.26f, 0.02f), 0.026f), C(0.22f, 0.40f, 0.36f), Flat(0.012f));
            Sdf apron = Shape.SmoothUnion(
                Shape.Box(V(0f, -0.62f), V(1.0f, 0.5f), 0.08f),
                Shape.Ellipse(V(0f, -0.86f), V(0.5f, 0.3f)), 0.08f);
            c.Part(apron, C(0.22f, 0.40f, 0.36f), Medium);
            c.Ink(Shape.Ring(Shape.Inflate(apron, -0.05f), 0.014f), A(Cream, 0.55f));
            Sdf pocket = Shape.Box(V(0.27f, -0.95f), V(0.26f, 0.2f), 0.04f);
            c.Part(pocket, C(0.27f, 0.47f, 0.42f), Flat(0.012f));
            c.Ink(Shape.Box(V(0.27f, -0.87f), V(0.22f, 0.018f)), A(Cream, 0.5f));

            // Gözler: ağır göz kapakları, monokl
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 eye = V(side * 0.42f, 0.8f);
                Sdf ball = Shape.Circle(eye, 0.23f);
                c.Part(ball, P.pearl, Small);
                c.Ink(Shape.Circle(eye + V(-side * 0.05f, -0.06f), 0.09f), P.outline, ball);
                c.Ink(Shape.Circle(eye + V(-side * 0.08f, -0.03f), 0.03f), A(Color.white, 0.9f), ball);
                c.Ink(Shape.Intersect(ball, Shape.Box(eye + V(0f, 0.16f), V(0.6f, 0.2f), 0f, side * 8f)), CrabRed);
                c.Ink(Shape.Box(eye + V(0f, 0.06f), V(0.48f, 0.035f), 0.015f, side * 8f), P.outline, Shape.Inflate(ball, 0.02f));
            }
            c.Ink(Shape.Ring(Shape.Circle(V(0.42f, 0.8f), 0.255f), 0.035f), P.brass);
            c.Ink(Shape.Polyline(0.008f, V(0.62f, 0.68f), V(0.7f, 0.4f), V(0.66f, 0.1f)), A(P.brassDark, 0.9f));

            // Hasır "antika" şapkası
            Sdf brim = Shape.Ellipse(V(0f, 1.0f), V(0.96f, 0.13f));
            Sdf crown = Shape.Intersect(Shape.Ellipse(V(0f, 1.04f), V(0.56f, 0.4f)), Shape.Box(V(0f, 1.3f), V(1.4f, 0.52f)));
            c.Part(crown, Straw, Medium);
            c.Part(brim, Straw, Medium);
            Sdf hat = Shape.Inflate(Shape.Union(crown, brim), -0.02f);
            for (float x = -1f; x < 1f; x += 0.11f)
                c.Ink(Shape.Segment(V(x, 0.88f), V(x + 0.18f, 1.45f), 0.007f), A(Frame, 0.22f), hat);
            c.Part(Shape.Intersect(Shape.Inflate(crown, 0.01f), Shape.Box(V(0f, 1.11f), V(1.4f, 0.13f))), C(0.72f, 0.24f, 0.2f), Flat(0.014f));
        }

        // ---------------- Dükkâncının tezgâhı (önünde durur) ----------------

        /// <summary>
        /// Bay Yengeç'in tezgâhı: ters çevrilmiş eski bir sandal. Kaburgaları ve omurgası görünen eğri
        /// tahtalar, üstünde çapraz iki kürek, yamru tahta bir tabela ipte asılı; gövdeye yapışmış
        /// deniz yıldızı, midyeler ve sarılmış halat. Üstünde pirinç dükkân zili, inci kavanozu ve altın yığını.
        /// </summary>
        static void Counter(ArtCanvas c)
        {
            Color plank = C(0.50f, 0.34f, 0.24f), plankDark = C(0.34f, 0.22f, 0.17f), plankLight = C(0.66f, 0.48f, 0.33f);
            Color paint = C(0.20f, 0.42f, 0.44f), paintChip = C(0.55f, 0.40f, 0.30f);
            Color rope = C(0.82f, 0.68f, 0.44f), ropeDark = C(0.56f, 0.42f, 0.26f);

            // Üstteki eşyalar (gövdenin arkasında kalanlar önce)
            // Çapraz kürekler
            c.Part(Shape.Union(Shape.Segment(V(-1.5f, 0.05f), V(-0.7f, 0.85f), 0.03f), Shape.Ellipse(V(-0.68f, 0.88f), new Vector2(0.07f, 0.16f))), plankLight, Small);
            c.Part(Shape.Union(Shape.Segment(V(-0.75f, 0.05f), V(-1.45f, 0.8f), 0.03f), Shape.Ellipse(V(-1.48f, 0.83f), new Vector2(0.07f, 0.16f))), plankLight, Small);
            // İnci kavanozu
            Sdf jar = Shape.Box(V(1.32f, 0.33f), new Vector2(0.34f, 0.42f), 0.1f);
            c.Part(jar, C(0.62f, 0.82f, 0.82f), Small);
            for (int i = 0; i < 7; i++)
                c.Part(Shape.Circle(V(1.22f + (i % 3) * 0.1f, 0.2f + (i / 3) * 0.08f), 0.045f), P.pearl, Flat(0.008f));
            c.Ink(Shape.Box(V(1.24f, 0.38f), new Vector2(0.05f, 0.28f), 0.025f), A(Color.white, 0.5f), jar);
            c.Part(Shape.Box(V(1.32f, 0.57f), new Vector2(0.26f, 0.08f), 0.02f), plankDark, Small);
            // Pirinç dükkân zili
            c.Part(Shape.Ellipse(V(0.72f, 0.14f), new Vector2(0.15f, 0.04f)), P.brassDark, Small);
            c.Part(Shape.Intersect(Shape.Circle(V(0.72f, 0.15f), 0.12f), Shape.Box(V(0.72f, 0.24f), new Vector2(0.3f, 0.2f))), P.brass, Small);
            c.Part(Shape.Circle(V(0.72f, 0.3f), 0.025f), P.brassDark, Flat(0.008f));
            c.Ink(Shape.Ellipse(V(0.68f, 0.21f), new Vector2(0.03f, 0.05f)), A(Color.white, 0.7f));
            // Altın yığını
            for (int i = 0; i < 3; i++)
                c.Part(Shape.Ellipse(V(0.3f, 0.15f + i * 0.05f), new Vector2(0.12f, 0.04f)), P.brass, new Style(0.01f, 0.02f, 0.01f, 0.6f));

            // Ters sandal: üstü düz (sandalın altı), altı kavisli (küpeşte)
            Sdf hull = Shape.SmoothUnion(
                Shape.Polygon(V(-1.82f, 0.1f), V(1.82f, 0.1f), V(1.62f, -0.36f), V(1.2f, -0.62f), V(-1.2f, -0.62f), V(-1.62f, -0.36f)),
                Shape.Box(V(0f, 0.06f), new Vector2(3.7f, 0.1f), 0.04f), 0.04f);
            c.Part(hull, plank, Big);
            Sdf inside = Shape.Inflate(hull, -0.03f);
            // Kavisli bindirme tahtaları
            for (int i = 0; i < 5; i++)
            {
                float y = 0.0f - i * 0.13f;
                var pts = new Vector2[16];
                for (int k = 0; k < pts.Length; k++)
                {
                    float u = k / (pts.Length - 1f) * 2f - 1f;
                    pts[k] = V(u * 1.9f, y + u * u * 0.12f * i * 0.5f);
                }
                c.Ink(Shape.Polyline(0.012f, pts), A(plankDark, 0.85f), inside);
                for (int k = 0; k < pts.Length; k++) pts[k].y -= 0.02f;
                c.Ink(Shape.Polyline(0.006f, pts), A(plankLight, 0.6f), inside);
            }
            // Yarısı dökülmüş eski boya şeridi
            Sdf band = Shape.Intersect(inside, Shape.Box(V(0f, -0.08f), new Vector2(4f, 0.12f)));
            c.Ink(band, paint);
            foreach (Vector3 chip in new[] { new Vector3(-1.1f, -0.08f, 0.07f), new Vector3(-0.2f, -0.1f, 0.05f), new Vector3(0.9f, -0.07f, 0.08f), new Vector3(1.4f, -0.09f, 0.05f) })
                c.Ink(Shape.Ellipse(V(chip.x, chip.y), new Vector2(chip.z * 1.8f, chip.z)), paintChip, band);
            // Kaburga çivileri
            for (float x = -1.5f; x <= 1.51f; x += 0.5f)
                foreach (float y in new[] { -0.02f, -0.3f, -0.5f })
                    c.Ink(Shape.Circle(V(x, y), 0.016f), A(P.metalDark, 0.9f), inside);
            // Omurga ve küpeşte
            c.Part(Shape.Box(V(0f, 0.12f), new Vector2(3.72f, 0.07f), 0.03f), plankDark, Small);

            // İpte asılı yamru tabela
            c.Part(Shape.Polyline(0.012f, V(-0.55f, 0.06f), V(-0.42f, -0.12f)), rope, Flat(0.006f));
            c.Part(Shape.Polyline(0.012f, V(0.55f, 0.06f), V(0.42f, -0.12f)), rope, Flat(0.006f));
            Sdf sign = Shape.Polygon(V(-0.62f, -0.1f), V(0.6f, -0.14f), V(0.56f, -0.5f), V(-0.58f, -0.46f));
            c.Part(sign, C(0.90f, 0.78f, 0.56f), Medium);
            c.Ink(Shape.Box(V(0f, -0.3f), new Vector2(1.2f, 0.012f), 0f, -2f), A(plankDark, 0.35f), sign);
            foreach (Vector2 n in new[] { V(-0.5f, -0.16f), V(0.48f, -0.19f) }) c.Ink(Shape.Circle(n, 0.022f), P.metalDark);

            // Gövdeye sarılmış halat
            var ropePts = new Vector2[10];
            for (int i = 0; i < ropePts.Length; i++) ropePts[i] = V(1.48f + (i % 2) * 0.05f, 0.08f - i * 0.07f);
            for (int i = 0; i < ropePts.Length; i++)
                c.Part(Shape.Box(ropePts[i], new Vector2(0.16f, 0.06f), 0.03f, 18f), i % 2 == 0 ? rope : ropeDark, Flat(0.008f));
            // Deniz yıldızı
            var star = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? 0.16f : 0.07f;
                star[i] = V(-1.22f + Mathf.Cos(ang) * r, -0.32f + Mathf.Sin(ang) * r);
            }
            Sdf starShape = Shape.Inflate(Shape.Polygon(star), 0.015f);
            c.Part(starShape, C(0.95f, 0.55f, 0.36f), Small);
            for (int i = 0; i < 5; i++) c.Ink(Shape.Circle(Vector2.Lerp(V(-1.22f, -0.32f), star[i * 2], 0.55f), 0.012f), A(C(1f, 0.85f, 0.65f), 0.9f));
            // Midyeler ve sarkan yosun
            foreach (Vector3 b in new[] { new Vector3(-0.86f, -0.56f, 0.05f), new Vector3(-0.76f, -0.58f, 0.035f), new Vector3(0.95f, -0.55f, 0.045f), new Vector3(1.06f, -0.53f, 0.03f) })
            {
                c.Part(Shape.Circle(V(b.x, b.y), b.z), P.stoneLight, Flat(0.01f));
                c.Ink(Shape.Circle(V(b.x, b.y + b.z * 0.2f), b.z * 0.35f), A(P.outline, 0.7f));
            }
            c.Part(Shape.Polyline(0.018f, V(0.15f, -0.6f), V(0.1f, -0.68f), V(0.16f, -0.76f)), P.seaweed, Flat(0.008f));
        }

        // ---------------- Küçük parçalar ----------------

        static void Tag(ArtCanvas c)
        {
            c.Part(Shape.Polyline(0.008f, V(0f, 0.32f), V(0f, 0.14f)), FrameLight, Flat(0.006f));
            Sdf tag = Shape.Subtract(
                Shape.Polygon(V(-0.3f, 0.12f), V(-0.12f, 0.2f), V(0.12f, 0.2f), V(0.3f, 0.12f), V(0.3f, -0.2f), V(-0.3f, -0.2f)),
                Shape.Circle(V(0f, 0.12f), 0.03f));
            c.Part(tag, Cream, Small);
        }

        static void MapScroll(ArtCanvas c)
        {
            Sdf paper = Shape.Box(V(0f, 0f), V(0.58f, 0.5f), 0.03f, -8f);
            c.Part(paper, C(0.93f, 0.85f, 0.66f), Small);
            Sdf inside = Shape.Inflate(paper, -0.02f);
            c.Ink(Shape.Polyline(0.012f, V(-0.22f, -0.1f), V(-0.08f, 0.02f), V(0.02f, -0.06f), V(0.14f, 0.08f)), A(Frame, 0.55f), inside);
            c.Ink(Shape.Segment(V(0.12f, 0.03f), V(0.2f, 0.13f), 0.018f), CrabDark, inside);
            c.Ink(Shape.Segment(V(0.2f, 0.03f), V(0.12f, 0.13f), 0.018f), CrabDark, inside);
            foreach (float x in new[] { -0.3f, 0.3f })
                c.Part(Shape.Box(V(x, 0f), V(0.1f, 0.62f), 0.05f, -8f), C(0.80f, 0.68f, 0.48f), Small);
        }

        static void BubbleTail(ArtCanvas c)
        {
            Sdf tail = Shape.Polygon(V(-0.2f, 0.06f), V(0.16f, 0.06f), V(-0.22f, -0.3f));
            c.Ink(Shape.Inflate(tail, 0.035f), C(0.42f, 0.27f, 0.20f));
            c.Ink(tail, C(0.99f, 0.95f, 0.85f));
            c.Ink(Shape.Box(V(-0.02f, 0.1f), V(0.5f, 0.1f)), C(0.99f, 0.95f, 0.85f));
        }

        // Akıntı oku: dalgalı gövde, sağa bakan sivri uç (renk çalışma anında verilir)
        static void CurrentArrow(ArtCanvas c)
        {
            var pts = new Vector2[18];
            for (int i = 0; i < pts.Length; i++)
            {
                float u = i / (pts.Length - 1f);
                pts[i] = V(Mathf.Lerp(-0.42f, 0.18f, u), Mathf.Sin(u * Mathf.PI * 2f) * 0.07f);
            }
            Sdf body = Shape.Polyline(0.055f, pts);
            Sdf head = Shape.Polygon(V(0.12f, 0.2f), V(0.46f, 0f), V(0.12f, -0.2f), V(0.2f, 0f));
            Sdf arrow = Shape.Union(body, head);
            c.Ink(Shape.Inflate(arrow, 0.035f), new Color(0.03f, 0.1f, 0.14f, 0.9f));
            c.Ink(arrow, Color.white);
            c.Ink(Shape.Polyline(0.015f, pts), new Color(1f, 1f, 1f, 1f));
        }

        static void IconDisk(ArtCanvas c)
        {
            Sdf disk = Shape.Circle(V(0f, 0f), 0.4f);
            c.Ink(disk, Color.white);
            c.Ink(Shape.Ring(Shape.Inflate(disk, -0.02f), 0.03f), C(0.82f, 0.82f, 0.82f));
        }
    }
}
