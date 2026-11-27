using System.IO;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// "Van Gogh" görünümü için fırça dokusunu ve boyalı materyalleri üretir. Menü: Cannon DeepSea > Görsel.
    /// Fırça dokusu döşenebilir (kenarları birbirine bağlanır):
    /// R = fırça izi parlaklığı, G = ikinci fırça katmanı (kenar titremesi, parıltı), B = renk tonu oynaması.
    /// </summary>
    public static class PaintTextureTools
    {
        public const string StrokeTexturePath = "Assets/Sprites/Paint/FircaDokusu.png";
        public const string TerrainMaterialPath = "Assets/Materials/PaintedTerrain.mat";
        public const string WaterMaterialPath = "Assets/Materials/PaintedWater.mat";

        const int Size = 512;

        [MenuItem("Cannon DeepSea/Görsel/Boyalı Görünüm Varlıklarını Oluştur")]
        public static void CreateAll()
        {
            CreateStrokeTexture();
            CreateMaterials();
            AssetDatabase.SaveAssets();
            Debug.Log("Cannon DeepSea: boyalı görünüm varlıkları hazır.");
        }

        [MenuItem("Cannon DeepSea/Görsel/Fırça Dokusunu Yeniden Oluştur")]
        public static void CreateStrokeTexture()
        {
            var bright = Filled(0.5f);
            var second = Filled(0.5f);
            var hue = Filled(0.5f);
            var random = new System.Random(1889);

            // Ana katman: kısa, kalın, akış yönünde kıvrılan darbeler
            PaintLayer(bright, hue, random, strokes: 2200, minLength: 14, maxLength: 34, minWidth: 3f, maxWidth: 6.5f);
            // İkinci katman: kenar titremesi ve sudaki parıltılar için ayrı darbeler
            PaintLayer(second, null, random, strokes: 1800, minLength: 10, maxLength: 28, minWidth: 2.5f, maxWidth: 5f);

            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(ToByte(bright[i]), ToByte(second[i]), ToByte(hue[i]), 255);

            EnsureFolder(Path.GetDirectoryName(StrokeTexturePath).Replace('\\', '/'));
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(StrokeTexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(StrokeTexturePath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(StrokeTexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;          // renk değil veri dokusu
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        [MenuItem("Cannon DeepSea/Görsel/Boyalı Materyalleri Oluştur")]
        public static void CreateMaterials()
        {
            var stroke = AssetDatabase.LoadAssetAtPath<Texture2D>(StrokeTexturePath);
            CreateOrUpdateMaterial(TerrainMaterialPath, "Cannon DeepSea/Painted Terrain", stroke);
            CreateOrUpdateMaterial(WaterMaterialPath, "Cannon DeepSea/Painted Water", stroke);
        }

        static void PaintLayer(float[] target, float[] hue, System.Random random, int strokes,
                               int minLength, int maxLength, float minWidth, float maxWidth)
        {
            float phaseA = (float)random.NextDouble() * Mathf.PI * 2f;
            float phaseB = (float)random.NextDouble() * Mathf.PI * 2f;

            for (int s = 0; s < strokes; s++)
            {
                float x = (float)random.NextDouble() * Size;
                float y = (float)random.NextDouble() * Size;
                int length = random.Next(minLength, maxLength + 1);
                float width = Mathf.Lerp(minWidth, maxWidth, (float)random.NextDouble());
                float value = Mathf.Lerp(0.15f, 1f, (float)random.NextDouble());
                float hueValue = (float)random.NextDouble();
                float jitter = ((float)random.NextDouble() - 0.5f) * 0.6f;

                for (int k = 0; k < length; k++)
                {
                    float angle = FlowAngle(x, y, phaseA, phaseB) + jitter;
                    float taper = Mathf.Sin(Mathf.PI * (k + 0.5f) / length);   // uçlarda incelir
                    float radius = Mathf.Max(0.8f, width * 0.5f * (0.55f + 0.45f * taper));
                    Stamp(target, hue, x, y, radius, value, hueValue, 0.55f);
                    x += Mathf.Cos(angle);
                    y += Mathf.Sin(angle);
                }
            }
        }

        // Tamsayı frekanslı sinüsler: alan dokunun kenarında kendine bağlanır, doku döşenebilir olur.
        static float FlowAngle(float x, float y, float phaseA, float phaseB)
        {
            float u = x / Size * Mathf.PI * 2f;
            float v = y / Size * Mathf.PI * 2f;
            return 1.6f * Mathf.Sin(u + 2f * v + phaseA)
                 + 1.1f * Mathf.Cos(3f * u - v + phaseB)
                 + 0.5f * Mathf.Sin(2f * u + 3f * v);
        }

        static void Stamp(float[] target, float[] hue, float cx, float cy, float radius, float value, float hueValue, float opacity)
        {
            int r = Mathf.CeilToInt(radius + 1f);
            int ix = Mathf.FloorToInt(cx);
            int iy = Mathf.FloorToInt(cy);

            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    float px = ix + dx + 0.5f - cx;
                    float py = iy + dy + 0.5f - cy;
                    float a = Mathf.Clamp01(radius - Mathf.Sqrt(px * px + py * py) + 0.5f) * opacity;
                    if (a <= 0f) continue;

                    int wx = ((ix + dx) % Size + Size) % Size;
                    int wy = ((iy + dy) % Size + Size) % Size;
                    int i = wy * Size + wx;
                    target[i] = Mathf.Lerp(target[i], value, a);
                    if (hue != null) hue[i] = Mathf.Lerp(hue[i], hueValue, a);
                }
            }
        }

        static void CreateOrUpdateMaterial(string path, string shaderName, Texture2D stroke)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"Cannon DeepSea: '{shaderName}' shader'ı bulunamadı.");
                return;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetTexture("_StrokeTex", stroke);
            EditorUtility.SetDirty(material);
        }

        static float[] Filled(float value)
        {
            var array = new float[Size * Size];
            for (int i = 0; i < array.Length; i++) array[i] = value;
            return array;
        }

        static byte ToByte(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
