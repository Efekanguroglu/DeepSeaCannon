using System.IO;
using CannonDeepSea.TerrainSystem;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// Prototip için başlangıç varlıklarını üretir. Menü: Cannon DeepSea.
    /// Oluşan dosyalar normal varlıklardır; istediğin gibi düzenleyebilir ya da kendi haritanı çizebilirsin.
    /// </summary>
    public static class StarterAssetTools
    {
        const string TerrainFolder = "Assets/Sprites/Terrain";
        const string DebugSpriteFolder = "Assets/Sprites/Debug";
        const string DataFolder = "Assets/Data";

        public const string LagoonMapPath = TerrainFolder + "/Map_Lagun.png";
        public const string TestBallSpritePath = DebugSpriteFolder + "/TestTopu.png";
        public const string TerrainSettingsPath = DataFolder + "/TerrainSettings.asset";

        [MenuItem("Cannon DeepSea/Başlangıç Varlıklarını Oluştur")]
        public static void CreateAll()
        {
            CreateLagoonMap();
            CreateTestBallSprite();
            CreateTerrainSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Cannon DeepSea: başlangıç varlıkları hazır.");
        }

        [MenuItem("Cannon DeepSea/Harita/Örnek Lagün Haritasını Yeniden Oluştur")]
        public static void CreateLagoonMap()
        {
            const int width = 320;
            const int height = 180;
            var pixels = new Color32[width * height];

            // Van Gogh paleti: krom sarısı yüzey, okra orta katman, derinlerde mor-mavi gölge.
            // Renkler yumuşak geçişli; fırça izlerini boyalı shader ekler.
            var top = new Color(0.95f, 0.80f, 0.36f);
            var middle = new Color(0.82f, 0.56f, 0.24f);
            var deep = new Color(0.42f, 0.33f, 0.52f);
            var stone = new Color(0.27f, 0.33f, 0.58f);

            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                float fromCenter = Mathf.Abs(t - 0.5f) * 2f;               // 0 ortada, 1 kenarlarda
                float bank = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, fromCenter));
                float noise = (Mathf.PerlinNoise(x * 0.02f, 13.37f) - 0.5f) * Mathf.Lerp(0.10f, 0.02f, bank)
                              + (Mathf.PerlinNoise(x * 0.09f, 42.0f) - 0.5f) * 0.02f;
                float surfaceHeight = Mathf.Lerp(0.28f, 0.55f, bank) + noise;  // kıyılar yüksek, orta vadi
                float surfaceF = Mathf.Clamp(surfaceHeight * height, 1f, height - 1f);
                int surface = Mathf.CeilToInt(surfaceF);

                for (int y = 0; y < height; y++)
                {
                    float coverage = Mathf.Clamp01(surfaceF - y); // yüzey pikselinde kısmi doluluk: eğimler pürüzsüz çıkar
                    if (coverage <= 0f)
                    {
                        // Boş hücre: renk yüzeyle aynı, alfa 0 (yumuşak kenarda renk karışmasın)
                        pixels[y * width + x] = new Color(top.r, top.g, top.b, 0f);
                        continue;
                    }

                    float depth = (surfaceF - y) / height;
                    depth += (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 0.05f;
                    Color c = Color.Lerp(top, middle, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.005f, 0.06f, depth)));
                    c = Color.Lerp(c, deep, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.32f, depth)));

                    float rock = Mathf.PerlinNoise(x * 0.05f + 100f, y * 0.05f + 100f);
                    if (surface - y > 8) c = Color.Lerp(c, stone, 0.45f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 0.82f, rock)));

                    c.a = coverage;
                    pixels[y * width + x] = c;
                }
            }

            WritePng(LagoonMapPath, width, height, pixels);
        }

        [MenuItem("Cannon DeepSea/Debug/Test Topu Sprite'ını Oluştur")]
        public static void CreateTestBallSprite()
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            WritePng(TestBallSpritePath, size, size, pixels);

            var importer = (TextureImporter)AssetImporter.GetAtPath(TestBallSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f; // 32 piksel = 0.5 birim
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        [MenuItem("Cannon DeepSea/Harita/Terrain Settings Oluştur")]
        public static void CreateTerrainSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<TerrainSettings>(TerrainSettingsPath) != null) return;
            EnsureFolder(DataFolder);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<TerrainSettings>(), TerrainSettingsPath);
        }

        static void WritePng(string assetPath, int width, int height, Color32[] pixels)
        {
            EnsureFolder(Path.GetDirectoryName(assetPath).Replace('\\', '/'));

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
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
