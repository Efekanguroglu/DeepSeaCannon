using System.IO;
using CannonDeepSea.Combat;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// Atış prototipi için test varlıklarını üretir. Menü: Cannon DeepSea > Savaş.
    /// Var olan dosyaların üzerine yazmaz.
    /// </summary>
    public static class CombatAssetTools
    {
        public const string SquareSpritePath = "Assets/Sprites/Debug/Kare.png";
        public const string TestTorpedoDataPath = "Assets/Data/Projectiles/TestTorpido.asset";

        [MenuItem("Cannon DeepSea/Savaş/Test Varlıklarını Oluştur")]
        public static void CreateAll()
        {
            CreateSquareSprite();
            CreateTestTorpedoData();
            AssetDatabase.SaveAssets();
            Debug.Log("Cannon DeepSea: savaş test varlıkları hazır.");
        }

        public static void CreateSquareSprite()
        {
            if (File.Exists(SquareSpritePath)) return;

            const int size = 8;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(SquareSpritePath));
            File.WriteAllBytes(SquareSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SquareSpritePath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(SquareSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size; // 1 birimlik kare
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        public static void CreateTestTorpedoData()
        {
            if (AssetDatabase.LoadAssetAtPath<ProjectileData>(TestTorpedoDataPath) != null) return;
            if (!AssetDatabase.IsValidFolder("Assets/Data/Projectiles"))
                AssetDatabase.CreateFolder("Assets/Data", "Projectiles");

            var data = ScriptableObject.CreateInstance<ProjectileData>();
            data.displayName = "Test Torpidosu";
            AssetDatabase.CreateAsset(data, TestTorpedoDataPath);
        }
    }
}
