using CannonDeepSea.EnvironmentSystem;
using UnityEngine;

namespace CannonDeepSea.EditorTools.Maps
{
    /// <summary>
    /// 10 deniz biyomunun başlangıç ayarları. Bir kez varlık olarak üretilir;
    /// sonra tüm ayarlar Inspector'dan değiştirilebilir.
    /// </summary>
    internal sealed class BiomePreset
    {
        public string Slug;
        public string Name;
        public string Description;
        public string Intro;
        public Color Surface, Middle, Deep, Accent;
        public AccentPattern Pattern;
        public Color Outline, Rim, Shadow;
        public Color WaterTop, WaterMid, WaterBottom, Rays, Caustic;
        public float RayStrength = 0.16f, CausticStrength = 0.22f, SwirlStrength = 0.25f;
        public float CurrentMax, CurrentInterval;
    }

    internal static class BiomePresets
    {
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        public static readonly BiomePreset[] All =
        {
            new BiomePreset
            {
                Slug = "SigLagun", Name = "Sığ Lagün",
                Description = "Güneşin dibe kadar ulaştığı ılık, berrak sular.",
                Intro = "Her şey burada, sığ sularda başladı.",
                Surface = C(0.98f, 0.88f, 0.56f), Middle = C(0.93f, 0.72f, 0.43f), Deep = C(0.72f, 0.52f, 0.44f),
                Accent = C(0.56f, 0.80f, 0.74f), Pattern = AccentPattern.Spots,
                Outline = C(0.22f, 0.20f, 0.36f), Rim = C(1f, 0.98f, 0.86f), Shadow = C(0.78f, 0.72f, 0.92f),
                WaterTop = C(0.47f, 0.86f, 0.90f), WaterMid = C(0.22f, 0.64f, 0.80f), WaterBottom = C(0.11f, 0.37f, 0.62f),
                Rays = C(0.88f, 1f, 0.95f), Caustic = C(0.92f, 1f, 1f),
                CurrentMax = 2f, CurrentInterval = 9f
            },
            new BiomePreset
            {
                Slug = "MercanBahcesi", Name = "Mercan Bahçesi",
                Description = "Rengârenk mercan kuleleri; arkalarına saklanmak kolay.",
                Intro = "Mercanlar güzel ama dikkat: arkalarına saklanan çok.",
                Surface = C(1f, 0.58f, 0.58f), Middle = C(0.95f, 0.72f, 0.48f), Deep = C(0.62f, 0.42f, 0.58f),
                Accent = C(1f, 0.80f, 0.32f), Pattern = AccentPattern.Spots,
                Outline = C(0.32f, 0.12f, 0.26f), Rim = C(1f, 0.92f, 0.86f), Shadow = C(0.82f, 0.66f, 0.88f),
                WaterTop = C(0.38f, 0.88f, 0.85f), WaterMid = C(0.16f, 0.66f, 0.76f), WaterBottom = C(0.08f, 0.40f, 0.58f),
                Rays = C(0.95f, 1f, 0.92f), Caustic = C(1f, 0.98f, 0.95f),
                CurrentMax = 2.5f, CurrentInterval = 8f
            },
            new BiomePreset
            {
                Slug = "YosunOrmani", Name = "Yosun Ormanı",
                Description = "Uzun yosunlar ve ince kaya sütunları; akıntı burada sert eser.",
                Intro = "Uzun yosunlar akıntıyı yutuyor, atışların sapabilir.",
                Surface = C(0.50f, 0.78f, 0.38f), Middle = C(0.40f, 0.56f, 0.32f), Deep = C(0.28f, 0.36f, 0.30f),
                Accent = C(0.72f, 0.86f, 0.34f), Pattern = AccentPattern.Spots,
                Outline = C(0.10f, 0.18f, 0.13f), Rim = C(0.88f, 1f, 0.72f), Shadow = C(0.68f, 0.78f, 0.80f),
                WaterTop = C(0.42f, 0.76f, 0.58f), WaterMid = C(0.20f, 0.52f, 0.46f), WaterBottom = C(0.08f, 0.27f, 0.27f),
                Rays = C(0.90f, 1f, 0.80f), Caustic = C(0.92f, 1f, 0.85f),
                CurrentMax = 3f, CurrentInterval = 8f
            },
            new BiomePreset
            {
                Slug = "BatikLiman", Name = "Batık Liman",
                Description = "Eski iskeleler ve dibe oturmuş bir gemi gövdesi.",
                Intro = "Eski ortağının batık gemisi. Hatıralar ve torpidolar.",
                Surface = C(0.78f, 0.64f, 0.48f), Middle = C(0.56f, 0.44f, 0.36f), Deep = C(0.36f, 0.31f, 0.31f),
                Accent = C(0.80f, 0.44f, 0.26f), Pattern = AccentPattern.Spots,
                Outline = C(0.16f, 0.12f, 0.12f), Rim = C(1f, 0.92f, 0.76f), Shadow = C(0.74f, 0.70f, 0.82f),
                WaterTop = C(0.47f, 0.66f, 0.70f), WaterMid = C(0.26f, 0.43f, 0.52f), WaterBottom = C(0.12f, 0.21f, 0.30f),
                Rays = C(0.90f, 0.95f, 0.85f), Caustic = C(0.90f, 0.95f, 0.90f),
                RayStrength = 0.12f, CausticStrength = 0.25f,
                CurrentMax = 2f, CurrentInterval = 10f
            },
            new BiomePreset
            {
                Slug = "VolkanHendegi", Name = "Volkan Hendeği",
                Description = "Kara bazalt, derin bir hendek ve dipte kızıl bir volkan.",
                Intro = "Burada su bile kaynıyor.",
                Surface = C(0.40f, 0.34f, 0.40f), Middle = C(0.27f, 0.23f, 0.29f), Deep = C(0.17f, 0.14f, 0.19f),
                Accent = C(1f, 0.48f, 0.16f), Pattern = AccentPattern.Veins,
                Outline = C(0.06f, 0.03f, 0.06f), Rim = C(1f, 0.62f, 0.36f), Shadow = C(0.70f, 0.56f, 0.70f),
                WaterTop = C(0.36f, 0.30f, 0.42f), WaterMid = C(0.26f, 0.16f, 0.26f), WaterBottom = C(0.34f, 0.09f, 0.07f),
                Rays = C(1f, 0.72f, 0.52f), Caustic = C(1f, 0.80f, 0.60f),
                RayStrength = 0.12f, CausticStrength = 0.2f,
                CurrentMax = 3.5f, CurrentInterval = 6f
            },
            new BiomePreset
            {
                Slug = "BuzulDenizi", Name = "Buzul Denizi",
                Description = "Buz tavan, buz taban; ortada yüzen bir buz kütlesi.",
                Intro = "Buz tavan, buz zemin. Soğuk savaş.",
                Surface = C(0.93f, 0.97f, 1f), Middle = C(0.72f, 0.86f, 0.96f), Deep = C(0.47f, 0.62f, 0.82f),
                Accent = C(0.58f, 0.82f, 0.96f), Pattern = AccentPattern.Veins,
                Outline = C(0.16f, 0.26f, 0.46f), Rim = C(1f, 1f, 1f), Shadow = C(0.74f, 0.80f, 0.96f),
                WaterTop = C(0.72f, 0.91f, 0.98f), WaterMid = C(0.42f, 0.66f, 0.86f), WaterBottom = C(0.16f, 0.31f, 0.56f),
                Rays = C(1f, 1f, 1f), Caustic = C(1f, 1f, 1f),
                CurrentMax = 2.5f, CurrentInterval = 7f
            },
            new BiomePreset
            {
                Slug = "KristalMagaralar", Name = "Kristal Mağaralar",
                Description = "Tavanlı bir mağara; tabandan ve tavandan kristal sivriler uzanır.",
                Intro = "Kristallerin parıltısı gözünü almasın.",
                Surface = C(0.78f, 0.64f, 0.96f), Middle = C(0.52f, 0.42f, 0.72f), Deep = C(0.29f, 0.23f, 0.44f),
                Accent = C(0.56f, 0.96f, 0.96f), Pattern = AccentPattern.Veins,
                Outline = C(0.13f, 0.08f, 0.26f), Rim = C(0.92f, 0.88f, 1f), Shadow = C(0.72f, 0.66f, 0.90f),
                WaterTop = C(0.37f, 0.32f, 0.62f), WaterMid = C(0.21f, 0.19f, 0.44f), WaterBottom = C(0.08f, 0.06f, 0.21f),
                Rays = C(0.85f, 0.80f, 1f), Caustic = C(0.70f, 1f, 1f),
                RayStrength = 0.1f, CausticStrength = 0.2f,
                CurrentMax = 3f, CurrentInterval = 7f
            },
            new BiomePreset
            {
                Slug = "IsiltiliUcurum", Name = "Işıltılı Uçurum",
                Description = "Karanlığın içinde asılı adalar; aşağısı ışıl ışıl ama dipsiz.",
                Intro = "Adalar suda asılı. Aşağısı dipsiz.",
                Surface = C(0.27f, 0.38f, 0.54f), Middle = C(0.16f, 0.23f, 0.37f), Deep = C(0.08f, 0.12f, 0.23f),
                Accent = C(0.32f, 1f, 0.82f), Pattern = AccentPattern.Veins,
                Outline = C(0.02f, 0.04f, 0.10f), Rim = C(0.48f, 1f, 0.86f), Shadow = C(0.60f, 0.66f, 0.86f),
                WaterTop = C(0.11f, 0.21f, 0.36f), WaterMid = C(0.05f, 0.11f, 0.23f), WaterBottom = C(0.02f, 0.03f, 0.09f),
                Rays = C(0.34f, 0.92f, 0.82f), Caustic = C(0.40f, 1f, 0.86f),
                RayStrength = 0.08f, CausticStrength = 0.25f, SwirlStrength = 0.3f,
                CurrentMax = 4f, CurrentInterval = 6f
            },
            new BiomePreset
            {
                Slug = "KayaKemerleri", Name = "Kaya Kemerleri",
                Description = "Fırtınalı suların altında iki yakayı bağlayan dev bir kaya kemeri.",
                Intro = "Fırtına yukarıda, kemerler aşağıda.",
                Surface = C(0.72f, 0.70f, 0.64f), Middle = C(0.53f, 0.51f, 0.49f), Deep = C(0.36f, 0.35f, 0.37f),
                Accent = C(0.88f, 0.58f, 0.47f), Pattern = AccentPattern.Spots,
                Outline = C(0.12f, 0.12f, 0.17f), Rim = C(0.96f, 0.96f, 0.92f), Shadow = C(0.72f, 0.72f, 0.86f),
                WaterTop = C(0.42f, 0.62f, 0.76f), WaterMid = C(0.23f, 0.41f, 0.58f), WaterBottom = C(0.10f, 0.20f, 0.36f),
                Rays = C(0.90f, 0.95f, 1f), Caustic = C(0.95f, 1f, 1f),
                CurrentMax = 4.5f, CurrentInterval = 5f
            },
            new BiomePreset
            {
                Slug = "KrakenCukuru", Name = "Kraken Çukuru",
                Description = "İnci resifinin saklandığı dev çukur; dokunaç biçimli sırtlar.",
                Intro = "İnci resifi burada. Ve onu bekleyen biri daha.",
                Surface = C(0.48f, 0.27f, 0.43f), Middle = C(0.33f, 0.19f, 0.31f), Deep = C(0.19f, 0.10f, 0.19f),
                Accent = C(0.90f, 0.28f, 0.48f), Pattern = AccentPattern.Veins,
                Outline = C(0.06f, 0.02f, 0.07f), Rim = C(1f, 0.54f, 0.72f), Shadow = C(0.70f, 0.58f, 0.80f),
                WaterTop = C(0.21f, 0.13f, 0.31f), WaterMid = C(0.12f, 0.06f, 0.21f), WaterBottom = C(0.04f, 0.02f, 0.08f),
                Rays = C(0.86f, 0.44f, 0.74f), Caustic = C(1f, 0.60f, 0.82f),
                RayStrength = 0.1f, CausticStrength = 0.22f, SwirlStrength = 0.32f,
                CurrentMax = 5f, CurrentInterval = 5f
            }
        };
    }
}
