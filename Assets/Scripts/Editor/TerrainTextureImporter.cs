using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// Assets/Sprites/Terrain klasörüne ilk kez giren her haritayı zemin için doğru ayarlarla içe aktarır:
    /// Read/Write açık, yumuşak (bilinear) filtre, sıkıştırma yok, pivot sol alt, 10 piksel = 1 birim.
    /// Sonradan elle değiştirilen ayarlara dokunmaz.
    /// </summary>
    public sealed class TerrainTextureImporter : AssetPostprocessor
    {
        const string TerrainFolder = "Assets/Sprites/Terrain/";
        const float PixelsPerUnit = 10f; // TerrainSettings.cellSize = 0.1 ile uyumlu

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TerrainFolder)) return;
            if (!assetImporter.importSettingsMissing) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.isReadable = true;
            importer.sRGBTexture = false; // harita veri taşır (derinlik, desen, yanık, katılık)
            importer.filterMode = FilterMode.Bilinear; // boyalı shader yumuşak kenarı bundan üretir
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomLeft;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
