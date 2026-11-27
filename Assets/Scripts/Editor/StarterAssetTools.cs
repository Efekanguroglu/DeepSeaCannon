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
            var random = new System.Random(7);

            var top = new Color32(236, 206, 140, 255);
            var middle = new Color32(214, 170, 98, 255);
            var deep = new Color32(158, 112, 62, 255);
            var stone = new Color32(112, 94, 82, 255);

            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                float fromCenter = Mathf.Abs(t - 0.5f) * 2f;               // 0 ortada, 1 kenarlarda
                float bank = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, fromCenter));
                float noise = (Mathf.PerlinNoise(x * 0.02f, 13.37f) - 0.5f) * Mathf.Lerp(0.10f, 0.02f, bank)
                              + (Mathf.PerlinNoise(x * 0.09f, 42.0f) - 0.5f) * 0.02f;
                float surfaceHeight = Mathf.Lerp(0.28f, 0.55f, bank) + noise;  // kıyılar yüksek, orta vadi
                int surface = Mathf.Clamp(Mathf.RoundToInt(surfaceHeight * height), 1, height - 1);

                for (int y = 0; y < surface; y++)
                {
                    int depth = surface - y;
                    Color32 c = depth < 4 ? top : depth < 22 ? middle : deep;
                    if (depth > 12 && Mathf.PerlinNoise(x * 0.15f, y * 0.15f) > 0.76f) c = stone;

                    float shade = 0.94f + (float)random.NextDouble() * 0.06f;
                    pixels[y * width + x] = new Color32((byte)(c.r * shade), (byte)(c.g * shade), (byte)(c.b * shade), 255);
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
