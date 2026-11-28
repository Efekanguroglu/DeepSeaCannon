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
        public float RayStrength = 0.16f, CausticStrength = 0.22f, SwirlStrength = 0.06f, KelpDensity = 0.45f;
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
                Surface = C(0.86f, 0.78f, 0.6f), Middle = C(0.7f, 0.6f, 0.47f), Deep = C(0.47f, 0.4f, 0.36f),
                Accent = C(0.58f, 0.58f, 0.55f), Pattern = AccentPattern.Spots,
                Outline = C(0.16f, 0.18f, 0.22f), Rim = C(0.92f, 0.98f, 0.94f), Shadow = C(0.64f, 0.7f, 0.82f),
                WaterTop = C(0.36f, 0.7f, 0.76f), WaterMid = C(0.16f, 0.45f, 0.58f), WaterBottom = C(0.05f, 0.2f, 0.32f),
                Rays = C(0.8f, 0.98f, 0.95f), Caustic = C(0.88f, 1f, 0.98f),
                CurrentMax = 2f, CurrentInterval = 9f
            },
            new BiomePreset
            {
                Slug = "MercanBahcesi", Name = "Mercan Bahçesi",
                Description = "Rengârenk mercan kuleleri; arkalarına saklanmak kolay.",
                Intro = "Mercanlar güzel ama dikkat: arkalarına saklanan çok.",
                Surface = C(0.86f, 0.64f, 0.56f), Middle = C(0.7f, 0.55f, 0.48f), Deep = C(0.44f, 0.34f, 0.4f),
                Accent = C(0.9f, 0.66f, 0.44f), Pattern = AccentPattern.Spots,
                Outline = C(0.22f, 0.14f, 0.2f), Rim = C(0.98f, 0.92f, 0.88f), Shadow = C(0.7f, 0.62f, 0.8f),
                WaterTop = C(0.3f, 0.72f, 0.74f), WaterMid = C(0.12f, 0.46f, 0.56f), WaterBottom = C(0.04f, 0.2f, 0.32f),
                Rays = C(0.9f, 1f, 0.92f), Caustic = C(1f, 0.97f, 0.94f),
                CurrentMax = 2.5f, CurrentInterval = 8f
            },
            new BiomePreset
            {
                Slug = "YosunOrmani", Name = "Yosun Ormanı",
                Description = "Uzun yosunlar ve ince kaya sütunları; akıntı burada sert eser.",
                Intro = "Uzun yosunlar akıntıyı yutuyor, atışların sapabilir.",
                Surface = C(0.46f, 0.58f, 0.36f), Middle = C(0.36f, 0.42f, 0.32f), Deep = C(0.22f, 0.26f, 0.24f),
                Accent = C(0.56f, 0.62f, 0.42f), Pattern = AccentPattern.Spots,
                Outline = C(0.08f, 0.14f, 0.11f), Rim = C(0.84f, 0.96f, 0.74f), Shadow = C(0.62f, 0.72f, 0.76f),
                WaterTop = C(0.32f, 0.58f, 0.48f), WaterMid = C(0.14f, 0.38f, 0.36f), WaterBottom = C(0.04f, 0.17f, 0.18f),
                Rays = C(0.86f, 1f, 0.8f), Caustic = C(0.9f, 1f, 0.84f),
                CurrentMax = 3f, CurrentInterval = 8f
            },
            new BiomePreset
            {
                Slug = "BatikLiman", Name = "Batık Liman",
                Description = "Eski iskeleler ve dibe oturmuş bir gemi gövdesi.",
                Intro = "Eski ortağının batık gemisi. Hatıralar ve torpidolar.",
                Surface = C(0.68f, 0.6f, 0.48f), Middle = C(0.48f, 0.41f, 0.35f), Deep = C(0.3f, 0.27f, 0.27f),
                Accent = C(0.62f, 0.42f, 0.3f), Pattern = AccentPattern.Spots,
                Outline = C(0.13f, 0.11f, 0.11f), Rim = C(0.96f, 0.9f, 0.78f), Shadow = C(0.66f, 0.66f, 0.78f),
                WaterTop = C(0.38f, 0.54f, 0.58f), WaterMid = C(0.19f, 0.33f, 0.4f), WaterBottom = C(0.07f, 0.14f, 0.2f),
                Rays = C(0.88f, 0.94f, 0.85f), Caustic = C(0.9f, 0.95f, 0.9f),
                RayStrength = 0.12f, CausticStrength = 0.25f,
                CurrentMax = 2f, CurrentInterval = 10f
            },
            new BiomePreset
            {
                Slug = "VolkanHendegi", Name = "Volkan Hendeği",
                Description = "Kara bazalt, derin bir hendek ve dipte kızıl bir volkan.",
                Intro = "Burada su bile kaynıyor.",
                Surface = C(0.34f, 0.31f, 0.34f), Middle = C(0.22f, 0.2f, 0.23f), Deep = C(0.13f, 0.11f, 0.14f),
                Accent = C(1f, 0.46f, 0.16f), Pattern = AccentPattern.Veins,
                Outline = C(0.05f, 0.03f, 0.05f), Rim = C(1f, 0.62f, 0.38f), Shadow = C(0.66f, 0.54f, 0.66f),
                WaterTop = C(0.3f, 0.28f, 0.36f), WaterMid = C(0.18f, 0.13f, 0.2f), WaterBottom = C(0.2f, 0.07f, 0.06f),
                Rays = C(1f, 0.72f, 0.52f), Caustic = C(1f, 0.78f, 0.6f),
                RayStrength = 0.12f, CausticStrength = 0.2f,
                CurrentMax = 3.5f, CurrentInterval = 6f
            },
            new BiomePreset
            {
                Slug = "BuzulDenizi", Name = "Buzul Denizi",
                Description = "Buz tavan, buz taban; ortada yüzen bir buz kütlesi.",
                Intro = "Buz tavan, buz zemin. Soğuk savaş.",
                Surface = C(0.86f, 0.92f, 0.96f), Middle = C(0.64f, 0.76f, 0.86f), Deep = C(0.4f, 0.52f, 0.68f),
                Accent = C(0.56f, 0.78f, 0.92f), Pattern = AccentPattern.Veins,
                Outline = C(0.14f, 0.22f, 0.38f), Rim = C(1f, 1f, 1f), Shadow = C(0.7f, 0.76f, 0.92f),
                WaterTop = C(0.56f, 0.78f, 0.86f), WaterMid = C(0.3f, 0.52f, 0.68f), WaterBottom = C(0.1f, 0.22f, 0.4f),
                Rays = C(1f, 1f, 1f), Caustic = C(1f, 1f, 1f),
                CurrentMax = 2.5f, CurrentInterval = 7f
            },
            new BiomePreset
            {
                Slug = "KristalMagaralar", Name = "Kristal Mağaralar",
                Description = "Tavanlı bir mağara; tabandan ve tavandan kristal sivriler uzanır.",
                Intro = "Kristallerin parıltısı gözünü almasın.",
                Surface = C(0.62f, 0.54f, 0.78f), Middle = C(0.4f, 0.34f, 0.56f), Deep = C(0.22f, 0.18f, 0.34f),
                Accent = C(0.5f, 0.92f, 0.92f), Pattern = AccentPattern.Veins,
                Outline = C(0.1f, 0.07f, 0.2f), Rim = C(0.9f, 0.86f, 1f), Shadow = C(0.68f, 0.62f, 0.86f),
                WaterTop = C(0.28f, 0.25f, 0.48f), WaterMid = C(0.16f, 0.14f, 0.34f), WaterBottom = C(0.05f, 0.04f, 0.15f),
                Rays = C(0.85f, 0.8f, 1f), Caustic = C(0.7f, 1f, 1f),
                RayStrength = 0.1f, CausticStrength = 0.2f,
                CurrentMax = 3f, CurrentInterval = 7f
            },
            new BiomePreset
            {
                Slug = "IsiltiliUcurum", Name = "Işıltılı Uçurum",
                Description = "Karanlığın içinde asılı adalar; aşağısı ışıl ışıl ama dipsiz.",
                Intro = "Adalar suda asılı. Aşağısı dipsiz.",
                Surface = C(0.25f, 0.33f, 0.45f), Middle = C(0.15f, 0.21f, 0.32f), Deep = C(0.08f, 0.11f, 0.2f),
                Accent = C(0.32f, 1f, 0.82f), Pattern = AccentPattern.Veins,
                Outline = C(0.02f, 0.04f, 0.1f), Rim = C(0.48f, 1f, 0.86f), Shadow = C(0.6f, 0.66f, 0.86f),
                WaterTop = C(0.1f, 0.19f, 0.32f), WaterMid = C(0.05f, 0.1f, 0.21f), WaterBottom = C(0.02f, 0.03f, 0.08f),
                Rays = C(0.34f, 0.92f, 0.82f), Caustic = C(0.4f, 1f, 0.86f),
                RayStrength = 0.08f, CausticStrength = 0.25f,
                CurrentMax = 4f, CurrentInterval = 6f
            },
            new BiomePreset
            {
                Slug = "KayaKemerleri", Name = "Kaya Kemerleri",
                Description = "Fırtınalı suların altında iki yakayı bağlayan dev bir kaya kemeri.",
                Intro = "Fırtına yukarıda, kemerler aşağıda.",
                Surface = C(0.62f, 0.61f, 0.57f), Middle = C(0.45f, 0.44f, 0.43f), Deep = C(0.29f, 0.29f, 0.31f),
                Accent = C(0.68f, 0.54f, 0.46f), Pattern = AccentPattern.Spots,
                Outline = C(0.1f, 0.1f, 0.14f), Rim = C(0.94f, 0.95f, 0.92f), Shadow = C(0.68f, 0.7f, 0.82f),
                WaterTop = C(0.34f, 0.52f, 0.64f), WaterMid = C(0.18f, 0.34f, 0.48f), WaterBottom = C(0.07f, 0.16f, 0.28f),
                Rays = C(0.9f, 0.95f, 1f), Caustic = C(0.95f, 1f, 1f),
                CurrentMax = 4.5f, CurrentInterval = 5f
            },
            new BiomePreset
            {
                Slug = "KrakenCukuru", Name = "Kraken Çukuru",
                Description = "İnci resifinin saklandığı dev çukur; dokunaç biçimli sırtlar.",
                Intro = "İnci resifi burada. Ve onu bekleyen biri daha.",
                Surface = C(0.42f, 0.27f, 0.38f), Middle = C(0.28f, 0.18f, 0.27f), Deep = C(0.16f, 0.1f, 0.17f),
                Accent = C(0.86f, 0.28f, 0.46f), Pattern = AccentPattern.Veins,
                Outline = C(0.05f, 0.02f, 0.06f), Rim = C(1f, 0.56f, 0.72f), Shadow = C(0.66f, 0.56f, 0.78f),
                WaterTop = C(0.19f, 0.12f, 0.28f), WaterMid = C(0.1f, 0.06f, 0.19f), WaterBottom = C(0.03f, 0.02f, 0.07f),
                Rays = C(0.86f, 0.44f, 0.74f), Caustic = C(1f, 0.6f, 0.82f),
                RayStrength = 0.1f, CausticStrength = 0.22f,
                CurrentMax = 5f, CurrentInterval = 5f
            }
        };
    }
}
