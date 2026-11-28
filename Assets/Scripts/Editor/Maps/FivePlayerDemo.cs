using System.Collections.Generic;
using System.IO;
using CannonDeepSea.Core;
using CannonDeepSea.Effects;
using CannonDeepSea.Levels;
using CannonDeepSea.Submarine;
using CannonDeepSea.TerrainSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace CannonDeepSea.EditorTools.Maps
{
    /// <summary>
    /// Beş kişilik, herkes-tek demo: 90×24 birimlik geniş harita (beş yayla üs, aralarında vadiler,
    /// vadilerin üstünde suda asılı adacıklar), beş kale, oyuncu + dört yapay zekâ kaptan,
    /// oyuncuyu izleyen kamera ve bütün haritayı gösteren mini harita.
    /// Menü: Cannon DeepSea > Sahneler > 5 Kişilik Demo Sahnesini Kur.
    /// </summary>
    public static class FivePlayerDemo
    {
        const string SourceScene = "Assets/Scenes/Prototip_Arazi.unity";
        const string ScenePath = "Assets/Scenes/Demo_BesKisilik.unity";
        const string MapPath = "Assets/Sprites/Terrain/Maps/Demo_BesKisilik.png";
        const string MapDataPath = "Assets/Data/Maps/Demo_BesKisilik.asset";
        const string BiomePath = "Assets/Data/Biomes/02_MercanBahcesi.asset";
        const string MinimapTexturePath = "Assets/Data/Art/MiniHarita.renderTexture";

        const int Width = 900, Height = 240;
        const float Valley = 40f;

        // Üslerin orta noktası (piksel) ve yayla yüksekliği (piksel)
        static readonly float[] BaseX = { 70f, 260f, 450f, 640f, 830f };
        static readonly float[] BaseH = { 100f, 118f, 92f, 118f, 100f };
        // Suda asılı adacıklar: x, y, yarı genişlik, yarı yükseklik (piksel)
        static readonly Vector4[] Islands =
        {
            new Vector4(165f, 172f, 34f, 10f), new Vector4(355f, 182f, 30f, 9f),
            new Vector4(545f, 182f, 30f, 9f), new Vector4(735f, 172f, 34f, 10f)
        };

        static readonly string[] Skins = { "", "Mercan", "Nane", "Altin", "Gece" };

        [MenuItem("Cannon DeepSea/Sahneler/5 Kişilik Demo Sahnesini Kur")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var mapData = WriteMap();

            AssetDatabase.DeleteAsset(ScenePath);
            AssetDatabase.CopyAsset(SourceScene, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            // Sahne değişimi varlıkları boşaltır: haritayı yeniden yükle
            mapData = AssetDatabase.LoadAssetAtPath<CannonDeepSea.Levels.MapData>(MapDataPath);

            var loader = Object.FindAnyObjectByType<MapLoader>();
            Set(loader, "map", mapData);
            loader.ApplyInEditor();
            var terrain = Object.FindAnyObjectByType<DestructibleTerrain>();
            Rect bounds = new Rect(0f, 0f, Width * 0.1f, Height * 0.1f);

            Stretch("Arka Plan (Su)", bounds, 20f, 14f);
            Stretch("Etki Alanı", bounds, 2f, 2f);

            PlaceTeams(bounds);
            BuildCamera(terrain);
            BuildMinimap(terrain);

            var stones = Object.FindAnyObjectByType<CannonDeepSea.Economy.StoneField>();
            if (stones != null) SetInt(stones, "stonesPerSide", 7);
            var life = Object.FindAnyObjectByType<CannonDeepSea.EnvironmentSystem.SeaLife>();
            if (life != null) { SetInt(life, "schools", 7); SetInt(life, "jellyfish", 5); }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("5 kişilik demo sahnesi kuruldu: " + ScenePath);
        }

        // ---------------- Harita ----------------

        static float Ground(float x)
        {
            float h = Valley + (Mathf.PerlinNoise(x * 0.02f, 3.1f) - 0.5f) * 10f + (Mathf.PerlinNoise(x * 0.09f, 7.7f) - 0.5f) * 4f;
            for (int i = 0; i < BaseX.Length; i++)
            {
                float d = Mathf.Abs(x - BaseX[i]);
                float bump = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(52f, 88f, d));
                h = Mathf.Max(h, Valley + (BaseH[i] - Valley) * bump + (Mathf.PerlinNoise(x * 0.07f, i * 5f) - 0.5f) * 3f * bump);
            }
            return h;
        }

        static float Distance(float x, float y)
        {
            float d = y + 0.5f - Ground(x);
            // Kenar duvarları
            d = Mathf.Min(d, Mathf.Max(x - 9f, y - 190f));
            d = Mathf.Min(d, Mathf.Max(Width - 9f - x, y - 190f));
            foreach (Vector4 island in Islands)
            {
                float nx = (x - island.x) / island.z, ny = (y - island.y) / island.w;
                // Alt yüzü sivri, üstü düzce bir kaya: alt yarı daha derin
                if (ny < 0f) ny *= 0.55f + 0.25f * Mathf.PerlinNoise(x * 0.15f, island.x);
                float e = (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * island.w;
                e += (Mathf.PerlinNoise(x * 0.12f, y * 0.12f + island.y) - 0.5f) * 3f;
                d = Mathf.Min(d, e);
            }
            return d;
        }

        static float SurfaceY(float px) => Ground(px) * 0.1f;

        static CannonDeepSea.Levels.MapData WriteMap()
        {
            var coverage = new float[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    coverage[y * Width + x] = Mathf.Clamp01(0.5f - Distance(x + 0.5f, y));

            var pixels = new Color[Width * Height];
            for (int x = 0; x < Width; x++)
            {
                int run = 0;
                for (int y = Height - 1; y >= 0; y--)
                {
                    int i = y * Width + x;
                    run = coverage[i] < 0.5f ? 0 : run + 1;
                    float depth = run > 0 ? run + (Mathf.PerlinNoise(x * 0.06f + 17f, y * 0.03f + 9f) - 0.5f) * 7f : 0f;
                    float accent = Mathf.PerlinNoise(x * 0.11f + 31.7f, y * 0.11f + 12.3f);
                    pixels[i] = new Color(Mathf.Clamp01(depth / 64f), accent, 0f, coverage[i]);
                }
            }
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(MapPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(MapPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(MapPath);
            if (importer.sRGBTexture) { importer.sRGBTexture = false; importer.SaveAndReimport(); }

            var data = AssetDatabase.LoadAssetAtPath<CannonDeepSea.Levels.MapData>(MapDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<CannonDeepSea.Levels.MapData>();
                AssetDatabase.CreateAsset(data, MapDataPath);
            }
            data.displayName = "Beş Kaptan Resifi";
            data.intro = "Beş kaptan, tek resif. Ortadaki adacıklar kimin olacak?";
            data.biome = AssetDatabase.LoadAssetAtPath<CannonDeepSea.EnvironmentSystem.BiomeData>(BiomePath);
            data.map = AssetDatabase.LoadAssetAtPath<Sprite>(MapPath);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        // ---------------- Takımlar ----------------

        static void PlaceTeams(Rect bounds)
        {
            GameObject leftKale = GameObject.Find("Batık Kale (Sol)");
            GameObject rightKale = GameObject.Find("Batık Kale (Sağ)");
            GameObject player = GameObject.Find("Denizaltı (Oyuncu)");
            GameObject rivalSub = GameObject.Find("Denizaltı (Rakip)");
            GameObject rivalAi = GameObject.Find("Rakip (YZ)");

            for (int t = 0; t < Teams.Count; t++)
            {
                float x = BaseX[t] * 0.1f;
                Vector3 kalePos = new Vector3(x, SurfaceY(BaseX[t]) + 0.4f, 0f);
                Vector3 subPos = new Vector3(x + (t < 2 ? 1.5f : -1.5f), SurfaceY(BaseX[t]) + 4.5f, 0f);

                GameObject kale, sub, ai = null;
                if (t == 0) { kale = leftKale; sub = player; }
                else if (t == 1) { kale = rightKale; sub = rivalSub; ai = rivalAi; }
                else
                {
                    kale = Object.Instantiate(rightKale, rightKale.transform.parent);
                    kale.name = "Batık Kale (" + (t + 1) + ")";
                    var map = new Dictionary<Object, Object>();
                    sub = Clone(rivalSub, "Denizaltı (Kaptan " + (t + 1) + ")", map);
                    ai = Clone(rivalAi, "Rakip " + (t + 1) + " (YZ)", map);
                    Remap(sub, map);
                    Remap(ai, map);
                }
                kale.transform.position = kalePos;
                sub.transform.position = subPos;
                SetTeam(kale, t);
                SetTeam(sub, t);
                if (ai != null) SetTeam(ai, t);
                if (t > 0) ApplySkin(sub, Skins[t]);
            }

            // Otopilot: oyuncunun denizaltısını süren kapalı bir yapay zekâ (demo kaydı ve test için)
            var autoMap = new Dictionary<Object, Object>();
            var src = rivalSub.GetComponentsInChildren<Transform>(true);
            var dst = player.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < src.Length && i < dst.Length; i++)
            {
                autoMap[src[i].gameObject] = dst[i].gameObject;
                foreach (Component c in src[i].GetComponents<Component>())
                {
                    Component match = dst[i].GetComponent(c.GetType());
                    if (match != null) autoMap[c] = match;
                }
            }
            GameObject autopilot = Clone(rivalAi, "Otopilot (YZ)", autoMap);
            Remap(autopilot, autoMap);
            SetTeam(autopilot, 0);
            autopilot.SetActive(false);
        }

        static GameObject Clone(GameObject source, string name, Dictionary<Object, Object> map)
        {
            GameObject copy = Object.Instantiate(source, source.transform.parent);
            copy.name = name;
            // Kaynak hiyerarşideki her nesne ve bileşen, kopyadaki karşılığına eşlenir
            var a = source.GetComponentsInChildren<Transform>(true);
            var b = copy.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                map[a[i].gameObject] = b[i].gameObject;
                var ca = a[i].GetComponents<Component>();
                var cb = b[i].GetComponents<Component>();
                for (int k = 0; k < ca.Length && k < cb.Length; k++) map[ca[k]] = cb[k];
            }
            return copy;
        }

        static void Remap(GameObject root, Dictionary<Object, Object> map)
        {
            foreach (Component c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                var so = new SerializedObject(c);
                SerializedProperty p = so.GetIterator();
                bool changed = false;
                while (p.Next(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) continue;
                    if (map.TryGetValue(p.objectReferenceValue, out Object target)) { p.objectReferenceValue = target; changed = true; }
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void SetTeam(GameObject root, int team)
        {
            foreach (Component c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                var so = new SerializedObject(c);
                SerializedProperty p = so.FindProperty("team");
                if (p == null || p.propertyType != SerializedPropertyType.Enum) continue;
                p.enumValueIndex = team;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void ApplySkin(GameObject sub, string skin)
        {
            var view = sub.GetComponentInChildren<SubmarineSkinView>(true);
            var asset = AssetDatabase.LoadAssetAtPath<SubmarineSkin>("Assets/Data/Skins/Denizalti_" + skin + ".asset");
            if (view != null && asset != null) Set(view, "skin", asset);
        }

        // ---------------- Kamera ve mini harita ----------------

        static void BuildCamera(DestructibleTerrain terrain)
        {
            Camera main = Camera.main;
            GameObject player = GameObject.Find("Denizaltı (Oyuncu)");
            var rig = new GameObject("Kamera Taşıyıcı");
            rig.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, 0f);
            main.transform.SetParent(rig.transform, false);
            main.transform.localPosition = new Vector3(0f, 0f, -10f);
            main.orthographicSize = 9.5f;
            var follow = rig.AddComponent<CameraFollow>();
            Set(follow, "target", player.transform);
            Set(follow, "view", main);
            Set(follow, "terrain", terrain);
        }

        static void BuildMinimap(DestructibleTerrain terrain)
        {
            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(MinimapTexturePath);
            if (texture == null)
            {
                texture = new RenderTexture(900, 240, 16) { name = "MiniHarita" };
                AssetDatabase.CreateAsset(texture, MinimapTexturePath);
            }

            var go = new GameObject("Mini Harita Kamerası", typeof(Camera));
            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.12f, 0.18f, 1f);
            cam.cullingMask = ~LayerMask.GetMask("UI");
            cam.depth = -5f;
            cam.targetTexture = texture;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            var fit = go.AddComponent<MinimapCamera>();
            Set(fit, "terrain", terrain);

            Transform canvas = GameObject.Find("Arayüz").transform;
            Image frame = UiKit.Sliced("Mini Harita", canvas, new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(472f, 136f), "Arayuz/Panel");
            frame.raycastTarget = false;
            var raw = new GameObject("Görüntü", typeof(RectTransform), typeof(RawImage));
            raw.transform.SetParent(frame.transform, false);
            var rt = (RectTransform)raw.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(450f, 120f);
            var image = raw.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        // ---------------- Yardımcılar ----------------

        static void Stretch(string name, Rect bounds, float padX, float padY)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            var sr = go.GetComponent<SpriteRenderer>();
            Vector2 spriteSize = sr != null && sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            go.transform.position = new Vector3(bounds.center.x, bounds.center.y, go.transform.position.z);
            go.transform.localScale = new Vector3((bounds.width + padX) / spriteSize.x, (bounds.height + padY) / spriteSize.y, 1f);
        }

        static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null) { Debug.LogWarning("Alan yok: " + property + " (" + target.GetType().Name + ")"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetInt(Object target, string property, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null) return;
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
