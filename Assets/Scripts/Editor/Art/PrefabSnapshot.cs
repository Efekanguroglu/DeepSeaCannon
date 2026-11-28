using System.Collections.Generic;
using System.IO;
using CannonDeepSea.Art;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.Effects;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools.Art
{
    /// <summary>
    /// Yapı prefablarının parçalarını tek resimde birleştirir: inşa çarkının simgesi ve inşa önizlemesinin hayaleti.
    /// Parçalar oyundaki çizim sırasıyla üst üste konur; takım rengi alan parçalar oyuncunun rengine boyanır.
    /// Yeni bir yapı eklenince simgesi elle çizilmez, bu menüden üretilir.
    /// </summary>
    public static class PrefabSnapshot
    {
        const string Folder = "Assets/Sprites/Art/Simgeler/";
        const float Padding = 0.04f;

        // Simgeye girmeyen parçalar: can çubuğu, kalkan balonu, nişan çizgisi, seviye yıldızları, dönen kabarcıklar
        static readonly HashSet<string> Skip = new HashSet<string> { "Can Çubuğu", "Kubbe", "Nişan Çizgisi", "Seviye", "Yörünge", "Hayalet" };

        struct Part
        {
            public SpriteRenderer Renderer;
            public int Index;
        }

        [MenuItem("Cannon DeepSea/Çizimler/Yapı Simgelerini Üret")]
        public static void GenerateIcons()
        {
            ArtPalette palette = BuildingArt.LoadPalette();
            int made = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:BuildingDefinition", new[] { "Assets/Data/Buildings" }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition == null || definition.prefab == null) continue;
                string path = Folder + definition.name + ".png";
                if (!Render(definition.prefab.gameObject, palette.TeamColor(Team.Left), path)) continue;
                definition.icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                EditorUtility.SetDirty(definition);
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Çizimler] " + made + " yapı simgesi üretildi: " + Folder);
        }

        /// <summary>Prefabın görünen parçalarını birleştirip pivotu taban ortası olan bir sprite olarak kaydeder.</summary>
        public static bool Render(GameObject prefab, Color teamColor, string assetPath)
        {
            var parts = new List<Part>();
            Collect(prefab.transform, prefab.transform, parts);
            if (parts.Count == 0) return false;
            parts.Sort((a, b) => a.Renderer.sortingOrder != b.Renderer.sortingOrder
                ? a.Renderer.sortingOrder.CompareTo(b.Renderer.sortingOrder)
                : a.Index.CompareTo(b.Index));

            var tinted = new HashSet<SpriteRenderer>();
            foreach (TeamTint tint in prefab.GetComponentsInChildren<TeamTint>(true))
            {
                SerializedProperty targets = new SerializedObject(tint).FindProperty("targets");
                for (int i = 0; i < targets.arraySize; i++)
                {
                    var renderer = targets.GetArrayElementAtIndex(i).objectReferenceValue as SpriteRenderer;
                    if (renderer != null) tinted.Add(renderer);
                }
            }

            Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;

            // Bütün parçaları kapsayan alan (prefab kökünün uzayında)
            bool any = false;
            Vector2 min = Vector2.zero, max = Vector2.zero;
            foreach (Part part in parts)
            {
                Rect r = PartRect(part.Renderer, toRoot);
                if (!any) { min = r.min; max = r.max; any = true; }
                else { min = Vector2.Min(min, r.min); max = Vector2.Max(max, r.max); }
            }
            min -= Vector2.one * Padding;
            max += Vector2.one * Padding;

            float ppu = BuildingArt.Ppu;
            int width = Mathf.CeilToInt((max.x - min.x) * ppu);
            int height = Mathf.CeilToInt((max.y - min.y) * ppu);
            var premultiplied = new Color[width * height];
            var sources = new Dictionary<Texture2D, Texture2D>();

            foreach (Part part in parts)
            {
                SpriteRenderer renderer = part.Renderer;
                Sprite sprite = renderer.sprite;
                Texture2D source = Readable(sprite.texture, sources);
                if (source == null) continue;

                Matrix4x4 rootToSprite = (toRoot * renderer.transform.localToWorldMatrix).inverse;
                Color tint = renderer.color;
                if (tinted.Contains(renderer)) tint = new Color(teamColor.r, teamColor.g, teamColor.b, renderer.color.a);
                Rect textureRect = sprite.textureRect;
                Vector2 pivot = sprite.pivot;
                float spritePpu = sprite.pixelsPerUnit;

                Rect area = PartRect(renderer, toRoot);
                int x0 = Mathf.Clamp(Mathf.FloorToInt((area.xMin - min.x) * ppu), 0, width - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt((area.xMax - min.x) * ppu), 0, width - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt((area.yMin - min.y) * ppu), 0, height - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt((area.yMax - min.y) * ppu), 0, height - 1);

                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        Vector3 point = new Vector3(min.x + (x + 0.5f) / ppu, min.y + (y + 0.5f) / ppu, 0f);
                        Vector3 local = rootToSprite.MultiplyPoint3x4(point);
                        float u = local.x * spritePpu + pivot.x;
                        float v = local.y * spritePpu + pivot.y;
                        if (u < 0f || v < 0f || u >= textureRect.width || v >= textureRect.height) continue;

                        Color c = source.GetPixelBilinear((textureRect.x + u) / source.width, (textureRect.y + v) / source.height) * tint;
                        if (c.a <= 0.001f) continue;

                        int index = y * width + x;
                        Color under = premultiplied[index];
                        float keep = 1f - c.a;
                        premultiplied[index] = new Color(c.r * c.a + under.r * keep, c.g * c.a + under.g * keep, c.b * c.a + under.b * keep, c.a + under.a * keep);
                    }
                }
            }

            foreach (Texture2D copy in sources.Values) Object.DestroyImmediate(copy);

            var pixels = new Color[premultiplied.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color p = premultiplied[i];
                pixels[i] = p.a > 0.0001f ? new Color(p.r / p.a, p.g / p.a, p.b / p.a, p.a) : new Color(0f, 0f, 0f, 0f);
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            string folder = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder)) Directory.CreateDirectory(folder);
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(-min.x / (max.x - min.x), -min.y / (max.y - min.y));
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return true;
        }

        static void Collect(Transform node, Transform root, List<Part> parts)
        {
            foreach (Transform child in node)
            {
                if (!child.gameObject.activeSelf || Skip.Contains(child.name)) continue;
                var renderer = child.GetComponent<SpriteRenderer>();
                if (renderer != null && renderer.enabled && renderer.sprite != null)
                    parts.Add(new Part { Renderer = renderer, Index = parts.Count });
                Collect(child, root, parts);
            }
        }

        static Rect PartRect(SpriteRenderer renderer, Matrix4x4 toRoot)
        {
            Bounds b = renderer.sprite.bounds;
            Matrix4x4 m = toRoot * renderer.transform.localToWorldMatrix;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, i < 2 ? b.min.y : b.max.y, 0f);
                Vector3 p = m.MultiplyPoint3x4(corner);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static Texture2D Readable(Texture2D texture, Dictionary<Texture2D, Texture2D> cache)
        {
            if (texture == null) return null;
            if (cache.TryGetValue(texture, out Texture2D copy)) return copy;
            string path = AssetDatabase.GetAssetPath(texture);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            copy.LoadImage(File.ReadAllBytes(path));
            copy.wrapMode = TextureWrapMode.Clamp;
            copy.filterMode = FilterMode.Bilinear;
            cache[texture] = copy;
            return copy;
        }
    }
}
