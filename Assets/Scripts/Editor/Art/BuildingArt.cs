using System.IO;
using CannonDeepSea.Art;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools.Art
{
    /// <summary>Çizim parçalarının yapı içindeki yerleri (yapı tabanının ortası = 0,0).</summary>
    public static class ArtLayout
    {
        public static readonly Vector2 KaleMast = new Vector2(0.62f, 1.0f);
        public static readonly Vector2 KaleFlag = new Vector2(0.66f, 1.98f);
        public static readonly Vector2 KaleChimneyTop = new Vector2(0.32f, 1.6f);
        public static readonly Vector3[] KaleSeaweed = { new Vector3(-1.12f, 0.04f, 0.9f), new Vector3(-0.72f, 0.03f, 0.6f), new Vector3(1.28f, 0.02f, 0.7f) };

        public static readonly Vector2 FarmHinge = new Vector2(-0.56f, 0.36f);
        public static readonly Vector2 FarmPearl = new Vector2(0.08f, 0.41f);
        public static readonly Vector2 FarmFlag = new Vector2(0.5f, 0.12f);

        public static readonly Vector2 TowerPivot = new Vector2(0f, 1.3f);
        public static readonly Vector2 TowerBeacon = new Vector2(-0.34f, 1.19f);
        public static readonly Vector3 TowerSeaweed = new Vector3(0.44f, 0.02f, 0.5f);

        public static readonly Vector2 DomeCore = new Vector2(0f, 0.56f);
        public static readonly Vector2 DomeGem = new Vector2(0f, 0.1f);

        public static readonly Vector2 SubPropeller = new Vector2(-0.9f, 0f);

        public static readonly Vector2 BuoyAnchor = new Vector2(0f, 0.26f);
        public static readonly Vector2 BuoyFloat = new Vector2(0f, 1.05f);
        public static readonly Vector2 BuoyLight = new Vector2(0f, 0.52f); // şamandıra gövdesine göre

        public static readonly Vector2 ChestHinge = new Vector2(-0.43f, 0.43f);
        public static readonly Vector2 ChestGlow = new Vector2(0f, 0.44f);
        public static readonly Vector2 ChestGem = new Vector2(0f, 0.3f);

        public static readonly Vector2 VentMouth = new Vector2(0.05f, 1.14f);
        public static readonly Vector2 VentGem = new Vector2(-0.24f, 0.16f);
    }

    /// <summary>
    /// Yapıların, kalenin ve denizaltının çizimlerini üretir (sprite PNG'leri).
    /// Çizimler koddan üretilir; renk veya şekil değişince menüden yeniden üretmek yeterli,
    /// prefablar aynı sprite'ları kullandığı için kendiliğinden güncellenir.
    /// </summary>
    public static class BuildingArt
    {
        public const float Ppu = 128f;
        public const string Root = "Assets/Sprites/Art/";
        public const string PalettePath = "Assets/Data/Art/Palet.asset";

        static readonly Style Big = new Style(0.032f, 0.2f, 0.045f, 0.55f);
        static readonly Style Medium = new Style(0.028f, 0.11f, 0.035f, 0.55f);
        static readonly Style Small = new Style(0.022f, 0.045f, 0.02f, 0.5f);
        static readonly Color White = new Color(0.98f, 0.98f, 0.98f, 1f);

        static Vector2 O; // çizim kaydırması (siluet sayfası için)
        static Vector2 V(float x, float y) => new Vector2(x + O.x, y + O.y);
        static Color A(Color c, float a) { c.a = a; return c; }
        static Color Gray(float v) => new Color(v, v, v * 1.03f, 1f);
        static Style Flat(float outline) => new Style(outline, 0f, 0f, 0f);

        [MenuItem("Cannon DeepSea/Çizimler/Tüm Çizimleri Üret")]
        public static void GenerateAll()
        {
            ArtPalette p = LoadPalette();
            O = Vector2.zero;

            Save(p, "Kale/Govde", new Rect(-1.55f, -0.08f, 3.15f, 1.9f), Vector2.zero, c => KaleBody(c, p));
            Save(p, "Kale/Isiklar", new Rect(-1.55f, -0.08f, 3.15f, 1.9f), Vector2.zero, c => KaleLights(c, p));
            Save(p, "Kale/Direk", new Rect(-0.15f, -0.02f, 0.55f, 1.3f), Vector2.zero, c => KaleMast(c, p));
            Save(p, "Kale/Bayrak", new Rect(-0.05f, -0.08f, 0.7f, 0.48f), new Vector2(0f, 0.14f), c => KaleFlag(c, p));
            Save(p, "Ortak/Yosun", new Rect(-0.18f, -0.02f, 0.36f, 0.76f), Vector2.zero, c => Seaweed(c, p));
            Save(p, "Ortak/KucukKabarcik", new Rect(-0.08f, -0.08f, 0.16f, 0.16f), Vector2.zero, c => SmallBubble(c, p));

            Save(p, "Ciftlik/Taban", new Rect(-0.75f, -0.06f, 1.5f, 0.4f), Vector2.zero, c => FarmBase(c, p));
            Save(p, "Ciftlik/AltKabuk", new Rect(-0.72f, 0.02f, 1.44f, 0.5f), Vector2.zero, c => FarmBottomShell(c, p));
            Save(p, "Ciftlik/Inci", new Rect(-0.2f, -0.2f, 0.4f, 0.4f), Vector2.zero, c => Pearl(c, p));
            Save(p, "Ciftlik/UstKabuk", new Rect(-0.1f, -0.12f, 1.34f, 0.52f), Vector2.zero, c => FarmTopShell(c, p));
            Save(p, "Ciftlik/Flama", new Rect(-0.05f, -0.02f, 0.36f, 0.6f), Vector2.zero, c => Pennant(c, p));

            Save(p, "Kule/Govde", new Rect(-0.66f, -0.06f, 1.32f, 1.7f), Vector2.zero, c => TowerBody(c, p));
            Save(p, "Kule/Namlu", new Rect(-0.17f, -0.17f, 1.08f, 0.34f), Vector2.zero, c => TowerBarrel(c, p));
            Save(p, "Kule/Fener", new Rect(-0.25f, -0.25f, 0.5f, 0.5f), Vector2.zero, c => Beacon(c));

            Save(p, "Kubbe/Taban", new Rect(-0.6f, -0.06f, 1.2f, 0.75f), Vector2.zero, c => DomeBase(c, p));
            Save(p, "Kubbe/Cekirdek", new Rect(-0.36f, -0.36f, 0.72f, 0.72f), Vector2.zero, c => DomeCore(c, p));
            Save(p, "Kubbe/Parlama", new Rect(-0.6f, -0.6f, 1.2f, 1.2f), Vector2.zero, c => c.Glow(V(0f, 0f), 0.58f, A(p.glowCyan, 0.55f)));
            Save(p, "Kubbe/Mucevher", new Rect(-0.1f, -0.1f, 0.2f, 0.2f), Vector2.zero, c => Gem(c, p));

            Rect sub = new Rect(-1.12f, -0.5f, 2.2f, 1.5f);
            Save(p, "Denizalti/Kontur", sub, Vector2.zero, c => c.Ink(Shape.Inflate(SubSilhouette(), 0.035f), White));
            Save(p, "Denizalti/Govde", sub, Vector2.zero, c => SubHull(c));
            Save(p, "Denizalti/Isik", sub, Vector2.zero, c => c.Ink(Shape.Ellipse(V(-0.08f, 0.17f), new Vector2(0.48f, 0.055f)), White));
            Save(p, "Denizalti/Kule", sub, Vector2.zero, c => SubTower(c));
            Save(p, "Denizalti/Periskop", sub, Vector2.zero, c => c.Part(SubPeriscope(), White, new Style(0f, 0.02f, 0f, 0f)));
            Save(p, "Denizalti/LombozKontur", sub, Vector2.zero, c => c.Part(Shape.Circle(V(0.38f, 0.02f), 0.155f), White, new Style(0f, 0.04f, 0.02f, 0.5f)));
            Save(p, "Denizalti/Lomboz", sub, Vector2.zero, c => SubPorthole(c));
            Save(p, "Denizalti/Pervane", new Rect(-0.14f, -0.32f, 0.28f, 0.64f), Vector2.zero, c => Propeller(c));

            Save(p, "Samandira/Taban", new Rect(-0.5f, -0.06f, 1.0f, 0.95f), Vector2.zero, c => BuoyBase(c, p));
            Save(p, "Samandira/Govde", new Rect(-0.36f, -0.3f, 0.72f, 0.9f), Vector2.zero, c => BuoyFloat(c, p));
            Save(p, "Samandira/Serit", new Rect(-0.36f, -0.3f, 0.72f, 0.9f), Vector2.zero, c => BuoyStripe(c, p));
            Save(p, "Samandira/Isik", new Rect(-0.24f, -0.24f, 0.48f, 0.48f), Vector2.zero, c => { c.Glow(V(0f, 0f), 0.22f, A(p.glowWarm, 0.95f)); c.Ink(Shape.Circle(V(0f, 0f), 0.04f), Color.white); });
            Save(p, "Ortak/Zincir", new Rect(0f, -0.06f, 0.24f, 0.12f), Vector2.zero, c => ChainTile(c, p));
            Save(p, "Ortak/AkanInci", new Rect(-0.18f, -0.18f, 0.36f, 0.36f), Vector2.zero, c => { c.Glow(V(0f, 0f), 0.17f, A(p.glowWarm, 0.9f)); c.Part(Shape.Circle(V(0f, 0f), 0.05f), p.pearl, new Style(0.012f, 0.015f, 0.01f, 0.8f)); });
            Save(p, "Ortak/Yildiz", new Rect(-0.12f, -0.12f, 0.24f, 0.24f), Vector2.zero, c => Star(c, p));

            Save(p, "Tas/Govde", new Rect(-0.5f, -0.4f, 1.0f, 0.86f), Vector2.zero, c => Stone(c, p));
            Save(p, "Tas/Catlak", new Rect(-0.5f, -0.4f, 1.0f, 0.86f), Vector2.zero, c => StoneCracks(c, p));

            Save(p, "Sandik/Govde", new Rect(-0.6f, -0.04f, 1.25f, 0.56f), Vector2.zero, c => ChestBody(c, p));
            Save(p, "Sandik/Kapak", new Rect(-0.06f, -0.06f, 0.98f, 0.34f), Vector2.zero, c => ChestLid(c, p));
            Save(p, "Sandik/Isik", new Rect(-0.45f, -0.45f, 0.9f, 0.9f), Vector2.zero, c => c.Glow(V(0f, 0f), 0.42f, A(p.glowWarm, 0.85f)));

            Save(p, "Baca/Govde", new Rect(-0.6f, -0.05f, 1.2f, 1.5f), Vector2.zero, c => VentBody(c, p));
            Save(p, "Baca/Catlak", new Rect(-0.6f, -0.05f, 1.2f, 1.5f), Vector2.zero, c => VentCracks(c, p));

            Save(p, "Silah/Rampa", new Rect(-0.17f, -0.22f, 1.08f, 0.44f), Vector2.zero, c => RocketPod(c, p));
            Save(p, "Silah/YengecTopu", new Rect(-0.2f, -0.34f, 0.88f, 0.68f), Vector2.zero, c => CrabCannon(c, p));
            Save(p, "Silah/Fener", new Rect(-0.17f, -0.24f, 1.25f, 0.48f), Vector2.zero, c => AnglerLure(c, p));
            Save(p, "Silah/AtomGovde", new Rect(-0.62f, -0.05f, 1.24f, 0.8f), Vector2.zero, c => SiloBody(c, p));
            Save(p, "Silah/AtomBurun", new Rect(-0.05f, -0.25f, 0.6f, 0.5f), Vector2.zero, c => SiloNose(c, p));
            Save(p, "Mermi/Torpido", new Rect(-0.56f, -0.26f, 1.04f, 0.52f), Vector2.zero, c => TorpedoArt(c, p, p.metalLight, 1f));
            Save(p, "Mermi/Fuze", new Rect(-0.56f, -0.26f, 1.04f, 0.52f), Vector2.zero, c => TorpedoArt(c, p, p.pearl, 0.85f));
            Save(p, "Mermi/Fuzecik", new Rect(-0.34f, -0.16f, 0.64f, 0.32f), Vector2.zero, c => TorpedoArt(c, p, p.coralLight, 0.55f));
            Save(p, "Mermi/Atom", new Rect(-0.8f, -0.4f, 1.5f, 0.8f), Vector2.zero, c => AtomArt(c, p));
            Save(p, "Mermi/YengecTopu", new Rect(-0.3f, -0.3f, 0.6f, 0.6f), Vector2.zero, c => CrabBall(c, p));
            Save(p, "Yaratik/Yengec", new Rect(-0.42f, -0.04f, 0.84f, 0.66f), Vector2.zero, c => Crab(c, p));
            Save(p, "Cephanelik/Govde", new Rect(-0.85f, -0.05f, 1.7f, 1.6f), Vector2.zero, c => ArmoryBody(c, p));
            Save(p, "Cephanelik/BayYengec", new Rect(-0.46f, -0.22f, 0.92f, 0.68f), Vector2.zero, c => MisterCrab(c, p));

            Save(p, "Silah/Matkap", new Rect(-0.18f, -0.22f, 1.2f, 0.44f), Vector2.zero, c => DrillHead(c, p));
            Save(p, "Mermi/Kilicbaligi", new Rect(-0.62f, -0.3f, 1.46f, 0.6f), Vector2.zero, c => Swordfish(c, p));
            Save(p, "Silah/BalonBaligi", new Rect(-0.2f, -0.3f, 0.95f, 0.6f), Vector2.zero, c => PufferLauncher(c, p));
            Save(p, "Mermi/BalonBaligi", new Rect(-0.44f, -0.38f, 0.88f, 0.76f), Vector2.zero, c => Puffer(c, p));
            Save(p, "Mermi/Diken", new Rect(-0.2f, -0.08f, 0.42f, 0.16f), Vector2.zero, c => Spike(c, p));
            Save(p, "Silah/Kabuk", new Rect(-0.2f, -0.32f, 1.0f, 0.64f), Vector2.zero, c => Conch(c, p));
            Save(p, "Yaratik/Dokunac", new Rect(-0.62f, -0.06f, 1.24f, 2.7f), Vector2.zero, c => Tentacle(c, p));
            Save(p, "Yaratik/Girdap", new Rect(-1.1f, -1.1f, 2.2f, 2.2f), Vector2.zero, c => Vortex(c, p));

            Save(p, "Yaratik/Balik", new Rect(-0.34f, -0.15f, 0.64f, 0.3f), Vector2.zero, c => Fish(c, p));
            Save(p, "Yaratik/Denizanasi", new Rect(-0.46f, -0.9f, 0.92f, 1.35f), Vector2.zero, c => Jelly(c, p, false, 1f));
            Save(p, "Mermi/Denizanasi", new Rect(-1.0f, -0.42f, 1.42f, 0.84f), Vector2.zero, c => Jelly(c, p, true, 0.85f));
            Save(p, "Silah/Denizanasi", new Rect(-0.2f, -0.28f, 1.0f, 0.56f), Vector2.zero, c => JellyJar(c, p));
            Save(p, "Efekt/Simsek", new Rect(-0.62f, -0.62f, 1.24f, 1.24f), Vector2.zero, c => Lightning(c, p));

            Save(p, "Kaptan/Nur", new Rect(-0.62f, -0.62f, 1.24f, 1.24f), Vector2.zero, c => EmblemNur(c, p));
            Save(p, "Kaptan/Tayfun", new Rect(-0.62f, -0.62f, 1.24f, 1.24f), Vector2.zero, c => EmblemTayfun(c, p));
            Save(p, "Kaptan/Deniz", new Rect(-0.62f, -0.62f, 1.24f, 1.24f), Vector2.zero, c => EmblemDeniz(c, p));
            Save(p, "Arayuz/Altin", new Rect(-0.32f, -0.32f, 0.64f, 0.64f), Vector2.zero, c => Coin(c, p));
            Save(p, "Arayuz/Kilit", new Rect(-0.3f, -0.34f, 0.6f, 0.7f), Vector2.zero, c => Padlock(c, p));
            Save(p, "Arayuz/Tik", new Rect(-0.28f, -0.28f, 0.56f, 0.56f), Vector2.zero, c => Tick(c, p));

            Save(p, "Arayuz/Kabarcik", new Rect(-0.5f, -0.5f, 1f, 1f), Vector2.zero, c => UiBubble(c, p));

            Rect floatArea = new Rect(-0.56f, -0.1f, 1.12f, 1.18f);
            Save(p, "Kabarcik/Govde", floatArea, Vector2.zero, c => FloatBubble(c, p));
            Save(p, "Kabarcik/Halka", floatArea, Vector2.zero, c => c.Ink(Shape.Ring(Shape.Circle(V(0f, 0.53f), 0.44f), 0.05f), White));
            Save(p, "Kabarcik/Cekirdek", new Rect(-0.32f, -0.32f, 0.64f, 0.64f), Vector2.zero, c => FloatCore(c, p));
            Save(p, "Arayuz/Halka", new Rect(-1f, -1f, 2f, 2f), Vector2.zero, c => UiRing(c, p));

            Save(p, "Ortak/Temel", new Rect(-0.62f, -0.82f, 1.24f, 0.96f), Vector2.zero, c => Foundation(c, p));
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            AssetDatabase.DeleteAsset("Assets/Resources/Temel.png");
            AssetDatabase.CopyAsset(Root + "Ortak/Temel.png", "Assets/Resources/Temel.png");
            GenerateGold(p);
            AssetDatabase.SaveAssets();
            Debug.Log("[Çizimler] Tüm çizimler üretildi: " + Root);
        }

        /// <summary>
        /// En üst seviyedeki silahların altın çizimleri: aynı çizim, pirinç ve metal renkleri parlak altınla.
        /// Eşleşmeler Resources/AltinGorunumler varlığına yazılır (UpgradeLook kullanır).
        /// </summary>
        [MenuItem("Cannon DeepSea/Çizimler/Altın Silah Çizimlerini Üret")]
        public static void GenerateGoldMenu() => GenerateGold(LoadPalette());

        static void GenerateGold(ArtPalette p)
        {
            ArtPalette g = Object.Instantiate(p);
            g.brassDark = new Color(0.78f, 0.52f, 0.12f, 1f);
            g.brass = new Color(1f, 0.82f, 0.3f, 1f);
            g.metalDark = new Color(0.7f, 0.46f, 0.12f, 1f);
            g.metal = new Color(0.96f, 0.74f, 0.26f, 1f);
            g.metalLight = new Color(1f, 0.9f, 0.55f, 1f);
            g.rim = new Color(1f, 0.97f, 0.8f, 1f);

            var items = new (string name, Rect area, System.Action<ArtCanvas> draw)[]
            {
                ("Kule/Namlu", new Rect(-0.17f, -0.17f, 1.08f, 0.34f), c => TowerBarrel(c, g)),
                ("Silah/Rampa", new Rect(-0.17f, -0.22f, 1.08f, 0.44f), c => RocketPod(c, g)),
                ("Silah/YengecTopu", new Rect(-0.2f, -0.34f, 0.88f, 0.68f), c => CrabCannon(c, g)),
                ("Silah/Fener", new Rect(-0.17f, -0.24f, 1.25f, 0.48f), c => AnglerLure(c, g)),
                ("Silah/AtomBurun", new Rect(-0.05f, -0.25f, 0.6f, 0.5f), c => SiloNose(c, g)),
                ("Silah/Matkap", new Rect(-0.18f, -0.22f, 1.2f, 0.44f), c => DrillHead(c, g)),
                ("Silah/BalonBaligi", new Rect(-0.2f, -0.3f, 0.95f, 0.6f), c => PufferLauncher(c, g)),
                ("Silah/Kabuk", new Rect(-0.2f, -0.32f, 1.0f, 0.64f), c => Conch(c, g)),
                ("Silah/Denizanasi", new Rect(-0.2f, -0.28f, 1.0f, 0.56f), c => JellyJar(c, g))
            };

            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            const string registryPath = "Assets/Resources/AltinGorunumler.asset";
            var registry = AssetDatabase.LoadAssetAtPath<CannonDeepSea.Effects.GoldVariants>(registryPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<CannonDeepSea.Effects.GoldVariants>();
                AssetDatabase.CreateAsset(registry, registryPath);
            }
            registry.pairs.Clear();
            foreach (var item in items)
            {
                string goldName = "Altin/" + item.name.Replace('/', '_');
                Save(g, goldName, item.area, Vector2.zero, item.draw);
                var normal = AssetDatabase.LoadAssetAtPath<Sprite>(Root + item.name + ".png");
                var gold = AssetDatabase.LoadAssetAtPath<Sprite>(Root + goldName + ".png");
                // Altın çizim normalinin pivotunu birebir alsın
                if (normal != null && gold != null)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(Root + goldName + ".png");
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spritePivot = new Vector2(normal.pivot.x / normal.rect.width, normal.pivot.y / normal.rect.height);
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                    gold = AssetDatabase.LoadAssetAtPath<Sprite>(Root + goldName + ".png");
                }
                registry.pairs.Add(new CannonDeepSea.Effects.GoldVariants.Pair { normal = normal, gold = gold });
            }
            Object.DestroyImmediate(g);
            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            Debug.Log("[Çizimler] Altın silah çizimleri üretildi: " + registry.pairs.Count);
        }

        [MenuItem("Cannon DeepSea/Çizimler/Maden ve Temel Çizimlerini Üret")]
        public static void GenerateStone()
        {
            ArtPalette p = LoadPalette();
            Save(p, "Tas/Govde", new Rect(-0.5f, -0.4f, 1.0f, 0.86f), Vector2.zero, c => Stone(c, p));
            Save(p, "Tas/Catlak", new Rect(-0.5f, -0.4f, 1.0f, 0.86f), Vector2.zero, c => StoneCracks(c, p));
            Save(p, "Ortak/Temel", new Rect(-0.62f, -0.82f, 1.24f, 0.96f), Vector2.zero, c => Foundation(c, p));
            AssetDatabase.DeleteAsset("Assets/Resources/Temel.png");
            AssetDatabase.CopyAsset(Root + "Ortak/Temel.png", "Assets/Resources/Temel.png");
            AssetDatabase.SaveAssets();
            Debug.Log("[Çizimler] Maden çizildi.");
        }

        [MenuItem("Cannon DeepSea/Çizimler/Siluet ve Önizleme Sayfası Üret")]
        public static void Sheets()
        {
            ArtPalette p = LoadPalette();
            string docs = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs");
            DrawSheet(p, true).SavePng(Path.Combine(docs, "Siluetler.png"), new Color(0.93f, 0.94f, 0.98f, 1f));
            DrawSheet(p, false).SavePng(Path.Combine(docs, "Cizimler.png"), new Color(0.20f, 0.50f, 0.66f, 1f));
            Debug.Log("[Çizimler] Docs/Siluetler.png ve Docs/Cizimler.png üretildi.");
        }

        static ArtCanvas DrawSheet(ArtPalette p, bool silhouette)
        {
            var c = New(p, new Rect(-1.8f, -0.4f, 17.4f, 2.9f));
            c.Silhouette = silhouette;

            // kale
            O = new Vector2(ArtLayout.KaleMast.x, ArtLayout.KaleMast.y); KaleMast(c, p);
            O = new Vector2(ArtLayout.KaleFlag.x, ArtLayout.KaleFlag.y - 0.14f); KaleFlag(c, p);
            O = Vector2.zero; KaleBody(c, p);
            foreach (Vector3 s in ArtLayout.KaleSeaweed) { O = new Vector2(s.x, s.y); Seaweed(c, p); }

            Vector2 farm = new Vector2(3.0f, 0f);
            O = farm; FarmBase(c, p); FarmBottomShell(c, p);
            O = farm + ArtLayout.FarmPearl; Pearl(c, p);
            O = farm + ArtLayout.FarmHinge; FarmTopShell(c, p);
            O = farm + ArtLayout.FarmFlag; Pennant(c, p);

            Vector2 tower = new Vector2(4.9f, 0f);
            O = tower; TowerBody(c, p);
            O = tower + ArtLayout.TowerPivot; TowerBarrel(c, p);

            Vector2 dome = new Vector2(6.6f, 0f);
            O = dome; DomeBase(c, p);
            O = dome + ArtLayout.DomeCore; DomeCore(c, p);
            O = dome + ArtLayout.DomeGem; Gem(c, p);

            Vector2 sub = new Vector2(9.0f, 1.1f);
            O = sub;
            // denizaltı: oyuncunun sarı görünümüyle
            c.Ink(Shape.Inflate(SubSilhouette(), 0.035f), p.outline);
            O = sub + ArtLayout.SubPropeller; Propeller(c, new Color(0.42f, 0.44f, 0.5f, 1f));
            O = sub; SubTower(c, new Color(0.98f, 0.62f, 0.22f, 1f)); SubHull(c, new Color(1f, 0.8f, 0.28f, 1f));
            c.Part(Shape.Circle(V(0.38f, 0.02f), 0.155f), p.outline, new Style(0f, 0.04f, 0.02f, 0.5f));
            SubPorthole(c, p.glowCyan);
            Vector2 buoy = new Vector2(11.2f, 0f);
            O = buoy; BuoyBase(c, p);
            O = buoy + ArtLayout.BuoyFloat; BuoyFloat(c, p); BuoyStripe(c, p);

            Vector2 chest = new Vector2(12.9f, 0f);
            O = chest; ChestBody(c, p);
            O = chest + ArtLayout.ChestHinge; ChestLid(c, p);

            Vector2 vent = new Vector2(14.7f, 0f);
            O = vent; VentBody(c, p);

            O = Vector2.zero;
            return c;
        }

        // ---------------- Kale ----------------

        // Kıç kasarasının kemerli pencereleri, toplar ve kabuk penceresi (ışık katmanı da bunları kullanır)
        static readonly Vector2[] KaleWindows = { new Vector2(0.94f, 1.16f), new Vector2(1.13f, 1.17f), new Vector2(1.32f, 1.18f) };
        static readonly Vector2[] KaleGunPorts = { new Vector2(-0.55f, 0.46f), new Vector2(-0.1f, 0.47f), new Vector2(0.35f, 0.49f) };
        static readonly Vector2 KaleShellCenter = new Vector2(-0.6f, 1.2f);
        static readonly Vector2 KaleShellEye = new Vector2(-0.12f, 1.07f);
        static readonly Vector2 KaleLantern = new Vector2(1.5f, 1.58f);

        /// <summary>
        /// Batık Kale: kıç kasarası ayakta kalmış eski bir kalyon, güvertesine dev bir nautilus kabuğu
        /// kök salmış. Kabuğun ağzı pirinç bir lomboz, kalyonun top kapaklarından paslı namlular uzanır;
        /// gövde mercan ve midye tutmuş bir kaya yığınına oturur.
        /// </summary>
        static void KaleBody(ArtCanvas c, ArtPalette p)
        {
            // Kaya yığını (kalenin oturduğu taban)
            Sdf mound = Shape.Polygon(V(-1.5f, -0.06f), V(1.56f, -0.06f), V(1.46f, 0.16f), V(0.92f, 0.26f), V(0.25f, 0.2f),
                V(-0.55f, 0.25f), V(-1.2f, 0.2f), V(-1.44f, 0.08f));
            c.Part(mound, p.stone, Medium);
            foreach (Vector3 r in new[] { new Vector3(-1.1f, 0.1f, 0.14f), new Vector3(1.22f, 0.1f, 0.16f), new Vector3(0.6f, 0.08f, 0.1f) })
                c.Part(Shape.Ellipse(V(r.x, r.y), new Vector2(r.z * 1.4f, r.z)), p.stoneLight, Small);

            // Pirinç havalandırma borusu (kabarcıklar buradan çıkar) ve direk yuvası güvertenin arkasında
            c.Part(Shape.Segment(V(0.32f, 0.9f), V(0.32f, 1.52f), 0.06f), p.brass, Medium);
            c.Part(Shape.Box(V(0.32f, 1.56f), new Vector2(0.2f, 0.09f), 0.03f), p.brassDark, Small);
            c.Ink(Shape.Box(V(0.32f, 1.2f), new Vector2(0.13f, 0.035f)), p.brassDark);

            // Dev nautilus kabuğu: kaplan çizgili, içinde odacık izi, ağzında pirinç lomboz
            Sdf shell = Shape.SmoothUnion(Shape.Circle(KaleShellCenter + O, 0.56f),
                Shape.Ellipse(V(-0.16f, 1.08f), new Vector2(0.24f, 0.36f)), 0.12f);
            Color shellCream = new Color(0.93f, 0.85f, 0.70f, 1f);
            Color stripe = new Color(0.66f, 0.34f, 0.24f, 1f);
            c.Part(shell, shellCream, Big);
            Sdf shellIn = Shape.Inflate(shell, -0.03f);
            for (int k = 0; k < 7; k++)
            {
                float a0 = (110f + k * 24f) * Mathf.Deg2Rad;
                Vector2 rim = KaleShellCenter + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.6f;
                Vector2 mid = KaleShellCenter + new Vector2(Mathf.Cos(a0 + 0.35f), Mathf.Sin(a0 + 0.35f)) * 0.36f;
                Vector2 end = KaleShellCenter + new Vector2(Mathf.Cos(a0 + 0.7f), Mathf.Sin(a0 + 0.7f)) * 0.2f;
                c.Ink(Shape.Union(Shape.Taper(V(rim.x, rim.y), V(mid.x, mid.y), 0.06f, 0.04f), Shape.Taper(V(mid.x, mid.y), V(end.x, end.y), 0.04f, 0.012f)), A(stripe, 0.85f), shellIn);
            }
            c.Ink(Shape.Polyline(0.012f, Shape.Spiral(KaleShellCenter + O, 0.05f, 0.5f, 1.6f, 40, 0.4f)), A(p.outline, 0.45f), shellIn);
            c.Part(Shape.Circle(KaleShellCenter + O + new Vector2(0.02f, -0.02f), 0.08f), new Color(0.78f, 0.66f, 0.52f, 1f), Small);
            Sdf mouth = Shape.Ellipse(V(KaleShellEye.x, KaleShellEye.y), new Vector2(0.15f, 0.27f));
            c.Part(mouth, p.glassDark, Flat(0.02f));
            c.Part(Shape.Ring(Shape.Circle(V(KaleShellEye.x, KaleShellEye.y), 0.13f), 0.05f), p.brass, Small);
            c.Part(Shape.Circle(V(KaleShellEye.x, KaleShellEye.y), 0.1f), p.glassDark, Flat(0.012f));
            c.Ink(Shape.Circle(V(KaleShellEye.x - 0.035f, KaleShellEye.y + 0.035f), 0.028f), A(p.glowWarm, 0.95f));
            foreach (float a in new[] { 0f, 90f, 180f, 270f })
            {
                Vector2 d = Shape.Rotate(new Vector2(0.13f, 0f), a + 45f);
                c.Ink(Shape.Circle(V(KaleShellEye.x + d.x, KaleShellEye.y + d.y), 0.016f), p.brassDark);
            }

            // Kalyon gövdesi: pruva sola gömülmüş, kıç kasarası sağda yükselir
            Sdf hull = Shape.Inflate(Shape.Polygon(
                V(-1.32f, 0.6f), V(-0.2f, 0.84f), V(0.74f, 0.9f), V(0.78f, 1.4f), V(1.42f, 1.46f), V(1.54f, 1.3f),
                V(1.42f, 0.72f), V(1.14f, 0.3f), V(0.56f, 0.12f), V(-0.76f, 0.1f), V(-1.16f, 0.22f), V(-1.38f, 0.42f)), 0.025f);
            c.Part(hull, p.wood, Big);
            Sdf inside = Shape.Inflate(hull, -0.035f);
            for (float y = 0.2f; y < 1.5f; y += 0.105f)
                c.Ink(Shape.Box(V(0f, y + 0.03f * Mathf.Sin(y * 7f)), new Vector2(4f, 0.013f), 0f, 3f), A(p.woodDark, 0.75f), inside);
            for (int i = 0; i < 9; i++)
            {
                float x = -1.1f + i * 0.31f, y = 0.24f + (i % 3) * 0.21f;
                c.Ink(Shape.Box(V(x, y), new Vector2(0.013f, 0.11f)), A(p.woodDark, 0.6f), inside);
            }
            // Kalın kuşak (wale) ve küpeşte
            c.Ink(Shape.Box(V(0f, 0.66f), new Vector2(4f, 0.07f), 0f, 3.5f), A(p.woodDark, 0.95f), inside);
            c.Ink(Shape.Box(V(0f, 0.68f), new Vector2(4f, 0.018f), 0f, 3.5f), A(p.woodLight, 0.6f), inside);
            c.Ink(Shape.Box(V(0f, 0.3f), new Vector2(4f, 0.05f), 0f, 1f), A(p.woodDark, 0.8f), inside);

            // Kıç kasarası: pirinç korkuluk, kemerli pencereler
            Sdf castle = Shape.Intersect(inside, Shape.Box(V(1.16f, 1.17f), new Vector2(0.8f, 0.6f)));
            c.Ink(castle, A(p.woodLight, 0.35f));
            c.Part(Shape.Box(V(1.12f, 1.46f), new Vector2(0.74f, 0.05f), 0.02f, 5f), p.brass, Small);
            for (float x = 0.84f; x < 1.42f; x += 0.1f)
                c.Ink(Shape.Box(V(x, 1.41f + (x - 0.84f) * 0.09f), new Vector2(0.022f, 0.08f), 0.008f), p.brassDark);
            foreach (Vector2 w in KaleWindows)
            {
                Sdf arch = Shape.Union(Shape.Box(V(w.x, w.y - 0.03f), new Vector2(0.13f, 0.16f)), Shape.Circle(V(w.x, w.y + 0.05f), 0.065f));
                c.Part(Shape.Inflate(arch, 0.03f), p.brass, Small);
                c.Part(arch, p.glassDark, Flat(0.012f));
                c.Ink(Shape.Box(V(w.x, w.y), new Vector2(0.012f, 0.24f)), p.brassDark, arch);
                c.Ink(Shape.Box(V(w.x - 0.03f, w.y + 0.04f), new Vector2(0.03f, 0.07f), 0.012f), A(p.glowWarm, 0.95f), arch);
            }
            // Kıç feneri
            c.Part(Shape.Segment(V(1.44f, 1.48f), V(1.5f, 1.52f), 0.016f), p.brassDark, Flat(0.01f));
            c.Part(Shape.Box(V(KaleLantern.x, KaleLantern.y), new Vector2(0.12f, 0.15f), 0.03f), p.brass, Small);
            c.Ink(Shape.Box(V(KaleLantern.x, KaleLantern.y), new Vector2(0.07f, 0.09f), 0.02f), A(p.glowWarm, 1f));

            // Top kapakları ve paslı namlular
            foreach (Vector2 g in KaleGunPorts)
            {
                c.Part(Shape.Box(V(g.x, g.y), new Vector2(0.17f, 0.15f), 0.02f), p.woodDark, Flat(0.016f));
                c.Ink(Shape.Box(V(g.x, g.y), new Vector2(0.12f, 0.1f), 0.015f), p.glassDark);
                c.Part(Shape.Taper(V(g.x + 0.02f, g.y), V(g.x + 0.17f, g.y - 0.01f), 0.04f, 0.035f), p.metalDark, Small);
                c.Part(Shape.Box(V(g.x + 0.18f, g.y - 0.01f), new Vector2(0.04f, 0.1f), 0.015f), p.metal, Flat(0.012f));
            }

            // Pruvadaki kırık delik
            Sdf hole = Shape.Polygon(
                V(-1.12f, 0.5f), V(-1.05f, 0.56f), V(-1.0f, 0.51f), V(-0.93f, 0.55f), V(-0.88f, 0.48f), V(-0.86f, 0.4f),
                V(-0.9f, 0.33f), V(-0.97f, 0.31f), V(-1.04f, 0.35f), V(-1.1f, 0.33f), V(-1.13f, 0.41f));
            c.Part(Shape.Inflate(hole, 0.03f), p.woodLight, new Style(0f, 0.02f, 0.015f, 0.6f));
            c.Part(hole, p.glassDark, new Style(0.016f, 0f, 0f, 0f));

            // Midyeler, deniz şakayıkları, mercan
            Vector3[] barnacles =
            {
                new Vector3(-0.66f, 0.17f, 0.04f), new Vector3(-0.57f, 0.14f, 0.028f), new Vector3(-0.5f, 0.2f, 0.022f),
                new Vector3(0.62f, 0.2f, 0.03f), new Vector3(0.7f, 0.17f, 0.022f), new Vector3(1.3f, 0.6f, 0.03f), new Vector3(1.34f, 0.52f, 0.022f)
            };
            foreach (Vector3 b in barnacles)
            {
                c.Part(Shape.Circle(V(b.x, b.y), b.z), p.stoneLight, new Style(0.014f, 0.012f, 0.008f, 0.5f));
                c.Ink(Shape.Circle(V(b.x, b.y + b.z * 0.2f), b.z * 0.35f), A(p.outline, 0.7f));
            }
            Sdf coral = Shape.Union(
                Shape.Taper(V(1.02f, 0.16f), V(1.12f, 0.48f), 0.055f, 0.03f),
                Shape.Taper(V(1.07f, 0.3f), V(1.28f, 0.44f), 0.036f, 0.02f),
                Shape.Taper(V(1.02f, 0.22f), V(0.88f, 0.42f), 0.04f, 0.022f),
                Shape.Circle(V(1.12f, 0.5f), 0.036f), Shape.Circle(V(1.29f, 0.45f), 0.028f), Shape.Circle(V(0.87f, 0.44f), 0.03f));
            c.Part(coral, p.coral, new Style(0.022f, 0.04f, 0.02f, 0.6f));
            foreach (Vector2 an in new[] { new Vector2(-1.32f, 0.14f), new Vector2(0.15f, 0.18f) })
            {
                c.Part(Shape.Box(V(an.x, an.y + 0.06f), new Vector2(0.09f, 0.12f), 0.03f), p.coralLight, Small);
                for (int t = -2; t <= 2; t++)
                    c.Part(Shape.Taper(V(an.x + t * 0.02f, an.y + 0.11f), V(an.x + t * 0.05f, an.y + 0.22f + Mathf.Abs(t) * -0.02f), 0.014f, 0.006f), p.coralLight, Flat(0.008f));
            }
        }

        static void KaleLights(ArtCanvas c, ArtPalette p)
        {
            foreach (Vector2 w in KaleWindows) c.Glow(V(w.x, w.y), 0.2f, A(p.glowWarm, 0.75f));
            c.Glow(V(KaleShellEye.x, KaleShellEye.y), 0.26f, A(p.glowWarm, 0.7f));
            c.Glow(V(KaleLantern.x, KaleLantern.y), 0.28f, A(p.glowWarm, 0.85f));
            foreach (Vector2 g in KaleGunPorts) c.Glow(V(g.x, g.y), 0.1f, A(p.glowWarm, 0.35f));
        }

        static void KaleMast(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Segment(V(0f, 0f), V(0f, 1.1f), 0.045f), p.woodDark, Medium);
            c.Part(Shape.Segment(V(-0.1f, 0.84f), V(0.24f, 0.84f), 0.03f), p.wood, Small);
            c.Part(Shape.Circle(V(0f, 1.13f), 0.05f), p.brass, Small);
        }

        // Beyaz çizilir; oyunda takım rengiyle boyanır
        static void KaleFlag(ArtCanvas c, ArtPalette p)
        {
            Sdf flag = Shape.Subtract(
                Shape.Polygon(V(0f, 0.28f), V(0.28f, 0.31f), V(0.58f, 0.24f), V(0.44f, 0.14f), V(0.56f, 0.02f), V(0.28f, -0.01f), V(0f, 0f)),
                Shape.Circle(V(0.36f, 0.2f), 0.026f));
            c.Part(flag, p.pearl, new Style(0.025f, 0.07f, 0.03f, 0.5f));
            c.Ink(Shape.Ring(Shape.Circle(V(0.17f, 0.14f), 0.06f), 0.02f), Gray(0.6f), flag);
        }

        static void Seaweed(ArtCanvas c, ArtPalette p)
        {
            const int steps = 11;
            var parts = new Sdf[steps + 1];
            Vector2 prev = V(0f, 0f);
            for (int i = 1; i <= steps; i++)
            {
                float y = i * 0.06f;
                Vector2 next = V(0.05f * Mathf.Sin(y * 10f), y);
                parts[i - 1] = Shape.Taper(prev, next, Mathf.Lerp(0.045f, 0.016f, (i - 1) / (float)steps), Mathf.Lerp(0.045f, 0.016f, i / (float)steps));
                prev = next;
            }
            parts[steps] = Shape.Union(
                Shape.Box(V(0.07f, 0.33f), new Vector2(0.13f, 0.045f), 0.02f, 35f),
                Shape.Box(V(-0.06f, 0.49f), new Vector2(0.11f, 0.038f), 0.017f, -35f));
            c.Part(Shape.Union(parts), p.seaweed, new Style(0.02f, 0.03f, 0.018f, 0.6f));
        }

        static void SmallBubble(ArtCanvas c, ArtPalette p)
        {
            Sdf bubble = Shape.Circle(V(0f, 0f), 0.055f);
            c.Ink(bubble, A(p.glowCyan, 0.25f));
            c.Ink(Shape.Ring(bubble, 0.014f), A(p.glowCyan, 0.95f));
            c.Ink(Shape.Circle(V(-0.02f, 0.02f), 0.014f), A(p.pearl, 0.95f));
        }

        // ---------------- İnci Çiftliği ----------------

        static void FarmBase(ArtCanvas c, ArtPalette p)
        {
            Sdf rock = Shape.SmoothUnion(
                Shape.Ellipse(V(0f, 0.1f), new Vector2(0.6f, 0.12f)),
                Shape.Union(Shape.Ellipse(V(-0.3f, 0.15f), new Vector2(0.3f, 0.12f)), Shape.Ellipse(V(0.32f, 0.13f), new Vector2(0.28f, 0.11f))),
                0.06f);
            c.Part(rock, p.stone, Medium);
            c.Part(Shape.Circle(V(-0.55f, 0.05f), 0.05f), p.stoneLight, Small);
            c.Part(Shape.Circle(V(0.6f, 0.05f), 0.04f), p.stoneLight, Small);
        }

        static void FarmBottomShell(ArtCanvas c, ArtPalette p)
        {
            Sdf bowl = Shape.Intersect(Shape.Ellipse(V(0.02f, 0.3f), new Vector2(0.6f, 0.2f)), Shape.Box(V(0f, 0.16f), new Vector2(2f, 0.42f)));
            c.Part(bowl, p.shell, new Style(0.03f, 0.09f, 0.03f, 0.55f));
            Sdf inside = Shape.Inflate(bowl, -0.02f);
            for (int i = 0; i < 7; i++)
            {
                float x = -0.42f + i * 0.14f;
                c.Ink(Shape.Segment(V(x * 0.85f, 0.15f), V(x, 0.33f), 0.008f), A(p.shellLight, 0.8f), inside);
            }
            c.Part(Shape.Ellipse(V(0.02f, 0.36f), new Vector2(0.52f, 0.055f)), p.nacre, new Style(0f, 0.03f, 0f, 0f));
            c.Ink(Shape.Intersect(bowl, Shape.Box(V(0f, 0.345f), new Vector2(2f, 0.03f))), p.nacre);
        }

        static void Pearl(ArtCanvas c, ArtPalette p)
        {
            Sdf pearl = Shape.Circle(V(0f, 0f), 0.15f);
            c.Part(pearl, p.pearl, new Style(0.025f, 0.07f, 0.05f, 0.9f));
            c.Ink(Shape.Polyline(0.007f, Shape.Spiral(V(0.02f, -0.02f), 0.015f, 0.07f, 1.1f, 18)), A(p.shellLight, 0.55f), pearl);
            c.Ink(Shape.Circle(V(-0.05f, 0.06f), 0.035f), Color.white);
        }

        // Menteşe (0,0) noktasında; kabuk sağa doğru uzanır
        static void FarmTopShell(ArtCanvas c, ArtPalette p)
        {
            Sdf dome = Shape.Intersect(Shape.Ellipse(V(0.6f, 0f), new Vector2(0.62f, 0.3f)), Shape.Box(V(0.6f, 0.2f), new Vector2(1.6f, 0.44f)));
            var scallops = new Sdf[8];
            for (int k = 0; k < 8; k++) scallops[k] = Shape.Circle(V(0.08f + 0.16f * k, -0.035f), 0.055f);
            Sdf shell = Shape.Subtract(dome, Shape.Union(scallops));
            c.Part(shell, Color.Lerp(p.shell, p.shellLight, 0.5f), new Style(0.03f, 0.1f, 0.035f, 0.6f));
            Sdf inside = Shape.Inflate(shell, -0.025f);
            for (int a = 20; a <= 160; a += 20)
            {
                float r = a * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
                c.Ink(Shape.Segment(V(0.6f + dir.x * 0.08f, -0.02f + dir.y * 0.04f), V(0.6f + dir.x * 0.56f, -0.02f + dir.y * 0.27f), 0.008f), A(p.shell, 0.9f), inside);
            }
            c.Ink(Shape.Ellipse(V(0.45f, 0.2f), new Vector2(0.2f, 0.035f)), A(p.nacre, 0.5f), inside);
        }

        // Beyaz flama; oyunda takım rengiyle boyanır
        static void Pennant(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Segment(V(0f, 0f), V(0f, 0.52f), 0.018f), Gray(0.35f), Small);
            c.Part(Shape.Polygon(V(0.02f, 0.52f), V(0.29f, 0.45f), V(0.02f, 0.37f)), p.pearl, Small);
        }

        // ---------------- Torpido Kulesi ----------------

        /// <summary>
        /// Kule: taş bir kaide üstünde yükselen dev bir burgu salyangozu kabuğu (turritella).
        /// Kıvrımlar krem ve kiremit çizgili; tepede namlunun döndüğü pirinç bilezik, gövdede lomboz.
        /// </summary>
        static void TowerBody(ArtCanvas c, ArtPalette p)
        {
            // Taş kaide: üst üste yığılmış yuvarlak kayalar
            c.Part(Shape.Polygon(V(-0.58f, -0.02f), V(0.58f, -0.02f), V(0.5f, 0.2f), V(-0.5f, 0.2f)), p.stone, Medium);
            foreach (Vector3 r in new[] { new Vector3(-0.36f, 0.12f, 0.13f), new Vector3(0.02f, 0.14f, 0.15f), new Vector3(0.38f, 0.11f, 0.12f) })
                c.Part(Shape.Ellipse(V(r.x, r.y), new Vector2(r.z * 1.35f, r.z)), p.stoneLight, Small);

            // Burgu kabuk: alttan üste incelen dört kıvrım
            Color cream = new Color(0.92f, 0.84f, 0.68f, 1f);
            Color tile = new Color(0.70f, 0.40f, 0.28f, 1f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.36f + i * 0.21f;
                float w = 0.78f - i * 0.1f;
                Sdf whorl = Shape.Box(V(0f, y), new Vector2(w, 0.26f), 0.12f, i % 2 == 0 ? 4f : -4f);
                c.Part(whorl, cream, Medium);
                Sdf inner = Shape.Inflate(whorl, -0.025f);
                for (int k = -3; k <= 3; k++)
                    c.Ink(Shape.Taper(V(k * w * 0.13f - 0.04f, y + 0.12f), V(k * w * 0.13f + 0.04f, y - 0.12f), 0.028f, 0.018f), A(tile, 0.8f), inner);
                c.Ink(Shape.Box(V(0f, y - 0.1f), new Vector2(w, 0.035f), 0f, i % 2 == 0 ? 4f : -4f), A(p.outline, 0.2f), inner);
            }

            // Lomboz
            c.Part(Shape.Circle(V(0f, 0.6f), 0.11f), p.brass, Small);
            c.Part(Shape.Circle(V(0f, 0.6f), 0.072f), p.glassDark, Flat(0.016f));
            c.Ink(Shape.Circle(V(-0.025f, 0.625f), 0.02f), p.glowCyan);

            // Tepe: pirinç bilezik ve döner yuva
            c.Part(Shape.Box(V(0f, 1.18f), new Vector2(0.56f, 0.12f), 0.04f), p.brass, Medium);
            for (float x = -0.2f; x <= 0.21f; x += 0.1f)
                c.Ink(Shape.Circle(V(x, 1.18f), 0.018f), p.brassDark);
            Sdf seat = Shape.Intersect(Shape.Circle(V(0f, 1.2f), 0.27f), Shape.Box(V(0f, 1.4f), new Vector2(1f, 0.4f)));
            c.Part(seat, p.metal, Medium);
            c.Ink(Shape.Ellipse(V(-0.08f, 1.36f), new Vector2(0.1f, 0.03f)), A(Color.white, 0.4f), seat);

            // Fener yuvası (sol), midye ve mercan
            c.Part(Shape.Box(V(-0.34f, 1.1f), new Vector2(0.12f, 0.09f), 0.02f), p.brassDark, Small);
            c.Part(Shape.Circle(V(-0.34f, 1.19f), 0.05f), p.pearl, Small);
            foreach (Vector3 b in new[] { new Vector3(0.3f, 0.3f, 0.035f), new Vector3(0.36f, 0.25f, 0.025f), new Vector3(-0.32f, 0.46f, 0.028f) })
            {
                c.Part(Shape.Circle(V(b.x, b.y), b.z), p.stoneLight, Flat(0.012f));
                c.Ink(Shape.Circle(V(b.x, b.y), b.z * 0.35f), A(p.outline, 0.7f));
            }
            c.Part(Shape.Union(Shape.Taper(V(-0.46f, 0.18f), V(-0.52f, 0.42f), 0.035f, 0.02f), Shape.Taper(V(-0.48f, 0.28f), V(-0.36f, 0.4f), 0.025f, 0.015f),
                Shape.Circle(V(-0.52f, 0.44f), 0.026f), Shape.Circle(V(-0.35f, 0.41f), 0.02f)), p.coral, Small);
        }

        // Pivot namlunun dönme merkezinde; namlu +x yönünde. Ağzı balık başı biçiminde dökülmüş bronz top.
        static void TowerBarrel(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.14f), p.brassDark, Medium);
            Sdf barrel = Shape.Taper(V(0.05f, 0f), V(0.66f, 0f), 0.1f, 0.075f);
            c.Part(barrel, p.brass, new Style(0.025f, 0.05f, 0.025f, 0.6f));
            foreach (float x in new[] { 0.22f, 0.44f })
                c.Part(Shape.Box(V(x, 0f), new Vector2(0.05f, 0.2f), 0.015f), p.brassDark, Small);
            // Balık başı namlu ağzı: açık ağız, göz, solungaç
            Sdf head = Shape.Subtract(Shape.Ellipse(V(0.76f, 0f), new Vector2(0.13f, 0.12f)), Shape.Polygon(V(0.8f, 0f), V(0.92f, 0.08f), V(0.92f, -0.08f)));
            c.Part(head, p.brass, Small);
            c.Ink(Shape.Circle(V(0.84f, 0f), 0.04f), p.glassDark);
            c.Ink(Shape.Circle(V(0.75f, 0.05f), 0.022f), p.outline);
            c.Ink(Shape.Circle(V(0.745f, 0.057f), 0.008f), A(Color.white, 0.9f));
            c.Ink(Shape.Polyline(0.01f, V(0.68f, 0.07f), V(0.66f, 0f), V(0.68f, -0.07f)), p.brassDark);
            c.Ink(Shape.Ellipse(V(0.35f, 0.045f), new Vector2(0.22f, 0.018f)), A(Color.white, 0.45f), barrel);
        }

        static void Beacon(ArtCanvas c)
        {
            c.Glow(V(0f, 0f), 0.22f, new Color(1f, 1f, 1f, 0.95f));
            c.Ink(Shape.Circle(V(0f, 0f), 0.045f), Color.white);
        }

        // ---------------- Baloncuk Kubbesi ----------------

        static void DomeBase(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Polygon(V(-0.5f, 0f), V(0.5f, 0f), V(0.36f, 0.2f), V(-0.36f, 0.2f)), p.stone, Medium);
            c.Part(Shape.Box(V(0f, 0.22f), new Vector2(0.8f, 0.09f), 0.035f), p.stoneLight, Small);
            Sdf cradle = Shape.Intersect(
                Shape.Subtract(Shape.Circle(V(0f, 0.56f), 0.38f), Shape.Circle(V(0f, 0.6f), 0.33f)),
                Shape.Box(V(0f, 0.36f), new Vector2(1f, 0.4f)));
            c.Part(cradle, p.brass, Medium);
            c.Part(Shape.Circle(V(0f, 0.1f), 0.075f), p.brassDark, Small);
        }

        static void DomeCore(ArtCanvas c, ArtPalette p)
        {
            Sdf orb = Shape.Circle(V(0f, 0f), 0.3f);
            c.Part(orb, p.glowCyan, new Style(0.028f, 0.1f, 0.05f, 0.8f));
            // Tek kıvrım: temaya küçük bir Van Gogh dokunuşu
            c.Ink(Shape.Polyline(0.012f, Shape.Spiral(V(0.02f, -0.03f), 0.02f, 0.2f, 1.6f, 40, 0.5f)), A(Color.white, 0.55f), Shape.Circle(V(0f, 0f), 0.27f));
            c.Ink(Shape.Ellipse(V(-0.11f, 0.13f), new Vector2(0.08f, 0.045f)), A(Color.white, 0.9f));
            c.Ink(Shape.Circle(V(-0.02f, 0.19f), 0.02f), Color.white);
        }

        // Beyaz mücevher; oyunda takım rengiyle boyanır
        static void Gem(ArtCanvas c, ArtPalette p)
        {
            Sdf gem = Shape.Polygon(V(0f, 0.07f), V(0.07f, 0f), V(0f, -0.07f), V(-0.07f, 0f));
            c.Part(gem, p.pearl, new Style(0.018f, 0.03f, 0.02f, 0.7f));
            c.Ink(Shape.Circle(V(-0.015f, 0.02f), 0.012f), Color.white);
        }

        // ---------------- Denizaltı (beyaz çizilir, görünüm/skin renklendirir) ----------------

        // Jules Verne esintili, perçinli plakalardan bir denizaltı: sivri pruva mahmuzu, sırt ve kuyruk
        // yüzgeçleri, kubbeli kumanda kulesi, gövde boyunca lomboz sırası. Hepsi beyaz çizilir; skin boyar.
        static Sdf SubHullShape() => Shape.SmoothUnion(
            Shape.SmoothUnion(Shape.Ellipse(V(0.02f, 0f), new Vector2(0.8f, 0.33f)), Shape.Ellipse(V(-0.5f, -0.01f), new Vector2(0.46f, 0.25f)), 0.12f),
            Shape.Union(
                Shape.Polygon(V(0.62f, 0.12f), V(1.02f, -0.04f), V(0.62f, -0.16f)),                     // pruva mahmuzu
                Shape.Polygon(V(-0.78f, 0.06f), V(-1.02f, 0.3f), V(-0.96f, 0.02f), V(-1.02f, -0.27f), V(-0.8f, -0.08f)), // kuyruk yüzgeci
                Shape.Polygon(V(0.2f, 0.27f), V(0.5f, 0.32f), V(0.52f, 0.22f)),                         // sırt yüzgeci
                Shape.Polygon(V(-0.05f, -0.28f), V(0.25f, -0.44f), V(0.32f, -0.26f))),                   // karın yüzgeci
            0.04f);
        static Sdf SubTowerShape() => Shape.Union(
            Shape.Inflate(Shape.Polygon(V(-0.38f, 0.22f), V(0.1f, 0.22f), V(0.04f, 0.5f), V(-0.3f, 0.5f)), 0.035f),
            Shape.Intersect(Shape.Circle(V(-0.13f, 0.5f), 0.15f), Shape.Box(V(-0.13f, 0.6f), new Vector2(0.4f, 0.2f))));
        static Sdf SubPeriscope() => Shape.Union(Shape.Segment(V(0.0f, 0.58f), V(0.0f, 0.82f), 0.022f), Shape.Segment(V(0.0f, 0.82f), V(0.12f, 0.82f), 0.026f));
        static Sdf SubSilhouette() => Shape.Union(SubHullShape(), SubTowerShape(), SubPeriscope(), Shape.Circle(V(0.38f, 0.02f), 0.155f));

        static void SubHull(ArtCanvas c) => SubHull(c, White);
        static void SubHull(ArtCanvas c, Color fill)
        {
            Sdf hull = SubHullShape();
            c.Part(hull, fill, new Style(0f, 0.16f, 0.045f, 0.6f));
            Sdf inside = Shape.Inflate(hull, -0.03f);
            Color seam = A(Mul(fill, Gray(0.62f)), 0.9f), rivet = Mul(fill, Gray(0.52f)), dark = Mul(fill, Gray(0.42f));
            // Karın: koyu plaka bandı
            c.Part(Shape.Intersect(inside, Shape.Box(V(0f, -0.27f), new Vector2(3f, 0.16f))), Mul(fill, Gray(0.8f)), new Style(0f, 0.05f, 0f, 0f));
            // Yüzgeçlerde kaburga çizgileri
            foreach (float y in new[] { 0.16f, 0.02f, -0.14f })
                c.Ink(Shape.Segment(V(-0.82f, y * 0.4f), V(-0.99f, y * 1.3f), 0.011f), seam, inside);
            c.Ink(Shape.Segment(V(0.28f, 0.27f), V(0.46f, 0.29f), 0.009f), seam, inside);
            // Kavisli plaka dikişleri ve perçin sıraları
            foreach (float x in new[] { -0.62f, -0.36f, -0.06f, 0.24f, 0.52f })
            {
                var pts = new Vector2[9];
                for (int i = 0; i < pts.Length; i++)
                {
                    float u = i / (pts.Length - 1f) * 2f - 1f;
                    pts[i] = V(x + (1f - u * u) * 0.04f, u * 0.36f);
                }
                c.Ink(Shape.Polyline(0.011f, pts), seam, inside);
                for (int i = 1; i < pts.Length - 1; i += 2) c.Ink(Shape.Circle(pts[i] + new Vector2(0.03f, 0f), 0.012f), rivet, inside);
            }
            // Lomboz sırası (önde büyük kokpit lombozu ayrı katman)
            foreach (float x in new[] { -0.48f, -0.24f, 0.0f })
            {
                c.Ink(Shape.Circle(V(x, 0.04f), 0.062f), rivet, inside);
                c.Ink(Shape.Circle(V(x, 0.04f), 0.045f), dark, inside);
                c.Ink(Shape.Circle(V(x - 0.015f, 0.055f), 0.014f), A(White, 0.8f), inside);
            }
            // Mahmuzun dişleri ve pruva feneri
            c.Ink(Shape.Polyline(0.01f, V(0.66f, -0.06f), V(0.74f, -0.02f), V(0.8f, -0.07f), V(0.88f, -0.03f), V(0.95f, -0.05f)), dark, inside);
            c.Part(Shape.Box(V(0.62f, 0.25f), new Vector2(0.1f, 0.07f), 0.025f), Mul(fill, Gray(0.7f)), new Style(0f, 0.02f, 0f, 0f));
            c.Ink(Shape.Circle(V(0.67f, 0.25f), 0.025f), new Color(1f, 0.92f, 0.6f, 1f));
            // Kuyruk mili
            c.Part(Shape.Box(V(-0.9f, 0f), new Vector2(0.14f, 0.07f), 0.03f), Mul(fill, Gray(0.65f)), new Style(0f, 0.02f, 0f, 0f));
        }

        static void SubTower(ArtCanvas c) => SubTower(c, White);
        static void SubTower(ArtCanvas c, Color fill)
        {
            Sdf tower = SubTowerShape();
            c.Part(tower, fill, new Style(0f, 0.08f, 0.03f, 0.6f));
            Sdf inside = Shape.Inflate(tower, -0.025f);
            // Kubbe kapak, korkuluk ve küçük lomboz
            c.Ink(Shape.Box(V(-0.13f, 0.5f), new Vector2(0.5f, 0.02f)), Mul(fill, Gray(0.6f)), inside);
            c.Ink(Shape.Circle(V(-0.13f, 0.62f), 0.025f), Mul(fill, Gray(0.5f)));
            c.Ink(Shape.Polyline(0.008f, V(-0.42f, 0.24f), V(-0.42f, 0.36f), V(-0.32f, 0.36f)), Mul(fill, Gray(0.55f)));
            c.Ink(Shape.Circle(V(-0.12f, 0.36f), 0.052f), Mul(fill, Gray(0.5f)));
            c.Ink(Shape.Circle(V(-0.12f, 0.36f), 0.036f), Mul(fill, Gray(0.3f)));
            c.Ink(Shape.Circle(V(-0.133f, 0.373f), 0.011f), White);
            foreach (float x in new[] { -0.32f, 0.04f })
                c.Ink(Shape.Circle(V(x, 0.29f), 0.012f), Mul(fill, Gray(0.55f)), inside);
        }

        static void SubPorthole(ArtCanvas c) => SubPorthole(c, White);
        static void SubPorthole(ArtCanvas c, Color fill)
        {
            c.Part(Shape.Circle(V(0.38f, 0.02f), 0.11f), fill, new Style(0f, 0.04f, 0.03f, 0.7f));
            c.Ink(Shape.Segment(V(0.3f, 0.02f), V(0.46f, 0.02f), 0.008f), A(White, 0.35f));
            c.Ink(Shape.Segment(V(0.38f, -0.06f), V(0.38f, 0.1f), 0.008f), A(White, 0.35f));
            c.Ink(Shape.Circle(V(0.34f, 0.06f), 0.03f), White);
        }

        static void Propeller(ArtCanvas c) => Propeller(c, White);
        static void Propeller(ArtCanvas c, Color fill)
        {
            Sdf blades = Shape.Union(
                Shape.Ellipse(V(0f, 0.15f), new Vector2(0.055f, 0.14f)),
                Shape.Ellipse(V(0f, -0.15f), new Vector2(0.055f, 0.14f)),
                Shape.Circle(V(0f, 0f), 0.05f));
            c.Part(blades, fill, new Style(0.022f, 0.03f, 0.02f, 0.5f));
        }

        // ---------------- Yardımcılar ----------------

        // ---------------- Şamandıra ----------------

        static void BuoyBase(ArtCanvas c, ArtPalette p)
        {
            // Bağlama kaidesi: taş blok, üstünde pirinç halka; halkadan şamandıraya kısa zincir
            c.Part(Shape.Polygon(V(-0.42f, 0f), V(0.42f, 0f), V(0.32f, 0.2f), V(-0.32f, 0.2f)), p.stone, Medium);
            c.Part(Shape.Box(V(0f, 0.21f), new Vector2(0.56f, 0.07f), 0.03f), p.stoneLight, Small);
            for (int i = 0; i < 5; i++)
            {
                float y = 0.36f + i * 0.11f;
                Sdf link = i % 2 == 0
                    ? Shape.Ring(Shape.Ellipse(V(0f, y), new Vector2(0.045f, 0.07f)), 0.022f)
                    : Shape.Box(V(0f, y), new Vector2(0.028f, 0.12f), 0.014f);
                c.Part(link, p.metal, Flat(0.016f));
            }
            c.Part(Shape.Ring(Shape.Circle(V(0f, 0.27f), 0.06f), 0.028f), p.brass, Small);
            c.Part(Shape.Circle(V(-0.3f, 0.06f), 0.035f), p.stoneLight, Small);
        }

        static Sdf BuoyBodyShape() => Shape.SmoothUnion(
            Shape.Ellipse(V(0f, 0f), new Vector2(0.3f, 0.24f)),
            Shape.Polygon(V(-0.14f, 0.16f), V(0.14f, 0.16f), V(0.07f, 0.34f), V(-0.07f, 0.34f)), 0.05f);

        static void BuoyFloat(ArtCanvas c, ArtPalette p)
        {
            // Gövde; ortasındaki şerit ayrı çizilir ve takım rengine boyanır
            Sdf body = BuoyBodyShape();
            c.Part(body, p.pearl, Medium);
            c.Ink(Shape.Box(V(0f, -0.19f), new Vector2(0.7f, 0.1f)), A(p.metalDark, 0.9f), Shape.Inflate(body, -0.012f));
            c.Part(Shape.Segment(V(0f, 0.34f), V(0f, 0.48f), 0.022f), p.metalDark, Flat(0.014f));
            c.Part(Shape.Circle(V(0f, 0.52f), 0.055f), p.brass, Small);
            c.Ink(Shape.Ellipse(V(-0.11f, 0.1f), new Vector2(0.07f, 0.04f)), A(Color.white, 0.85f));
        }

        static void BuoyStripe(ArtCanvas c, ArtPalette p)
        {
            Sdf band = Shape.Intersect(Shape.Inflate(BuoyBodyShape(), -0.012f), Shape.Box(V(0f, 0.0f), new Vector2(0.8f, 0.13f)));
            c.Part(band, White, new Style(0f, 0.05f, 0.02f, 0.4f));
        }

        // Yatay zincir döşemesi: bir halka yandan, bir halka önden
        static void ChainTile(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Ring(Shape.Ellipse(V(0.06f, 0f), new Vector2(0.062f, 0.04f)), 0.022f), p.metalLight, Flat(0.012f));
            c.Part(Shape.Box(V(0.18f, 0f), new Vector2(0.12f, 0.03f), 0.015f), p.metal, Flat(0.012f));
        }

        static void Star(ArtCanvas c, ArtPalette p)
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 0.085f : 0.038f;
                points[i] = V(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            c.Part(Shape.Inflate(Shape.Polygon(points), 0.008f), p.brass, new Style(0.016f, 0.025f, 0.015f, 0.8f));
            c.Ink(Shape.Circle(V(-0.015f, 0.02f), 0.014f), Color.white);
        }

        // ---------------- İnci Taşı (toprağın içinde) ----------------

        static Sdf StoneShape() => Shape.Inflate(Shape.Polygon(V(-0.44f, -0.22f), V(-0.4f, 0.02f), V(-0.28f, 0.16f), V(-0.1f, 0.3f), V(0.16f, 0.29f), V(0.34f, 0.16f), V(0.45f, -0.04f), V(0.42f, -0.22f)), 0.03f);

        /// <summary>
        /// İnci madeni: zemine yarı gömülü, iri ve pürüzlü bir kaya. Yüzeyinde ince sedef damarları,
        /// çatlaklarına gömülü inciler; çevresinde hafif, mavi bir ışıltı. Kırıldıkça inci verir.
        /// </summary>
        static void Stone(ArtCanvas c, ArtPalette p)
        {
            Color rockBase = new Color(0.42f, 0.44f, 0.48f, 1f);
            Color rockLight = new Color(0.6f, 0.62f, 0.66f, 1f);
            Color vein = new Color(0.78f, 0.92f, 0.98f, 1f);

            // Arkada hafif mavi ışıltı
            c.Glow(V(0f, 0.04f), 0.5f, A(p.glowCyan, 0.32f));

            Sdf rock = StoneShape();
            c.Part(rock, rockBase, Big);
            Sdf inside = Shape.Inflate(rock, -0.02f);
            // Kaya yüzleri: açık üst yüzey, koyu yan yüzler (taş gibi köşeli)
            c.Ink(Shape.Polygon(V(-0.3f, 0.12f), V(-0.12f, 0.27f), V(0.14f, 0.26f), V(0.3f, 0.12f), V(0.04f, 0.06f)), A(rockLight, 0.55f), inside);
            c.Ink(Shape.Polygon(V(0.04f, 0.06f), V(0.3f, 0.12f), V(0.4f, -0.08f), V(0.18f, -0.2f)), A(p.outline, 0.18f), inside);
            c.Ink(Shape.Polyline(0.008f, V(-0.3f, 0.12f), V(0.04f, 0.06f), V(0.3f, 0.12f)), A(p.outline, 0.35f), inside);
            c.Ink(Shape.Polyline(0.008f, V(0.04f, 0.06f), V(0.18f, -0.2f)), A(p.outline, 0.35f), inside);
            // Sedef damarları (hafif mavi parlaklık)
            c.Ink(Shape.Polyline(0.018f, V(-0.38f, -0.06f), V(-0.2f, 0.0f), V(-0.06f, -0.08f), V(0.08f, -0.02f)), A(vein, 0.85f), inside);
            c.Ink(Shape.Polyline(0.012f, V(0.12f, 0.18f), V(0.22f, 0.04f), V(0.34f, 0.0f)), A(vein, 0.75f), inside);
            c.Ink(Shape.Polyline(0.006f, V(-0.38f, -0.06f), V(-0.2f, 0.0f), V(-0.06f, -0.08f), V(0.08f, -0.02f)), A(Color.white, 0.9f), inside);
            // Çatlaklarına gömülü inciler
            foreach (Vector3 q in new[] { new Vector3(-0.2f, 0.0f, 0.045f), new Vector3(0.08f, -0.03f, 0.038f), new Vector3(0.24f, 0.05f, 0.032f), new Vector3(-0.08f, 0.16f, 0.028f) })
            {
                c.Ink(Shape.Circle(V(q.x, q.y - 0.006f), q.z + 0.012f), A(p.outline, 0.55f));
                c.Part(Shape.Circle(V(q.x, q.y), q.z), p.pearl, new Style(0.006f, 0.012f, 0.012f, 0.8f));
                c.Ink(Shape.Circle(V(q.x - q.z * 0.35f, q.y + q.z * 0.35f), q.z * 0.3f), Color.white);
            }
            // Yüzeyde taş dokusu: küçük çukurlar
            for (int i = 0; i < 14; i++)
            {
                Vector2 at = V(-0.36f + Mathf.PerlinNoise(i * 1.7f, 3f) * 0.72f, -0.18f + Mathf.PerlinNoise(i * 2.3f, 8f) * 0.4f);
                c.Ink(Shape.Circle(at, 0.01f + 0.008f * (i % 3)), A(p.outline, 0.22f), inside);
            }
        }

        /// <summary>
        /// Yapı temeli (beyaz/gri çizilir, zemin rengiyle boyanır): yapının altından toprağa uzanan
        /// yığılmış toprak ve yarı gömülü taşlar. Yamaçta yapı ile zemin arasındaki boşluğu kapatır.
        /// Genişlik 1 birim; yapının genişliğine ölçeklenir. Üst kenarı y = 0.
        /// </summary>
        static void Foundation(ArtCanvas c, ArtPalette p)
        {
            // Düz beyaz toprak yığını (zemin rengiyle boyanır, konturu yok): üstü yapının altına girer,
            // aşağı doğru genişleyip yamaca dökülür; alt kenarı saydamlaşarak zemine karışır.
            for (int i = 0; i < 10; i++)
            {
                float t = i / 9f;
                float w = Mathf.Lerp(0.58f, 0.78f, t), y = Mathf.Lerp(-0.08f, -0.62f, t);
                c.Ink(Shape.Ellipse(V(0f, y), new Vector2(w, 0.22f)), new Color(1f, 1f, 1f, Mathf.Lerp(0.5f, 0.06f, t)));
            }
            Sdf heap = Shape.SmoothUnion(Shape.Box(V(0f, -0.04f), new Vector2(1.16f, 0.16f), 0.06f), Shape.Ellipse(V(0f, -0.2f), new Vector2(0.6f, 0.24f)), 0.1f);
            c.Ink(heap, Color.white);
            // Yapının dibine düşen yumuşak gölge
            c.Ink(Shape.Intersect(heap, Shape.Box(V(0f, 0.02f), new Vector2(1.3f, 0.06f))), new Color(0.75f, 0.75f, 0.75f, 0.6f));
            // Toprağa gömülü birkaç taş ve kum tanesi
            foreach (Vector4 r in new[] { new Vector4(-0.42f, -0.12f, 0.07f, 0.045f), new Vector4(0.38f, -0.16f, 0.08f, 0.05f), new Vector4(0.05f, -0.3f, 0.06f, 0.035f) })
            {
                Sdf stone = Shape.Ellipse(V(r.x, r.y), new Vector2(r.z, r.w));
                c.Ink(Shape.Inflate(stone, 0.012f), Gray(0.62f));
                c.Ink(stone, Gray(0.82f));
                c.Ink(Shape.Ellipse(V(r.x - r.z * 0.25f, r.y + r.w * 0.3f), new Vector2(r.z * 0.45f, r.w * 0.3f)), Gray(0.95f));
            }
            for (int i = 0; i < 12; i++)
                c.Ink(Shape.Circle(V(-0.5f + i * 0.09f, -0.1f - Mathf.PerlinNoise(i * 1.3f, 2f) * 0.3f), 0.01f), new Color(0.7f, 0.7f, 0.7f, 0.8f));
        }

        static void StoneCracks(ArtCanvas c, ArtPalette p)
        {
            Sdf rock = Shape.Inflate(StoneShape(), -0.02f);
            Color crack = A(p.outline, 0.9f);
            c.Ink(Shape.Polyline(0.012f, V(-0.05f, 0.29f), V(-0.02f, 0.14f), V(-0.1f, 0.04f), V(-0.04f, -0.12f), V(-0.12f, -0.28f)), crack, rock);
            c.Ink(Shape.Polyline(0.01f, V(-0.02f, 0.14f), V(0.14f, 0.08f), V(0.28f, 0.14f)), crack, rock);
            c.Ink(Shape.Polyline(0.01f, V(-0.04f, -0.12f), V(0.12f, -0.18f), V(0.2f, -0.27f)), crack, rock);
            c.Ink(Shape.Polyline(0.009f, V(-0.1f, 0.04f), V(-0.26f, 0f), V(-0.4f, 0.06f)), crack, rock);
        }

        // ---------------- Hazine Sandığı ----------------

        static void ChestBody(ArtCanvas c, ArtPalette p)
        {
            Sdf box = Shape.Box(V(0f, 0.22f), new Vector2(0.84f, 0.42f), 0.04f);
            c.Part(box, p.wood, Big);
            for (int i = 0; i < 3; i++) c.Ink(Shape.Segment(V(-0.38f, 0.1f + i * 0.12f), V(0.38f, 0.1f + i * 0.12f), 0.006f), A(p.woodDark, 0.7f), box);
            c.Part(Shape.Box(V(-0.26f, 0.22f), new Vector2(0.08f, 0.44f), 0.02f), p.brass, Small);
            c.Part(Shape.Box(V(0.26f, 0.22f), new Vector2(0.08f, 0.44f), 0.02f), p.brass, Small);
            c.Part(Shape.Box(V(0f, 0.3f), new Vector2(0.17f, 0.17f), 0.03f), p.brassDark, Small);
            c.Part(Shape.Circle(V(0.5f, 0.05f), 0.05f), p.pearl, Small);
            c.Part(Shape.Circle(V(0.58f, 0.03f), 0.035f), p.pearl, Small);
            c.Part(Shape.Circle(V(-0.52f, 0.04f), 0.04f), p.pearl, Small);
        }

        // Menteşe (0,0) noktasında; kapak sağa doğru uzanır
        static void ChestLid(ArtCanvas c, ArtPalette p)
        {
            Sdf lid = Shape.Intersect(Shape.Ellipse(V(0.43f, 0f), new Vector2(0.45f, 0.24f)), Shape.Box(V(0.43f, 0.12f), new Vector2(1f, 0.25f)));
            lid = Shape.Union(lid, Shape.Box(V(0.43f, 0.01f), new Vector2(0.88f, 0.05f), 0.02f));
            c.Part(lid, p.woodLight, Big);
            c.Part(Shape.Intersect(lid, Shape.Box(V(0.17f, 0.1f), new Vector2(0.08f, 0.4f))), p.brass, Flat(0.012f));
            c.Part(Shape.Intersect(lid, Shape.Box(V(0.69f, 0.1f), new Vector2(0.08f, 0.4f))), p.brass, Flat(0.012f));
            c.Part(Shape.Circle(V(0f, 0f), 0.035f), p.brassDark, Small);
        }

        // ---------------- Volkanik Baca ----------------

        static Sdf VentShape() => Shape.SmoothUnion(
            Shape.Polygon(V(-0.48f, 0f), V(0.48f, 0f), V(0.3f, 0.45f), V(0.2f, 0.9f), V(0.16f, 1.12f), V(-0.06f, 1.12f), V(-0.14f, 0.82f), V(-0.3f, 0.42f)),
            Shape.Ellipse(V(-0.22f, 0.3f), new Vector2(0.22f, 0.2f)), 0.08f);

        static void VentBody(ArtCanvas c, ArtPalette p)
        {
            Color basalt = Color.Lerp(p.outline, p.stone, 0.45f);
            Sdf body = VentShape();
            c.Part(body, basalt, Big);
            for (int i = 0; i < 3; i++)
                c.Ink(Shape.Polyline(0.01f, V(-0.4f + i * 0.06f, 0.25f + i * 0.28f), V(0f, 0.3f + i * 0.28f), V(0.36f - i * 0.07f, 0.22f + i * 0.28f)), A(p.stone, 0.7f), body);
            c.Part(Shape.Ellipse(V(0.05f, 1.12f), new Vector2(0.15f, 0.05f)), p.brassDark, Small);
            c.Ink(Shape.Ellipse(V(0.05f, 1.12f), new Vector2(0.09f, 0.025f)), p.outline);
            c.Part(Shape.Ellipse(V(0.28f, 0.48f), new Vector2(0.08f, 0.05f)), p.brass, Small);
            c.Part(Shape.Ellipse(V(-0.18f, 0.72f), new Vector2(0.06f, 0.04f)), p.brass, Small);
            c.Part(Shape.Circle(V(-0.4f, 0.06f), 0.06f), p.stoneLight, Small);
        }

        static void VentCracks(ArtCanvas c, ArtPalette p)
        {
            Sdf body = Shape.Inflate(VentShape(), -0.03f);
            c.Ink(Shape.Polyline(0.022f, V(0.02f, 1.05f), V(-0.04f, 0.8f), V(0.06f, 0.6f), V(-0.06f, 0.36f), V(0.04f, 0.12f)), p.glowWarm, body);
            c.Ink(Shape.Polyline(0.016f, V(0.06f, 0.6f), V(0.22f, 0.5f)), p.glowWarm, body);
            c.Ink(Shape.Polyline(0.016f, V(-0.06f, 0.36f), V(-0.28f, 0.3f)), p.glowWarm, body);
            c.Glow(V(0.05f, 1.14f), 0.28f, A(p.coral, 0.7f));
        }

        // ---------------- Arayüz ----------------

        static void UiBubble(ArtCanvas c, ArtPalette p)
        {
            Sdf disk = Shape.Circle(V(0f, 0f), 0.46f);
            c.Ink(disk, A(Color.white, 0.3f));
            c.Ink(Shape.Ring(disk, 0.03f), A(Color.white, 0.95f));
            c.Ink(Shape.Ellipse(V(-0.18f, 0.22f), new Vector2(0.12f, 0.06f)), A(Color.white, 0.8f));
            c.Ink(Shape.Circle(V(0.24f, -0.25f), 0.03f), A(Color.white, 0.6f));
        }

        /// <summary>
        /// Yüzen Kabarcık: suda süzülen dev, saydam bir hava kabarcığı. İçinde ışıyan bir inci çekirdek,
        /// altında onu tutan pirinç bir bilezik ve sarkan iki yosun teli. Etki alanını genişletir.
        /// </summary>
        static void FloatBubble(ArtCanvas c, ArtPalette p)
        {
            Vector2 center = V(0f, 0.53f);
            const float r = 0.44f;
            // Altında sarkan yosun telleri
            c.Part(Shape.Polyline(0.016f, V(-0.05f, 0.1f), V(-0.09f, 0.02f), V(-0.06f, -0.06f)), p.seaweed, Flat(0.01f));
            c.Part(Shape.Polyline(0.014f, V(0.05f, 0.1f), V(0.1f, 0.03f), V(0.08f, -0.05f)), p.seaweedLight, Flat(0.01f));
            Sdf ball = Shape.Circle(center, r);
            c.Ink(ball, A(p.glowCyan, 0.16f));
            c.Glow(V(-0.06f, 0.6f), 0.4f, A(p.glowCyan, 0.18f));
            // Kalın alt kenar (suyun kırdığı ışık) ve ince üst kenar
            c.Ink(Shape.Intersect(Shape.Ring(ball, 0.05f), Shape.Circle(V(0.18f, 0.3f), 0.4f)), A(p.glowCyan, 0.55f));
            c.Ink(Shape.Ring(ball, 0.022f), A(Color.white, 0.85f));
            // Parlamalar
            c.Ink(Shape.Box(V(-0.17f, 0.76f), new Vector2(0.22f, 0.08f), 0.04f, 35f), A(Color.white, 0.85f));
            c.Ink(Shape.Circle(V(-0.29f, 0.62f), 0.025f), A(Color.white, 0.8f));
            c.Ink(Shape.Circle(V(0.2f, 0.27f), 0.03f), A(Color.white, 0.55f));
            // Van Gogh dokunuşu: içinde tek, çok hafif bir kıvrım
            c.Ink(Shape.Polyline(0.01f, Shape.Spiral(center + new Vector2(0.04f, -0.02f), 0.06f, 0.3f, 0.8f, 18, 2.4f)), A(Color.white, 0.22f));
            // Pirinç bilezik
            c.Part(Shape.Box(V(0f, 0.11f), new Vector2(0.26f, 0.07f), 0.03f), p.brass, Small);
            c.Ink(Shape.Circle(V(0f, 0.11f), 0.015f), p.brassDark);
        }

        static void FloatCore(ArtCanvas c, ArtPalette p)
        {
            c.Glow(V(0f, 0f), 0.3f, A(p.glowWarm, 0.75f));
            c.Part(Shape.Circle(V(0f, 0f), 0.085f), p.pearl, new Style(0.014f, 0.025f, 0.02f, 0.8f));
            c.Ink(Shape.Circle(V(-0.03f, 0.03f), 0.022f), A(Color.white, 0.9f));
        }

        static void UiRing(ArtCanvas c, ArtPalette p)
        {
            Sdf circle = Shape.Circle(V(0f, 0f), 0.9f);
            c.Ink(circle, A(Color.white, 0.07f));
            c.Ink(Shape.Ring(circle, 0.03f), A(Color.white, 0.55f));
            // Van Gogh dokunuşu: halkanın içinde altı kısa girdap
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector2 center = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.62f;
                c.Ink(Shape.Polyline(0.014f, Shape.Spiral(V(center.x, center.y), 0.02f, 0.11f, 1.2f, 24, a)), A(Color.white, 0.35f));
            }
        }

        // ---------------- Silahlar (namlular +x yönüne bakar; pivot döner kafa) ----------------

        static void RocketPod(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.15f), p.metalDark, Medium);
            c.Part(Shape.Box(V(0.42f, 0f), new Vector2(0.62f, 0.34f), 0.05f), p.metal, Medium);
            c.Part(Shape.Box(V(0.36f, 0.13f), new Vector2(0.44f, 0.04f)), p.brass, Flat(0.01f));
            for (int i = -1; i <= 1; i++)
            {
                float y = i * 0.1f;
                c.Part(Shape.Circle(V(0.73f, y), 0.045f), p.outline, Flat(0f));
                c.Part(Shape.Taper(V(0.72f, y), V(0.86f, y), 0.035f, 0.01f), p.coral, Small);
            }
        }

        static void CrabCannon(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.17f), p.brassDark, Medium);
            c.Part(Shape.Polygon(V(0.3f, 0.14f), V(0.42f, 0.3f), V(0.5f, 0.22f), V(0.4f, 0.14f)), p.coral, Small);
            c.Part(Shape.Polygon(V(0.3f, -0.14f), V(0.42f, -0.3f), V(0.5f, -0.22f), V(0.4f, -0.14f)), p.coral, Small);
            c.Part(Shape.Taper(V(0.05f, 0f), V(0.55f, 0f), 0.12f, 0.19f), p.brass, Medium);
            c.Part(Shape.Ellipse(V(0.59f, 0f), new Vector2(0.05f, 0.2f)), p.coral, Small);
            c.Ink(Shape.Ellipse(V(0.6f, 0f), new Vector2(0.025f, 0.13f)), p.outline);
        }

        static void AnglerLure(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.14f), p.metalDark, Medium);
            c.Part(Shape.Polyline(0.035f, V(0.05f, 0.02f), V(0.28f, 0.13f), V(0.55f, 0.14f), V(0.76f, 0.05f)), p.metalDark, Flat(0.014f));
            c.Glow(V(0.84f, 0.02f), 0.22f, A(p.glowCyan, 0.85f));
            c.Part(Shape.Circle(V(0.84f, 0.02f), 0.075f), p.glowCyan, new Style(0.016f, 0.02f, 0.03f, 0.9f));
            c.Ink(Shape.Circle(V(0.82f, 0.05f), 0.022f), Color.white);
        }

        static void SiloBody(ArtCanvas c, ArtPalette p)
        {
            Sdf bunker = Shape.Polygon(V(-0.55f, 0f), V(0.55f, 0f), V(0.45f, 0.62f), V(-0.45f, 0.62f));
            c.Part(bunker, p.metal, Big);
            Sdf band = Shape.Intersect(Shape.Inflate(bunker, -0.02f), Shape.Box(V(0f, 0.46f), new Vector2(1.3f, 0.12f)));
            c.Ink(band, p.brass);
            for (int i = -5; i <= 5; i++) c.Ink(Shape.Box(V(i * 0.13f, 0.46f), new Vector2(0.05f, 0.24f), 0f, 35f), p.outline, band);
            c.Part(Shape.Ellipse(V(0f, 0.63f), new Vector2(0.34f, 0.07f)), p.metalDark, Small);
            c.Part(Shape.Circle(V(-0.3f, 0.2f), 0.05f), p.brassDark, Small);
            c.Part(Shape.Circle(V(0.3f, 0.2f), 0.05f), p.brassDark, Small);
        }

        static void SiloNose(ArtCanvas c, ArtPalette p)
        {
            Sdf nose = Shape.Taper(V(0f, 0f), V(0.46f, 0f), 0.2f, 0.035f);
            c.Part(nose, p.pearl, Medium);
            c.Ink(Shape.Box(V(0.1f, 0f), new Vector2(0.07f, 0.5f)), p.coral, Shape.Inflate(nose, -0.01f));
        }

        // ---------------- Mermiler (+x yönüne bakar; kök 0.5 ölçekli olduğundan iki kat büyük çizilir) ----------------

        static void TorpedoArt(ArtCanvas c, ArtPalette p, Color body, float s)
        {
            Sdf hull = Shape.SmoothUnion(Shape.Ellipse(V(0.05f * s, 0f), new Vector2(0.4f * s, 0.15f * s)), Shape.Box(V(-0.3f * s, 0f), new Vector2(0.2f * s, 0.2f * s), 0.06f * s), 0.05f * s);
            c.Part(Shape.Polygon(V(-0.36f * s, 0.08f * s), V(-0.5f * s, 0.21f * s), V(-0.44f * s, 0.02f * s)), p.metalDark, Small);
            c.Part(Shape.Polygon(V(-0.36f * s, -0.08f * s), V(-0.5f * s, -0.21f * s), V(-0.44f * s, -0.02f * s)), p.metalDark, Small);
            c.Part(hull, body, Medium);
            c.Ink(Shape.Box(V(0.2f * s, 0f), new Vector2(0.06f * s, 0.4f * s)), p.coral, Shape.Inflate(hull, -0.01f));
            c.Ink(Shape.Ellipse(V(0.05f * s, 0.07f * s), new Vector2(0.22f * s, 0.03f * s)), A(Color.white, 0.6f));
        }

        static void AtomArt(ArtCanvas c, ArtPalette p)
        {
            Sdf hull = Shape.SmoothUnion(Shape.Ellipse(V(0.05f, 0f), new Vector2(0.6f, 0.24f)), Shape.Box(V(-0.45f, 0f), new Vector2(0.3f, 0.32f), 0.08f), 0.08f);
            c.Part(Shape.Polygon(V(-0.5f, 0.14f), V(-0.74f, 0.36f), V(-0.64f, 0.04f)), p.metalDark, Small);
            c.Part(Shape.Polygon(V(-0.5f, -0.14f), V(-0.74f, -0.36f), V(-0.64f, -0.04f)), p.metalDark, Small);
            c.Part(hull, p.pearl, Big);
            Sdf band = Shape.Intersect(Shape.Inflate(hull, -0.015f), Shape.Box(V(-0.05f, 0f), new Vector2(0.24f, 0.7f)));
            c.Ink(band, p.brass);
            for (int i = -3; i <= 3; i++) c.Ink(Shape.Box(V(-0.05f, i * 0.1f), new Vector2(0.3f, 0.04f), 0f, 35f), p.outline, band);
            c.Ink(Shape.Intersect(hull, Shape.Circle(V(0.68f, 0f), 0.2f)), p.coral);
        }

        static void CrabBall(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.22f), p.coral, Medium);
            c.Ink(Shape.Ellipse(V(-0.06f, 0.1f), new Vector2(0.08f, 0.04f)), A(Color.white, 0.7f));
            c.Part(Shape.Circle(V(0.08f, 0.04f), 0.05f), p.pearl, Small);
            c.Ink(Shape.Circle(V(0.09f, 0.04f), 0.022f), p.outline);
        }

        static void Crab(ArtCanvas c, ArtPalette p)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = 0.08f + i * 0.06f;
                c.Part(Shape.Polyline(0.018f, V(x, 0.12f), V(x + 0.1f, 0.07f), V(x + 0.13f, 0f)), p.coral, Flat(0.012f));
                c.Part(Shape.Polyline(0.018f, V(-x, 0.12f), V(-x - 0.1f, 0.07f), V(-x - 0.13f, 0f)), p.coral, Flat(0.012f));
            }
            c.Part(Shape.Circle(V(-0.02f, 0.36f), 0.11f), Gray(0.22f), Medium);
            c.Part(Shape.Segment(V(0.04f, 0.45f), V(0.09f, 0.52f), 0.012f), p.brass, Flat(0.01f));
            c.Glow(V(0.1f, 0.53f), 0.07f, A(p.glowWarm, 0.95f));
            c.Part(Shape.Ellipse(V(0f, 0.16f), new Vector2(0.22f, 0.12f)), p.coral, Medium);
            c.Part(Shape.Circle(V(0.28f, 0.22f), 0.07f), p.coral, Small);
            c.Part(Shape.Circle(V(-0.28f, 0.22f), 0.06f), p.coral, Small);
            c.Part(Shape.Circle(V(0.1f, 0.27f), 0.035f), p.pearl, Small);
            c.Ink(Shape.Circle(V(0.11f, 0.27f), 0.015f), p.outline);
        }

        // ---------------- Cephanelik ve Bay Yengeç ----------------

        static void ArmoryBody(ArtCanvas c, ArtPalette p)
        {
            Sdf roof = Shape.Intersect(Shape.Circle(V(0f, 0.74f), 0.78f), Shape.Box(V(0f, 1.1f), new Vector2(1.7f, 0.72f)));
            c.Part(roof, p.shell, Big);
            for (int i = -4; i <= 4; i++) c.Ink(Shape.Segment(V(0f, 0.76f), V(i * 0.18f, 1.5f), 0.012f), A(p.shellLight, 0.85f), Shape.Inflate(roof, -0.02f));
            c.Part(Shape.Box(V(0f, 0.08f), new Vector2(1.36f, 0.16f), 0.04f), p.stone, Medium);
            c.Part(Shape.Box(V(0f, 0.45f), new Vector2(1.2f, 0.6f), 0.03f), p.wood, Big);
            c.Part(Shape.Box(V(0.18f, 0.44f), new Vector2(0.62f, 0.36f), 0.04f), p.glassDark, Small);
            c.Part(Shape.Box(V(0.18f, 0.26f), new Vector2(0.72f, 0.07f), 0.02f), p.woodLight, Small);
            c.Part(Shape.Circle(V(-0.4f, 0.47f), 0.13f), p.brass, Small);
            c.Ink(Shape.Segment(V(-0.4f, 0.38f), V(-0.4f, 0.56f), 0.015f), p.outline);
            c.Ink(Shape.Polyline(0.013f, V(-0.48f, 0.43f), V(-0.4f, 0.37f), V(-0.32f, 0.43f)), p.outline);
            c.Ink(Shape.Segment(V(-0.45f, 0.53f), V(-0.35f, 0.53f), 0.012f), p.outline);
            c.Part(Shape.Box(V(0.62f, 0.3f), new Vector2(0.2f, 0.32f), 0.06f), p.woodDark, Small);
            c.Part(Shape.Box(V(0.62f, 0.3f), new Vector2(0.22f, 0.04f)), p.brass, Flat(0.01f));
        }

        static void MisterCrab(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Segment(V(0.18f, 0.02f), V(0.3f, 0.18f), 0.03f), p.coral, Flat(0.014f));
            c.Part(Shape.Segment(V(-0.18f, 0.02f), V(-0.3f, 0.18f), 0.03f), p.coral, Flat(0.014f));
            c.Part(Shape.Circle(V(0.33f, 0.22f), 0.08f), p.coral, Small);
            c.Part(Shape.Circle(V(-0.33f, 0.22f), 0.08f), p.coral, Small);
            c.Part(Shape.Ellipse(V(0f, 0f), new Vector2(0.24f, 0.15f)), p.coral, Medium);
            c.Part(Shape.Circle(V(-0.08f, 0.15f), 0.045f), p.pearl, Small);
            c.Part(Shape.Circle(V(0.08f, 0.15f), 0.045f), p.pearl, Small);
            c.Ink(Shape.Circle(V(-0.07f, 0.15f), 0.018f), p.outline);
            c.Ink(Shape.Circle(V(0.09f, 0.15f), 0.018f), p.outline);
            c.Ink(Shape.Ring(Shape.Circle(V(0.08f, 0.15f), 0.062f), 0.013f), p.brass);
            c.Part(Shape.Box(V(0f, 0.34f), new Vector2(0.18f, 0.16f), 0.01f), Gray(0.18f), Small);
            c.Part(Shape.Box(V(0f, 0.26f), new Vector2(0.3f, 0.035f), 0.01f), Gray(0.18f), Small);
            c.Ink(Shape.Box(V(0f, 0.29f), new Vector2(0.18f, 0.03f)), p.coralLight);
            c.Ink(Shape.Polyline(0.011f, V(-0.06f, -0.02f), V(0f, -0.055f), V(0.06f, -0.02f)), p.outline);
        }

        // ---------------- Matkap, Balon Balığı, Kraken ----------------

        static void DrillHead(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.15f), p.metalDark, Medium);
            c.Part(Shape.Box(V(0.27f, 0f), new Vector2(0.34f, 0.32f), 0.05f), p.metal, Medium);
            c.Part(Shape.Box(V(0.27f, 0.12f), new Vector2(0.26f, 0.04f)), p.brass, Flat(0.01f));
            Sdf bit = Shape.Taper(V(0.44f, 0f), V(0.99f, 0f), 0.16f, 0.012f);
            c.Part(bit, p.metalLight, Medium);
            for (int i = 0; i < 5; i++)
            {
                float x = 0.48f + i * 0.1f;
                c.Ink(Shape.Segment(V(x, -0.2f), V(x + 0.1f, 0.2f), 0.014f), p.metalDark, Shape.Inflate(bit, -0.008f));
            }
            c.Ink(Shape.Ellipse(V(0.62f, 0.05f), new Vector2(0.14f, 0.02f)), A(Color.white, 0.55f), bit);
        }

        static void Swordfish(ArtCanvas c, ArtPalette p)
        {
            // Kılıç (+x), gövde, kuyruk ve yüzgeçler
            c.Part(Shape.Taper(V(0.22f, 0.02f), V(0.8f, 0.03f), 0.045f, 0.006f), p.pearl, Small);
            c.Part(Shape.Polygon(V(-0.34f, 0.02f), V(-0.58f, 0.24f), V(-0.5f, 0.02f), V(-0.58f, -0.2f)), p.metalDark, Small);
            c.Part(Shape.Polygon(V(-0.06f, 0.1f), V(0.06f, 0.27f), V(0.12f, 0.1f)), p.metalDark, Small);
            Sdf body = Shape.SmoothUnion(Shape.Ellipse(V(0f, 0f), new Vector2(0.34f, 0.13f)), Shape.Ellipse(V(0.18f, 0.01f), new Vector2(0.12f, 0.1f)), 0.05f);
            c.Part(body, p.metal, Medium);
            c.Ink(Shape.Ellipse(V(-0.02f, -0.06f), new Vector2(0.3f, 0.05f)), p.metalLight, Shape.Inflate(body, -0.01f));
            c.Ink(Shape.Polyline(0.012f, V(-0.2f, 0.02f), V(-0.05f, 0.05f), V(0.1f, 0.03f)), A(p.glowCyan, 0.8f), body);
            c.Part(Shape.Polygon(V(0f, -0.06f), V(0.1f, -0.2f), V(0.12f, -0.07f)), p.metalDark, Small);
            c.Part(Shape.Circle(V(0.2f, 0.035f), 0.035f), p.pearl, Small);
            c.Ink(Shape.Circle(V(0.21f, 0.035f), 0.017f), p.outline);
        }

        static void PufferLauncher(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.15f), p.metalDark, Medium);
            Sdf tube = Shape.Taper(V(0.05f, 0f), V(0.6f, 0f), 0.13f, 0.21f);
            c.Part(tube, p.seaweed, Medium);
            Sdf band = Shape.Intersect(Shape.Inflate(tube, -0.015f), Shape.Box(V(0.32f, 0f), new Vector2(0.08f, 0.6f)));
            c.Ink(band, p.brass);
            c.Part(Shape.Ellipse(V(0.63f, 0f), new Vector2(0.06f, 0.23f)), p.seaweedLight, Small);
            c.Ink(Shape.Ellipse(V(0.645f, 0f), new Vector2(0.03f, 0.15f)), p.outline);
            c.Ink(Shape.Ellipse(V(0.3f, 0.1f), new Vector2(0.18f, 0.025f)), A(Color.white, 0.45f), tube);
        }

        static void Puffer(ArtCanvas c, ArtPalette p)
        {
            // Dikenler (gövdenin arkasında), kuyruk, yuvarlak gövde
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + 15f;
                Vector2 d = Shape.Rotate(Vector2.right, a);
                c.Part(Shape.Taper(V(d.x * 0.18f, d.y * 0.18f), V(d.x * 0.34f, d.y * 0.34f), 0.035f, 0.006f), p.pearl, Flat(0.012f));
            }
            c.Part(Shape.Polygon(V(-0.2f, 0f), V(-0.4f, 0.13f), V(-0.36f, 0f), V(-0.4f, -0.13f)), p.coral, Small);
            Sdf body = Shape.Circle(V(0f, 0f), 0.24f);
            c.Part(body, p.brass, Medium);
            c.Ink(Shape.Ellipse(V(0f, -0.12f), new Vector2(0.2f, 0.1f)), p.pearl, Shape.Inflate(body, -0.012f));
            for (int i = 0; i < 4; i++) c.Ink(Shape.Circle(V(-0.1f + i * 0.07f, 0.1f - (i % 2) * 0.04f), 0.022f), p.brassDark, body);
            c.Ink(Shape.Polyline(0.02f, Shape.Spiral(V(-0.04f, 0.04f), 0.02f, 0.1f, 1.1f, 20, 30f)), A(Color.white, 0.3f), body);
            c.Part(Shape.Circle(V(0.12f, 0.06f), 0.06f), p.pearl, Small);
            c.Ink(Shape.Circle(V(0.135f, 0.06f), 0.028f), p.outline);
            c.Ink(Shape.Circle(V(0.125f, 0.075f), 0.01f), Color.white);
            c.Ink(Shape.Ellipse(V(0.22f, -0.03f), new Vector2(0.03f, 0.02f)), p.coral, body);
        }

        static void Spike(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Taper(V(-0.14f, 0f), V(0.17f, 0f), 0.04f, 0.006f), p.pearl, Small);
            c.Ink(Shape.Segment(V(-0.1f, 0.01f), V(0.08f, 0.005f), 0.008f), A(Color.white, 0.6f));
        }

        static void Conch(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.15f), p.metalDark, Medium);
            Sdf horn = Shape.SmoothUnion(Shape.Taper(V(0.08f, 0f), V(0.62f, 0f), 0.07f, 0.22f), Shape.Circle(V(0.16f, 0.02f), 0.13f), 0.06f);
            c.Part(horn, p.shellLight, Medium);
            c.Ink(Shape.Polyline(0.016f, Shape.Spiral(V(0.16f, 0.02f), 0.015f, 0.11f, 1.6f, 28, 90f)), p.shell, horn);
            for (int i = 0; i < 3; i++) c.Ink(Shape.Segment(V(0.32f + i * 0.1f, -0.2f), V(0.36f + i * 0.1f, 0.2f), 0.012f), A(p.shell, 0.8f), Shape.Inflate(horn, -0.01f));
            c.Part(Shape.Ellipse(V(0.65f, 0f), new Vector2(0.07f, 0.25f)), p.coralLight, Small);
            c.Ink(Shape.Ellipse(V(0.67f, 0f), new Vector2(0.035f, 0.16f)), p.coral);
        }

        static void Tentacle(ArtCanvas c, ArtPalette p)
        {
            // Pivot dipte; dokunaç +x yönüne (düşmana) kıvrılır
            Vector2[] spine = { V(-0.1f, -0.05f), V(0.02f, 0.55f), V(-0.12f, 1.1f), V(0.05f, 1.65f), V(0.3f, 2.1f), V(0.38f, 2.42f), V(0.22f, 2.56f), V(0.12f, 2.45f) };
            float[] radius = { 0.36f, 0.3f, 0.25f, 0.2f, 0.14f, 0.09f, 0.055f, 0.03f };
            Sdf body = null;
            for (int i = 0; i < spine.Length - 1; i++)
            {
                Sdf seg = Shape.Taper(spine[i], spine[i + 1], radius[i], radius[i + 1]);
                body = body == null ? seg : Shape.SmoothUnion(body, seg, 0.06f);
            }
            c.Part(body, p.shell, Big);
            // Alt yüz (vantuzlu taraf) açık renk
            Sdf belly = Shape.Intersect(Shape.Inflate(body, -0.02f), Shape.Union(Shape.Box(V(0.32f, 0.9f), new Vector2(0.4f, 2.2f)), Shape.Circle(V(0.45f, 2.05f), 0.25f)));
            c.Ink(belly, p.coralLight);
            for (int i = 0; i < spine.Length - 2; i++)
            {
                Vector2 a = spine[i];
                Vector2 b = spine[i + 1];
                for (int k = 0; k < 2; k++)
                {
                    Vector2 m = Vector2.Lerp(a, b, 0.3f + k * 0.4f);
                    float r = Mathf.Lerp(radius[i], radius[i + 1], 0.3f + k * 0.4f);
                    Vector2 n = new Vector2(b.y - a.y, -(b.x - a.x)).normalized;
                    Vector2 s = m + n * r * 0.55f;
                    c.Part(Shape.Circle(s, r * 0.28f), p.pearl, Flat(0.012f));
                    c.Ink(Shape.Circle(s, r * 0.12f), p.coral);
                }
            }
            c.Ink(Shape.Polyline(0.018f, V(-0.18f, 0.2f), V(-0.12f, 0.7f), V(-0.22f, 1.15f), V(-0.08f, 1.6f)), A(p.shellLight, 0.85f), body);
        }

        static void Vortex(ArtCanvas c, ArtPalette p)
        {
            // Van Gogh esintili sarmal girdap; oyunda dönerek ve basıklaşarak gösterilir
            c.Glow(V(0f, 0f), 1.0f, A(p.shell, 0.35f));
            for (int k = 0; k < 3; k++)
            {
                float a = k * 120f;
                c.Ink(Shape.Polyline(0.05f - k * 0.008f, Shape.Spiral(V(0f, 0f), 0.08f, 0.95f, 1.15f, 40, a)), A(p.shellLight, 0.75f));
                c.Ink(Shape.Polyline(0.02f, Shape.Spiral(V(0f, 0f), 0.06f, 0.8f, 1.15f, 40, a + 25f)), A(p.glowCyan, 0.6f));
            }
            c.Glow(V(0f, 0f), 0.3f, A(p.glowCyan, 0.5f));
        }

        // ---------------- Balıklar, denizanası, şimşek ----------------

        static void Fish(ArtCanvas c, ArtPalette p)
        {
            // Beyaz çizilir; oyunda sürü rengine boyanır
            c.Part(Shape.Polygon(V(-0.16f, 0f), V(-0.31f, 0.11f), V(-0.27f, 0f), V(-0.31f, -0.11f)), Gray(0.82f), Small);
            c.Part(Shape.Polygon(V(-0.04f, 0.07f), V(0.04f, 0.13f), V(0.08f, 0.06f)), Gray(0.82f), Small);
            Sdf body = Shape.Ellipse(V(0f, 0f), new Vector2(0.2f, 0.09f));
            c.Part(body, White, Small);
            c.Ink(Shape.Ellipse(V(-0.01f, -0.04f), new Vector2(0.17f, 0.035f)), Gray(0.9f), body);
            c.Ink(Shape.Segment(V(-0.06f, -0.08f), V(-0.02f, 0.08f), 0.014f), Gray(0.72f), body);
            c.Part(Shape.Circle(V(0.11f, 0.02f), 0.026f), p.pearl, Flat(0.008f));
            c.Ink(Shape.Circle(V(0.115f, 0.02f), 0.012f), p.outline);
        }

        static void Jelly(ArtCanvas c, ArtPalette p, bool sideways, float s)
        {
            // Dik çizimde çan yukarıda; yana çizimde (mermi) çan +x yönüne bakar, dokunaçlar arkada kalır
            Vector2 J(float x, float y) => sideways ? V(y * s, -x * s) : V(x * s, y * s);
            for (int i = 0; i < 5; i++)
            {
                float x0 = -0.2f + i * 0.1f;
                var pts = new Vector2[7];
                for (int k = 0; k < pts.Length; k++)
                {
                    float y = -0.1f - k * 0.11f;
                    pts[k] = J(x0 + Mathf.Sin(k * 1.3f + i) * 0.045f, y);
                }
                c.Part(Shape.Polyline(0.018f * s, pts), i % 2 == 0 ? p.shellLight : p.coralLight, Flat(0.01f));
            }
            for (int i = 0; i < 2; i++)
            {
                float x0 = -0.06f + i * 0.12f;
                c.Part(Shape.Taper(J(x0, -0.08f), J(x0 + 0.02f, -0.48f), 0.04f * s, 0.012f * s), p.nacre, Flat(0.01f));
            }
            Sdf bell = Shape.Intersect(Shape.SmoothUnion(Shape.Circle(J(0f, 0.02f), 0.3f * s), Shape.Circle(J(0f, 0.12f), 0.24f * s), 0.06f * s),
                sideways ? Shape.Box(J(0f, 0.24f), new Vector2(0.64f * s, 0.8f * s)) : Shape.Box(J(0f, 0.24f), new Vector2(0.8f * s, 0.64f * s)));
            c.Glow(J(0f, 0.06f), 0.42f * s, A(p.glowCyan, 0.45f));
            c.Part(bell, p.coralLight, Medium);
            c.Ink(Shape.Circle(J(0f, 0.08f), 0.17f * s), A(p.coral, 0.55f), bell);
            c.Glow(J(-0.06f, 0.12f), 0.12f * s, A(Color.white, 0.6f));
            for (int i = -2; i <= 2; i++) c.Part(Shape.Circle(J(i * 0.1f, -0.085f), 0.04f * s), p.shellLight, Flat(0.01f));
            for (int i = 0; i < 4; i++) c.Ink(Shape.Circle(J(-0.12f + i * 0.08f, 0.16f + (i % 2) * 0.05f), 0.022f * s), A(p.nacre, 0.9f), bell);
            c.Ink(Shape.Polyline(0.012f * s, Shape.Spiral(J(0.02f, 0.1f), 0.01f * s, 0.12f * s, 1.1f, 20, 40f)), A(Color.white, 0.35f), bell);
        }

        static void JellyJar(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.15f), p.metalDark, Medium);
            Sdf jar = Shape.Box(V(0.38f, 0f), new Vector2(0.56f, 0.36f), 0.14f);
            c.Part(jar, p.glassDark, Medium);
            c.Glow(V(0.4f, 0f), 0.22f, A(p.glowCyan, 0.7f));
            c.Ink(Shape.Intersect(Shape.Circle(V(0.44f, 0f), 0.1f), Shape.Box(V(0.5f, 0f), new Vector2(0.14f, 0.3f))), p.coralLight, jar);
            for (int i = -1; i <= 1; i++) c.Ink(Shape.Polyline(0.012f, V(0.43f, i * 0.05f), V(0.36f, i * 0.06f + 0.015f), V(0.28f, i * 0.05f)), p.shellLight, jar);
            c.Ink(Shape.Ellipse(V(0.36f, 0.11f), new Vector2(0.2f, 0.025f)), A(Color.white, 0.5f), jar);
            c.Part(Shape.Box(V(0.12f, 0f), new Vector2(0.06f, 0.4f), 0.02f), p.brass, Small);
            c.Part(Shape.Box(V(0.66f, 0f), new Vector2(0.06f, 0.4f), 0.02f), p.brass, Small);
        }

        static void Lightning(ArtCanvas c, ArtPalette p)
        {
            c.Glow(V(0f, 0f), 0.55f, A(p.glowCyan, 0.25f));
            var rng = new System.Random(7);
            for (int k = 0; k < 5; k++)
            {
                float a = k * 72f + 15f;
                var pts = new Vector2[6];
                for (int i = 0; i < pts.Length; i++)
                {
                    float r = 0.1f + i * 0.09f;
                    float wobble = (float)(rng.NextDouble() - 0.5) * 0.18f;
                    Vector2 d = Shape.Rotate(Vector2.right, a + wobble * 120f);
                    pts[i] = V(d.x * r, d.y * r);
                }
                c.Ink(Shape.Polyline(0.03f, pts), A(p.glowCyan, 0.8f));
                c.Ink(Shape.Polyline(0.012f, pts), Color.white);
            }
        }

        // ---------------- Kaptan armaları ve arayüz simgeleri ----------------

        static void EmblemBase(ArtCanvas c, ArtPalette p, Color ring)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.56f), p.glassDark, Big);
            c.Ink(Shape.Ring(Shape.Circle(V(0f, 0f), 0.49f), 0.06f), ring);
            c.Ink(Shape.Polyline(0.012f, Shape.Spiral(V(-0.22f, 0.26f), 0.02f, 0.12f, 1.1f, 20, 10f)), A(Color.white, 0.18f), Shape.Circle(V(0f, 0f), 0.46f));
        }

        static void EmblemNur(ArtCanvas c, ArtPalette p)
        {
            EmblemBase(c, p, new Color(0.35f, 0.85f, 0.8f, 1f));
            c.Part(Shape.Intersect(Shape.Circle(V(0f, -0.02f), 0.32f), Shape.Box(V(0f, -0.2f), new Vector2(0.8f, 0.36f))), p.shell, Medium);
            for (int i = -2; i <= 2; i++) c.Ink(Shape.Segment(V(0f, -0.04f), V(i * 0.1f, -0.33f), 0.012f), p.shellLight, Shape.Circle(V(0f, -0.02f), 0.31f));
            c.Glow(V(0f, 0.08f), 0.24f, A(p.glowWarm, 0.7f));
            c.Part(Shape.Circle(V(0f, 0.08f), 0.13f), p.pearl, new Style(0.02f, 0.03f, 0.03f, 0.9f));
            c.Ink(Shape.Circle(V(-0.04f, 0.12f), 0.035f), Color.white);
        }

        static void EmblemTayfun(ArtCanvas c, ArtPalette p)
        {
            EmblemBase(c, p, new Color(0.95f, 0.45f, 0.4f, 1f));
            c.Glow(V(0f, 0.02f), 0.3f, A(p.glowCyan, 0.5f));
            c.Part(Shape.Taper(V(-0.28f, -0.28f), V(0.3f, 0.3f), 0.07f, 0.03f), p.metalLight, Medium);
            c.Part(Shape.Taper(V(0.28f, -0.28f), V(-0.3f, 0.3f), 0.07f, 0.03f), p.metalLight, Medium);
            c.Part(Shape.Circle(V(0.31f, 0.31f), 0.05f), p.coral, Small);
            c.Part(Shape.Circle(V(-0.31f, 0.31f), 0.05f), p.coral, Small);
            c.Part(Shape.Circle(V(0f, 0f), 0.09f), p.brass, Small);
        }

        static void EmblemDeniz(ArtCanvas c, ArtPalette p)
        {
            EmblemBase(c, p, new Color(0.55f, 0.6f, 1f, 1f));
            Sdf shield = Shape.SmoothUnion(Shape.Circle(V(0f, 0.06f), 0.27f), Shape.Polygon(V(-0.25f, 0.02f), V(0.25f, 0.02f), V(0f, -0.33f)), 0.06f);
            c.Part(shield, p.shellLight, Medium);
            for (int i = -3; i <= 3; i++) c.Ink(Shape.Segment(V(0f, -0.26f), V(i * 0.08f, 0.3f), 0.013f), p.shell, Shape.Inflate(shield, -0.02f));
            c.Ink(Shape.Ring(Shape.Circle(V(0f, 0f), 0.4f), 0.02f), A(p.glowCyan, 0.6f));
            for (int i = 0; i < 3; i++) c.Part(Shape.Circle(V(0.3f - i * 0.05f, 0.25f + i * 0.08f), 0.035f - i * 0.006f), A(p.glowCyan, 0.9f), Flat(0.01f));
        }

        static void Coin(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.28f), p.brass, Medium);
            c.Ink(Shape.Ring(Shape.Circle(V(0f, 0f), 0.21f), 0.025f), p.brassDark);
            c.Part(Shape.Circle(V(0f, 0f), 0.09f), p.pearl, Small);
            c.Ink(Shape.Ellipse(V(-0.1f, 0.13f), new Vector2(0.08f, 0.03f)), A(Color.white, 0.7f));
        }

        static void Padlock(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Ring(Shape.Ellipse(V(0f, 0.08f), new Vector2(0.15f, 0.18f)), 0.06f), p.metal, Small);
            c.Part(Shape.Box(V(0f, -0.12f), new Vector2(0.44f, 0.34f), 0.06f), p.brass, Medium);
            c.Ink(Shape.Circle(V(0f, -0.09f), 0.045f), p.outline);
            c.Ink(Shape.Segment(V(0f, -0.1f), V(0f, -0.2f), 0.02f), p.outline);
        }

        static void Tick(ArtCanvas c, ArtPalette p)
        {
            c.Part(Shape.Circle(V(0f, 0f), 0.24f), p.seaweed, Small);
            c.Ink(Shape.Polyline(0.04f, V(-0.11f, 0f), V(-0.03f, -0.09f), V(0.12f, 0.09f)), Color.white);
        }

        static Color Mul(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a);

        static ArtCanvas New(ArtPalette p, Rect area) => new ArtCanvas(area, Ppu)
        {
            OutlineColor = p.outline,
            ShadowTint = p.shadowTint,
            RimColor = p.rim
        };

        static void Save(ArtPalette p, string name, Rect area, Vector2 pivot, System.Action<ArtCanvas> draw)
        {
            ArtCanvas canvas = New(p, area);
            O = Vector2.zero;
            draw(canvas);
            canvas.SaveSprite(Root + name + ".png", pivot);
        }

        public static ArtPalette LoadPalette()
        {
            var palette = AssetDatabase.LoadAssetAtPath<ArtPalette>(PalettePath);
            if (palette != null) return palette;
            if (!AssetDatabase.IsValidFolder("Assets/Data/Art")) AssetDatabase.CreateFolder("Assets/Data", "Art");
            palette = ScriptableObject.CreateInstance<ArtPalette>();
            AssetDatabase.CreateAsset(palette, PalettePath);
            AssetDatabase.SaveAssets();
            return palette;
        }
    }
}
