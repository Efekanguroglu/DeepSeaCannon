using System.IO;
using CannonDeepSea.EnvironmentSystem;
using CannonDeepSea.Levels;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools.Maps
{
    /// <summary>
    /// 10 biyomu ve haritasını üretir: harita PNG'leri, biyom ve harita varlıkları,
    /// her biyom için zemin ve su materyalleri, sıralı harita kataloğu.
    /// Menü: Cannon DeepSea > Haritalar. Tekrar çalıştırılırsa var olan varlıkları günceller.
    /// </summary>
    public static class MapFactory
    {
        const string MapFolder = "Assets/Sprites/Terrain/Maps";
        const string BiomeFolder = "Assets/Data/Biomes";
        const string MapDataFolder = "Assets/Data/Maps";
        const string MaterialFolder = "Assets/Materials/Biomes";
        const string DetailTexturePath = "Assets/Sprites/Paint/FircaDokusu.png";
        public const string CatalogPath = "Assets/Data/MapCatalog.asset";

        [MenuItem("Cannon DeepSea/Haritalar/10 Biyom ve Haritayı Oluştur")]
        public static void CreateAll()
        {
            var terrainShader = Shader.Find("Cannon DeepSea/Anime Terrain");
            var waterShader = Shader.Find("Cannon DeepSea/Anime Water");
            if (terrainShader == null || waterShader == null)
            {
                Debug.LogError("Cannon DeepSea: anime shader'ları bulunamadı.");
                return;
            }

            foreach (string folder in new[] { MapFolder, BiomeFolder, MapDataFolder, MaterialFolder })
                EnsureFolder(folder);

            var detail = AssetDatabase.LoadAssetAtPath<Texture2D>(DetailTexturePath);
            var catalog = LoadOrCreate<MapCatalog>(CatalogPath);
            catalog.maps.Clear();

            for (int i = 0; i < BiomePresets.All.Length; i++)
            {
                BiomePreset preset = BiomePresets.All[i];
                string file = $"{i + 1:00}_{preset.Slug}";
                string mapPath = $"{MapFolder}/{file}.png";

                WriteMap(mapPath, MapLayouts.All[i], preset.Pattern);

                Material terrainMaterial = LoadOrCreateMaterial($"{MaterialFolder}/{file}_Zemin.mat", terrainShader);
                if (detail != null) terrainMaterial.SetTexture("_DetailTex", detail);
                terrainMaterial.SetColor("_SurfaceColor", preset.Surface);
                terrainMaterial.SetColor("_MiddleColor", preset.Middle);
                terrainMaterial.SetColor("_DeepColor", preset.Deep);
                terrainMaterial.SetColor("_AccentColor", preset.Accent);
                terrainMaterial.SetFloat("_AccentMode", preset.Pattern == AccentPattern.Veins ? 1f : 0f);
                terrainMaterial.SetColor("_OutlineColor", preset.Outline);
                terrainMaterial.SetColor("_RimColor", preset.Rim);
                terrainMaterial.SetColor("_ShadowColor", preset.Shadow);
                EditorUtility.SetDirty(terrainMaterial);

                Material waterMaterial = LoadOrCreateMaterial($"{MaterialFolder}/{file}_Su.mat", waterShader);
                waterMaterial.SetColor("_ColorTop", preset.WaterTop);
                waterMaterial.SetColor("_ColorMid", preset.WaterMid);
                waterMaterial.SetColor("_ColorBottom", preset.WaterBottom);
                waterMaterial.SetColor("_RayColor", preset.Rays);
                waterMaterial.SetFloat("_RayStrength", preset.RayStrength);
                waterMaterial.SetColor("_CausticColor", preset.Caustic);
                waterMaterial.SetFloat("_CausticStrength", preset.CausticStrength);
                waterMaterial.SetFloat("_CausticScale", 1.25f);
                waterMaterial.SetColor("_SwirlColor", preset.Caustic);
                Vector4 swirl1 = waterMaterial.GetVector("_Swirl1");
                Vector4 swirl2 = waterMaterial.GetVector("_Swirl2");
                swirl1.w = preset.SwirlStrength;
                swirl2.w = preset.SwirlStrength * 0.8f;
                waterMaterial.SetVector("_Swirl1", swirl1);
                waterMaterial.SetVector("_Swirl2", swirl2);
                EditorUtility.SetDirty(waterMaterial);

                var biome = LoadOrCreate<BiomeData>($"{BiomeFolder}/{file}.asset");
                biome.displayName = preset.Name;
                biome.description = preset.Description;
                biome.terrainMaterial = terrainMaterial;
                biome.waterMaterial = waterMaterial;
                biome.currentMaxStrength = preset.CurrentMax;
                biome.currentChangeInterval = preset.CurrentInterval;
                EditorUtility.SetDirty(biome);

                var map = LoadOrCreate<MapData>($"{MapDataFolder}/{file}.asset");
                map.displayName = preset.Name;
                map.intro = preset.Intro;
                map.biome = biome;
                map.map = AssetDatabase.LoadAssetAtPath<Sprite>(mapPath);
                EditorUtility.SetDirty(map);

                catalog.maps.Add(map);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"Cannon DeepSea: {catalog.maps.Count} harita hazır.");
        }

        /// <summary>
        /// Bir haritanın PNG'sini yazar. Renk değil veri taşır (bkz. Anime Terrain shader'ı):
        /// R = yüzeyden derinlik, G = vurgu gürültüsü, B = yanık (başta 0), A = katılık.
        /// Şekil sol-sağ aynalıdır.
        /// </summary>
        static void WriteMap(string path, MapLayouts.Layout layout, AccentPattern pattern)
        {
            const int width = MapLayouts.Width;
            const int height = MapLayouts.Height;
            const float depthRange = 64f;                              // R = 1 → 64 hücre derinlik
            var coverage = new float[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float lx = x + 0.5f;
                    if (lx > MapLayouts.Center) lx = width - lx;      // sağ yarı, sol yarının aynası
                    coverage[y * width + x] = Mathf.Clamp01(0.5f - layout(lx, y));
                }
            }

            var pixels = new Color[width * height];
            for (int x = 0; x < width; x++)
            {
                int mx = x < width / 2 ? x : width - 1 - x;          // gürültü de aynalı
                int run = 0;                                           // üstteki boşluktan bu yana katı derinlik

                for (int y = height - 1; y >= 0; y--)
                {
                    int i = y * width + x;
                    float cov = coverage[i];
                    run = cov < 0.5f ? 0 : run + 1;

                    // Katman sınırlarına hafif dalga: anime arka planlarındaki gibi elle çizilmiş his
                    float depth = run > 0 ? run + Noise(mx * 0.06f, y * 0.03f, 1f) * 7f : 0f;
                    float accent = pattern == AccentPattern.Spots
                        ? Mathf.PerlinNoise(mx * 0.11f + 31.7f, y * 0.11f + 12.3f)
                        : Mathf.PerlinNoise(mx * 0.045f + 7.1f, y * 0.045f + 3.9f);

                    pixels[i] = new Color(Mathf.Clamp01(depth / depthRange), accent, 0f, cov);
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            // Veri dokusu: renk dönüşümü (sRGB) olmamalı
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
            }
        }

        static float Noise(float x, float y, float seed) => Mathf.PerlinNoise(x + seed * 17.3f, y + seed * 9.1f) - 0.5f;

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }
            return material;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
