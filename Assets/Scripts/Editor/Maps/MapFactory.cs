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
                Material waterMaterial = LoadOrCreateMaterial($"{MaterialFolder}/{file}_Su.mat", waterShader);
                ApplyLook(preset, terrainMaterial, waterMaterial, detail);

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
        /// Haritalara dokunmadan yalnızca biyom materyallerinin renk ve ışık ayarlarını yeniler.
        /// </summary>
        [MenuItem("Cannon DeepSea/Haritalar/Biyom Görünümlerini Güncelle")]
        public static void RefreshLooks()
        {
            var detail = AssetDatabase.LoadAssetAtPath<Texture2D>(DetailTexturePath);
            int count = 0;
            for (int i = 0; i < BiomePresets.All.Length; i++)
            {
                BiomePreset preset = BiomePresets.All[i];
                string file = $"{i + 1:00}_{preset.Slug}";
                var terrain = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{file}_Zemin.mat");
                var water = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{file}_Su.mat");
                if (terrain == null || water == null) continue;
                ApplyLook(preset, terrain, water, detail);
                count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Cannon DeepSea: {count} biyomun görünümü güncellendi.");
        }

        static void ApplyLook(BiomePreset preset, Material terrain, Material water, Texture2D detail)
        {
            Color fog = Color.Lerp(preset.WaterBottom, preset.WaterMid, 0.25f);

            if (detail != null) terrain.SetTexture("_DetailTex", detail);
            terrain.SetColor("_SurfaceColor", preset.Surface);
            terrain.SetColor("_MiddleColor", preset.Middle);
            terrain.SetColor("_DeepColor", preset.Deep);
            terrain.SetColor("_AccentColor", preset.Accent);
            terrain.SetFloat("_AccentMode", preset.Pattern == AccentPattern.Veins ? 1f : 0f);
            terrain.SetColor("_OutlineColor", preset.Outline);
            terrain.SetFloat("_OutlineWidth", 0.17f);
            terrain.SetColor("_RimColor", preset.Rim);
            terrain.SetFloat("_RimStrength", 0.4f);
            terrain.SetColor("_ShadowColor", preset.Shadow);
            terrain.SetFloat("_ShadowStrength", 0.6f);
            terrain.SetFloat("_DetailStrength", 0.06f);
            terrain.SetFloat("_GrainStrength", 0.12f);
            terrain.SetFloat("_StrataStrength", 0.55f);
            terrain.SetFloat("_PebbleStrength", 0.8f);
            terrain.SetColor("_CausticColor", preset.Caustic);
            terrain.SetFloat("_CausticStrength", preset.CausticStrength * 0.9f);
            terrain.SetColor("_FogColor", fog);
            terrain.SetFloat("_FogStrength", 0.42f);
            terrain.SetFloat("_FogTopY", 13f);
            terrain.SetFloat("_FogBottomY", -3f);
            EditorUtility.SetDirty(terrain);

            water.SetColor("_ColorTop", preset.WaterTop);
            water.SetColor("_ColorMid", preset.WaterMid);
            water.SetColor("_ColorBottom", preset.WaterBottom);
            water.SetFloat("_BandSoftness", 0.2f);
            water.SetFloat("_BandTop", 0.74f);
            water.SetColor("_RayColor", preset.Rays);
            water.SetFloat("_RayStrength", preset.RayStrength);
            water.SetColor("_CausticColor", preset.Caustic);
            water.SetFloat("_CausticStrength", preset.CausticStrength);
            water.SetFloat("_CausticScale", 1.25f);
            water.SetColor("_SwirlColor", preset.Caustic);
            water.SetFloat("_SwirlTurns", 2.5f);
            water.SetFloat("_SwirlSpeed", 0.01f);
            water.SetFloat("_BrushStrength", 0.07f);
            water.SetColor("_SilhouetteColor", Color.Lerp(preset.WaterBottom, preset.Outline, 0.35f));
            water.SetFloat("_SilhouetteStrength", 0.5f);
            water.SetFloat("_KelpDensity", preset.KelpDensity);
            Vector4 swirl1 = water.GetVector("_Swirl1");
            Vector4 swirl2 = water.GetVector("_Swirl2");
            swirl1.w = preset.SwirlStrength;
            swirl2.w = preset.SwirlStrength * 0.8f;
            water.SetVector("_Swirl1", swirl1);
            water.SetVector("_Swirl2", swirl2);
            EditorUtility.SetDirty(water);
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
