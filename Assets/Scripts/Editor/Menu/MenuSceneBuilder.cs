using System.Collections.Generic;
using CannonDeepSea.AI;
using CannonDeepSea.Audio;
using CannonDeepSea.Effects;
using CannonDeepSea.EnvironmentSystem;
using CannonDeepSea.Meta;
using CannonDeepSea.UI.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// Ana menü sahnesini (Assets/Scenes/AnaMenu.unity) kurar: su altı arka planı, canlılar, başlık, düğmeler ve
    /// bütün paneller (bölge haritası, serbest maç, maç öncesi seçim, mağaza, nasıl oynanır, ayarlar).
    /// Paneller sahnede hazır durur; içerikleri oyunda katalogdan dolar. Tekrar çalıştırılırsa sahneyi baştan kurar.
    /// </summary>
    public static class MenuSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/AnaMenu.unity";
        const string GameScenePath = "Assets/Scenes/Prototip_Arazi.unity";

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Top = new Vector2(0.5f, 1f);
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 TopRight = new Vector2(1f, 1f);

        [MenuItem("Cannon DeepSea/Sahneler/Ana Menüyü Kur")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // Varlıklar yeni sahne açıldıktan sonra yüklenir (sahne değişimi kullanılmayan varlıkları boşaltır)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/Data/OyunKatalogu.asset");
            var difficulties = AssetDatabase.LoadAssetAtPath<AiDifficultySet>(FindAsset("t:AiDifficultySet"));
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>("Assets/Data/Audio/SesKutuphanesi.asset");
            BuildWorld();

            // ---- Ses ve olay sistemi
            var sound = new GameObject("Ses").AddComponent<AudioManager>();
            UiKit.Set(sound, "library", library);
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // ---- Tuval
            var canvasObject = new GameObject("Menü Arayüzü", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasObject.transform;

            var menu = canvasObject.AddComponent<MenuController>();
            UiKit.Set(menu, "catalog", catalog);

            // Altın göstergesi
            Image goldBox = UiKit.Sliced("Altın", root, TopRight, new Vector2(-160f, -60f), new Vector2(250f, 78f), "Arayuz/Panel");
            UiKit.Image("Simge", goldBox.transform, new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(54f, 54f), Color.white, UiKit.Art("Arayuz/Altin"));
            Text gold = UiKit.Text("Sayı", goldBox.transform, "0", 36, UiKit.Cream, Center, new Vector2(34f, 0f), new Vector2(150f, 60f), TextAnchor.MiddleLeft, true);
            UiKit.Set(menu, "goldLabel", gold);

            GameObject main = BuildMain(root, menu, catalog);
            UiKit.Set(menu, "mainPanel", main);
            UiKit.Set(menu, "regions", BuildRegions(root, menu));
            UiKit.Set(menu, "freePlay", BuildFreePlay(root, menu));
            UiKit.Set(menu, "preMatch", BuildPreMatch(root, menu, difficulties));
            UiKit.Set(menu, "loadout", BuildLoadout(root, menu));
            UiKit.Set(menu, "shop", BuildShop(root, menu));
            UiKit.Set(menu, "howToPlay", BuildHowTo(root, menu));
            UiKit.Set(menu, "settings", BuildSettings(root, menu));
            goldBox.transform.SetAsLastSibling();

            CannonDeepSea.EditorTools.Art.AtmosphereTools.Ensure(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
            Debug.Log("Ana menü kuruldu: " + ScenePath);
        }

        static string FindAsset(string filter)
        {
            string[] guids = AssetDatabase.FindAssets(filter);
            return guids.Length > 0 ? AssetDatabase.GUIDToAssetPath(guids[0]) : null;
        }

        static void AddToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.path != ScenePath) scenes.Add(s);
            if (!scenes.Exists(s => s.path == GameScenePath)) scenes.Add(new EditorBuildSettingsScene(GameScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------------- Dünya: su, zemin, canlılar ----------------

        static void BuildWorld()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var cam = cameraObject.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.2f, 0.33f, 1f);
            cameraObject.transform.position = new Vector3(16f, 9f, -10f);

            var light = new GameObject("Global Light 2D");
            var lightType = System.Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (lightType != null)
            {
                var l = light.AddComponent(lightType);
                var so = new SerializedObject(l);
                SerializedProperty type = so.FindProperty("m_LightType");
                if (type != null) { type.intValue = 4; so.ApplyModifiedPropertiesWithoutUndo(); }
            }

            var map = AssetDatabase.LoadAssetAtPath<CannonDeepSea.Levels.MapData>("Assets/Data/Maps/02_MercanBahcesi.asset");
            if (map != null && map.biome != null)
            {
                var water = new GameObject("Arka Plan (Su)").AddComponent<SpriteRenderer>();
                water.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FindAsset("Kare t:Sprite"));
                water.sharedMaterial = map.biome.waterMaterial;
                water.sortingOrder = -100;
                water.transform.position = new Vector3(16f, 9f, 0f);
                water.transform.localScale = new Vector3(48f, 30f, 1f);

                var ground = new GameObject("Deniz Tabanı").AddComponent<SpriteRenderer>();
                ground.sprite = map.map;
                ground.sharedMaterial = map.biome.terrainMaterial;
                ground.transform.position = new Vector3(0f, -2.2f, 0f);
            }

            var sea = new GameObject("Deniz Canlıları").AddComponent<SeaLife>();
            UiKit.Set(sea, "schoolPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/BalikSurusu.prefab").GetComponent<FishSchool>());
            UiKit.Set(sea, "jellyfishPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Denizanasi.prefab").GetComponent<Jellyfish>());
        }

        // ---------------- Paneller ----------------

        static RectTransform Panel(string name, Transform root, string title, MenuController menu, bool back = true)
        {
            RectTransform panel = UiKit.Stretch(name, root);
            var dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.04f, 0.1f, 0.55f);
            if (!string.IsNullOrEmpty(title))
            {
                Text t = UiKit.Title("Başlık", panel, title, 76, UiKit.Cream, Top, new Vector2(0f, -80f), new Vector2(1400f, 100f), TextAnchor.MiddleCenter);
                UiKit.Shade(t, 4f);
            }
            if (back)
            {
                Button b = UiKit.Button("Geri", panel, "‹ Geri", TopLeft, new Vector2(130f, -80f), new Vector2(200f, 70f), 32);
                UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, menu.Back);
            }
            return panel;
        }

        static GameObject BuildMain(Transform root, MenuController menu, GameCatalog catalog)
        {
            RectTransform panel = UiKit.Stretch("Ana Panel", root);
            Text title = UiKit.Title("Başlık", panel, "CANNON DEEPSEA", 150, UiKit.Cream, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1600f, 170f), TextAnchor.MiddleCenter);
            UiKit.Shade(title, 6f);
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.08f, 0.18f, 0.9f);
            Text sub = UiKit.Text("Alt Başlık", panel, UiKit.Spaced("DERİN DENİZDE TOPÇU SAVAŞI"), 28, UiKit.Mint, new Vector2(0.5f, 1f), new Vector2(0f, -272f), new Vector2(1200f, 50f));
            sub.font = UiKit.HeadFont;
            UiKit.Shade(sub);

            string[] labels = { "Hikaye", "Serbest Maç", "Mağaza", "Nasıl Oynanır", "Ayarlar", "Çıkış" };
            UnityEngine.Events.UnityAction[] actions = { menu.OpenStory, menu.OpenFreePlay, menu.OpenShop, menu.OpenHowToPlay, menu.OpenSettings, menu.Quit };
            for (int i = 0; i < labels.Length; i++)
            {
                Button b = UiKit.Button(labels[i], panel, labels[i], new Vector2(0.5f, 0.5f), new Vector2(0f, 110f - i * 100f), new Vector2(460f, 84f), 40,
                    i == 0 ? new Color(0.16f, 0.42f, 0.62f, 0.97f) : (Color?)null);
                UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, actions[i]);
            }

            // Sağda seçili denizaltının büyük önizlemesi (hafifçe sallanır)
            SkinPreview preview = BuildSkinPreview(panel, new Vector2(0.82f, 0.42f), Vector2.zero, 2.4f);
            preview.gameObject.AddComponent<IdleSway>();
            preview.gameObject.AddComponent<MainMenuSkin>();
            UiKit.Set(preview.GetComponent<MainMenuSkin>(), "catalog", catalog);

            UiKit.Text("Sürüm", panel, "v0.15 · Hikaye: 5 bölge, 10 harita", 22, new Color(0.8f, 0.9f, 1f, 0.6f), new Vector2(0f, 0f), new Vector2(230f, 30f), new Vector2(420f, 30f), TextAnchor.MiddleLeft);
            return panel.gameObject;
        }

        static RegionMapView BuildRegions(Transform root, MenuController menu)
        {
            RectTransform panel = Panel("Bölge Haritası", root, "Hikaye · Bölge Haritası", menu);
            RectTransform area = UiKit.Stretch("Bölgeler", panel);
            area.offsetMin = new Vector2(60f, 60f);
            area.offsetMax = new Vector2(-60f, -170f);

            // Yol: bölgeler arasında küçük kabarcıklar
            Vector2[] points = { new Vector2(0.12f, 0.72f), new Vector2(0.31f, 0.42f), new Vector2(0.5f, 0.7f), new Vector2(0.69f, 0.4f), new Vector2(0.88f, 0.66f) };
            RectTransform path = UiKit.Stretch("Yol", area);
            for (int i = 0; i + 1 < points.Length; i++)
            {
                for (int k = 1; k <= 7; k++)
                {
                    Vector2 p = Vector2.Lerp(points[i], points[i + 1], k / 8f);
                    Image dot = UiKit.Image("Kabarcık", path, p, Vector2.zero, new Vector2(18f, 18f), new Color(0.7f, 0.95f, 1f, 0.35f), UiKit.Knob);
                    dot.raycastTarget = false;
                }
            }

            RectTransform card = UiKit.Image("Bölge Şablonu", area, points[0], Vector2.zero, new Vector2(330f, 320f), UiKit.CardColor).rectTransform;
            UiKit.Image("Şerit", card, Top, new Vector2(0f, -8f), new Vector2(330f, 16f), new Color(0.45f, 0.85f, 0.95f, 1f));
            Image num = UiKit.Image("Daire", card, new Vector2(0f, 1f), new Vector2(40f, -50f), new Vector2(56f, 56f), new Color(1f, 1f, 1f, 0.12f), UiKit.Knob);
            UiKit.Text("Numara", card, "1", 34, UiKit.Accent, new Vector2(0f, 1f), new Vector2(40f, -50f), new Vector2(56f, 56f), TextAnchor.MiddleCenter, true);
            UiKit.Text("Ad", card, "Bölge", 36, Color.white, Top, new Vector2(25f, -50f), new Vector2(240f, 50f), TextAnchor.MiddleLeft, true);
            UiKit.Text("Alt", card, "Açıklama", 22, UiKit.Soft, Top, new Vector2(0f, -105f), new Vector2(300f, 50f));
            RectTransform maps = UiKit.Rect("Haritalar", card, new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(300f, 140f));
            for (int j = 0; j < 2; j++)
            {
                Button m = UiKit.Button("Harita " + (j + 1), maps, "", Center, new Vector2(0f, 35f - j * 70f), new Vector2(300f, 60f), 28, new Color(0.12f, 0.26f, 0.45f, 1f));
                UiKit.Text("Ad", m.transform, "Harita", 26, Color.white, Center, new Vector2(-18f, 0f), new Vector2(240f, 50f), TextAnchor.MiddleLeft, true);
                UiKit.Image("Tik", m.transform, new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(40f, 40f), Color.white, UiKit.Art("Arayuz/Tik"));
            }
            UiKit.Image("Kilit", card, Center, new Vector2(0f, 10f), new Vector2(110f, 130f), Color.white, UiKit.Art("Arayuz/Kilit"));
            UiKit.Image("Tamam", card, new Vector2(1f, 1f), new Vector2(-30f, -46f), new Vector2(48f, 48f), Color.white, UiKit.Art("Arayuz/Tik"));

            var view = panel.gameObject.AddComponent<RegionMapView>();
            UiKit.Set(view, "menu", menu);
            UiKit.Set(view, "regionTemplate", card);
            return view;
        }

        static FreePlayView BuildFreePlay(Transform root, MenuController menu)
        {
            RectTransform panel = Panel("Serbest Maç", root, "Serbest Maç · Harita seç", menu);
            RectTransform grid = UiKit.Rect("Haritalar", panel, Center, new Vector2(0f, -40f), new Vector2(1800f, 700f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(330f, 170f);
            layout.spacing = new Vector2(24f, 24f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.childAlignment = TextAnchor.UpperCenter;
            Button card = MapCard(grid, "Harita Şablonu");
            Text message = UiKit.Text("Mesaj", panel, "", 30, new Color(1f, 0.7f, 0.6f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1400f, 50f));

            var view = panel.gameObject.AddComponent<FreePlayView>();
            UiKit.Set(view, "menu", menu);
            UiKit.Set(view, "cardTemplate", card);
            UiKit.Set(view, "message", message);
            return view;
        }

        static Button MapCard(Transform parent, string name)
        {
            Button card = UiKit.Button(name, parent, "", Center, Vector2.zero, new Vector2(330f, 170f), 30, UiKit.CardColor);
            UiKit.Image("Şerit", card.transform, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(16f, 150f), new Color(0.45f, 0.85f, 0.95f, 1f));
            UiKit.Text("Ad", card.transform, "Harita", 32, Color.white, Top, new Vector2(10f, -40f), new Vector2(290f, 50f), TextAnchor.MiddleLeft, true);
            UiKit.Text("Bölge", card.transform, "Bölge", 22, UiKit.Soft, Top, new Vector2(10f, -82f), new Vector2(290f, 34f), TextAnchor.MiddleLeft);
            UiKit.Text("Durum", card.transform, "Oyna", 26, UiKit.Accent, new Vector2(0.5f, 0f), new Vector2(10f, 30f), new Vector2(290f, 40f), TextAnchor.MiddleLeft, true);
            UiKit.Image("Kilit", card.transform, new Vector2(1f, 1f), new Vector2(-36f, -40f), new Vector2(46f, 54f), Color.white, UiKit.Art("Arayuz/Kilit"));
            return card;
        }

        static PreMatchView BuildPreMatch(Transform root, MenuController menu, AiDifficultySet difficulties)
        {
            RectTransform panel = Panel("Maç Öncesi", root, null, menu);
            Text mode = UiKit.Text("Mod", panel, "Hikaye", 30, UiKit.Soft, Top, new Vector2(0f, -60f), new Vector2(1200f, 40f));
            Text mapName = UiKit.Text("Harita Adı", panel, "Harita", 70, UiKit.Accent, Top, new Vector2(0f, -120f), new Vector2(1400f, 90f), TextAnchor.MiddleCenter, true);
            UiKit.Shade(mapName, 4f);
            Text intro = UiKit.Text("Harita Sözü", panel, "...", 30, Color.white, Top, new Vector2(0f, -185f), new Vector2(1400f, 50f));

            UiKit.Text("Kaptan Başlığı", panel, "Kaptanını seç", 38, Color.white, Top, new Vector2(-260f, -260f), new Vector2(1000f, 50f), TextAnchor.MiddleLeft, true);
            RectTransform captains = UiKit.Rect("Kaptanlar", panel, Top, new Vector2(-170f, -480f), new Vector2(1440f, 360f));
            var h = captains.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = false;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            Button captain = UiKit.Button("Kaptan Şablonu", captains, "", Center, Vector2.zero, new Vector2(460f, 350f), 30, UiKit.CardColor);
            UiKit.Image("Seçili", captain.transform, Center, Vector2.zero, new Vector2(476f, 366f), new Color(1f, 0.86f, 0.45f, 0.9f)).transform.SetAsFirstSibling();
            UiKit.Image("Şerit", captain.transform, Top, new Vector2(0f, -8f), new Vector2(460f, 16f), Color.white);
            UiKit.Image("Amblem", captain.transform, new Vector2(0f, 1f), new Vector2(80f, -90f), new Vector2(120f, 120f), Color.white, UiKit.Art("Kaptan/Nur"));
            UiKit.Text("Ad", captain.transform, "Kaptan", 36, Color.white, Top, new Vector2(70f, -70f), new Vector2(290f, 50f), TextAnchor.MiddleLeft, true);
            UiKit.Text("Unvan", captain.transform, "Unvan", 24, UiKit.Accent, Top, new Vector2(70f, -112f), new Vector2(290f, 36f), TextAnchor.MiddleLeft);
            UiKit.Text("Pasif", captain.transform, "Pasif", 24, UiKit.Soft, Top, new Vector2(0f, -200f), new Vector2(420f, 60f), TextAnchor.UpperLeft);
            UiKit.Text("Yetenek", captain.transform, "Yetenek", 24, Color.white, Top, new Vector2(0f, -275f), new Vector2(420f, 90f), TextAnchor.UpperLeft);

            UiKit.Text("Zorluk Başlığı", panel, "Rakip: Amiral Mürekkep", 34, Color.white, new Vector2(0.5f, 0f), new Vector2(-260f, 260f), new Vector2(1000f, 50f), TextAnchor.MiddleLeft, true);
            RectTransform diffs = UiKit.Rect("Zorluklar", panel, new Vector2(0.5f, 0f), new Vector2(-170f, 190f), new Vector2(1440f, 80f));
            var hd = diffs.gameObject.AddComponent<HorizontalLayoutGroup>();
            hd.spacing = 20f;
            hd.childAlignment = TextAnchor.MiddleLeft;
            hd.childControlWidth = hd.childControlHeight = false;
            hd.childForceExpandWidth = hd.childForceExpandHeight = false;
            Button diff = UiKit.Button("Zorluk Şablonu", diffs, "Normal", Center, Vector2.zero, new Vector2(240f, 72f), 30);

            SkinPreview preview = BuildSkinPreview(panel, new Vector2(0.88f, 0.62f), Vector2.zero, 1.6f);
            Button start = UiKit.Button("Başla", panel, "HAZIRLIK  ›", new Vector2(1f, 0f), new Vector2(-230f, 120f), new Vector2(340f, 100f), 46);

            var view = panel.gameObject.AddComponent<PreMatchView>();
            UiKit.Set(view, "menu", menu);
            UiKit.Set(view, "difficulties", difficulties);
            UiKit.Set(view, "mapName", mapName);
            UiKit.Set(view, "mapIntro", intro);
            UiKit.Set(view, "modeLabel", mode);
            UiKit.Set(view, "captainTemplate", captain);
            UiKit.Set(view, "difficultyTemplate", diff);
            UiKit.Set(view, "startButton", start);
            UiKit.Set(view, "skinPreview", preview);
            return view;
        }

        // Sol üst köşesi (x, y) ve boyutu verilen kutunun, sol üst çapaya göre merkez konumu
        static Vector2 TL(float x, float y, float w, float h) => new Vector2(x + w * 0.5f, -(y + h * 0.5f));

        static Image NativeArt(string name, Transform parent, Vector2 center, string art)
        {
            Sprite sprite = UiKit.Art(art);
            Vector2 size = sprite != null ? sprite.rect.size : new Vector2(100f, 100f);
            Image image = UiKit.Image(name, parent, TopLeft, center, size, Color.white, sprite);
            image.raycastTarget = false;
            return image;
        }

        static LoadoutView BuildLoadout(Transform root, MenuController menu)
        {
            RectTransform panel = Panel("Hazırlık", root, "", menu, false);
            panel.GetComponent<Image>().color = new Color(0.01f, 0.05f, 0.09f, 0.5f);

            Text kicker = UiKit.Text("Üst Başlık", panel, UiKit.Spaced("MAÇ ÖNCESİ HAZIRLIK"), 22, UiKit.Mint, TopLeft, TL(86f, 54f, 900f, 30f), new Vector2(900f, 30f), TextAnchor.MiddleLeft);
            kicker.font = UiKit.HeadFont;
            Text title = UiKit.Title("Başlık", panel, "STRATEJİNİ SEÇ", 92, UiKit.Cream, TopLeft, TL(80f, 80f, 1000f, 100f), new Vector2(1000f, 100f));
            UiKit.Shade(title, 4f);
            Text summary = UiKit.Text("Özet", panel, "HARİTA · MOD · KAPTAN", 20, new Color(0.80f, 0.90f, 0.92f, 0.9f), TopLeft, TL(88f, 180f, 1200f, 28f), new Vector2(1200f, 28f), TextAnchor.MiddleLeft);
            summary.font = UiKit.HeadFont;
            Button back = UiKit.Button("Geri", panel, "‹  GERİ", TopRight, new Vector2(-420f, -60f), new Vector2(170f, 66f), 30);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(back.onClick, menu.Back);

            // ---- Strateji kartları
            RectTransform strategies = UiKit.Rect("Stratejiler", panel, TopLeft, TL(86f, 224f, 1748f, 196f), new Vector2(1748f, 196f));
            var row = strategies.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 22f;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.childAlignment = TextAnchor.MiddleLeft;
            Image sImage = UiKit.Sliced("Strateji Şablonu", strategies, TopLeft, Vector2.zero, new Vector2(420f, 196f), "Arayuz/Kart");
            var sButton = sImage.gameObject.AddComponent<Button>();
            ColorBlock sc = sButton.colors;
            sc.highlightedColor = new Color(1.15f, 1.2f, 1.2f, 1f);
            sButton.colors = sc;
            Image sSel = UiKit.Sliced("Seçili", sImage.transform, Center, Vector2.zero, Vector2.zero, "Arayuz/KartSecili");
            sSel.rectTransform.anchorMin = Vector2.zero;
            sSel.rectTransform.anchorMax = Vector2.one;
            sSel.rectTransform.sizeDelta = Vector2.zero;
            sSel.raycastTarget = false;
            Image sDisk = UiKit.Image("Simge", sImage.transform, TopLeft, new Vector2(66f, -62f), new Vector2(92f, 92f), Color.white, UiKit.Art("Arayuz/IkonDaire"));
            sDisk.raycastTarget = false;
            Image sIcon = UiKit.Image("İkon", sDisk.transform, Center, Vector2.zero, new Vector2(70f, 70f), Color.white, UiKit.Art("Arayuz/Kabarcik"));
            sIcon.raycastTarget = false;
            UiKit.Title("Ad", sImage.transform, "HÜCUM", 36, UiKit.Cream, TopLeft, TL(126f, 18f, 280f, 40f), new Vector2(280f, 40f), TextAnchor.MiddleLeft);
            Text motto = UiKit.Text("Slogan", sImage.transform, "Slogan", 17, UiKit.Mint, TopLeft, TL(126f, 60f, 280f, 44f), new Vector2(280f, 44f), TextAnchor.UpperLeft, true);
            motto.lineSpacing = 0.95f;
            Text sInfo = UiKit.Text("Açıklama", sImage.transform, "Açıklama", 15, new Color(0.80f, 0.90f, 0.92f, 1f), TopLeft, TL(22f, 116f, 382f, 70f), new Vector2(382f, 70f), TextAnchor.UpperLeft);
            sInfo.lineSpacing = 0.95f;

            // ---- Yapı kartları
            Image pool = UiKit.Sliced("Yapı Kartları", panel, TopLeft, TL(86f, 444f, 1226f, 562f), new Vector2(1226f, 562f), "Arayuz/Panel");
            UiKit.Title("Başlık", pool.transform, "YAPI KARTLARI", 30, UiKit.Cream, TopLeft, TL(28f, 20f, 400f, 36f), new Vector2(400f, 36f), TextAnchor.MiddleLeft, true);
            Text poolHint = UiKit.Text("İpucu", pool.transform, "Desteye eklemek ya da çıkarmak için karta tıkla", 16, UiKit.Mint, TopLeft, TL(300f, 24f, 900f, 30f), new Vector2(900f, 30f), TextAnchor.MiddleRight);
            poolHint.font = UiKit.HeadFont;
            RectTransform grid = UiKit.Rect("Izgara", pool.transform, TopLeft, TL(16f, 66f, 1194f, 484f), new Vector2(1194f, 484f));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(290f, 112f);
            g.spacing = new Vector2(11.3f, 12f);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 4;
            Image bImage = UiKit.Sliced("Yapı Şablonu", grid, TopLeft, Vector2.zero, new Vector2(290f, 112f), "Arayuz/Kart");
            var bButton = bImage.gameObject.AddComponent<Button>();
            ColorBlock bc = bButton.colors;
            bc.highlightedColor = new Color(1.15f, 1.2f, 1.2f, 1f);
            bButton.colors = bc;
            bImage.gameObject.AddComponent<CanvasGroup>();
            Image bSel = UiKit.Sliced("Seçili", bImage.transform, Center, Vector2.zero, Vector2.zero, "Arayuz/KartSecili");
            bSel.rectTransform.anchorMin = Vector2.zero;
            bSel.rectTransform.anchorMax = Vector2.one;
            bSel.rectTransform.sizeDelta = Vector2.zero;
            bSel.raycastTarget = false;
            Image bDisk = UiKit.Image("Simge", bImage.transform, TopLeft, new Vector2(50f, -56f), new Vector2(74f, 74f), Color.white, UiKit.Art("Arayuz/IkonDaire"));
            bDisk.raycastTarget = false;
            Image bIcon = UiKit.Image("İkon", bDisk.transform, Center, Vector2.zero, new Vector2(60f, 60f), Color.white, UiKit.Art("Arayuz/Kabarcik"));
            bIcon.raycastTarget = false;
            Image tick = UiKit.Image("Tik", bImage.transform, TopLeft, new Vector2(22f, -24f), new Vector2(34f, 34f), Color.white, UiKit.Art("Arayuz/Tik"));
            tick.raycastTarget = false;
            Text bName = UiKit.Text("Ad", bImage.transform, "Yapı", 18, UiKit.Cream, TopLeft, TL(96f, 10f, 186f, 24f), new Vector2(186f, 24f), TextAnchor.MiddleLeft, true);
            bName.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text kind = UiKit.Text("Tür", bImage.transform, "SALDIRI", 13, Color.white, TopLeft, TL(96f, 33f, 120f, 18f), new Vector2(120f, 18f), TextAnchor.MiddleLeft);
            kind.font = UiKit.HeadFont;
            Text bInfo = UiKit.Text("Açıklama", bImage.transform, "Açıklama", 13, new Color(0.80f, 0.90f, 0.92f, 1f), TopLeft, TL(96f, 52f, 186f, 54f), new Vector2(186f, 54f), TextAnchor.UpperLeft);
            bInfo.lineSpacing = 0.9f;
            UiKit.Text("Fiyat", bImage.transform, "25 inci", 14, UiKit.Accent, TopLeft, TL(196f, 33f, 86f, 18f), new Vector2(86f, 18f), TextAnchor.MiddleRight, true);

            // ---- Deste
            Image deck = UiKit.Sliced("Deste", panel, TopLeft, TL(1334f, 444f, 500f, 562f), new Vector2(500f, 562f), "Arayuz/Panel");
            UiKit.Title("Başlık", deck.transform, "DESTEN", 30, UiKit.Cream, TopLeft, TL(28f, 20f, 200f, 36f), new Vector2(200f, 36f), TextAnchor.MiddleLeft, true);
            Text count = UiKit.Title("Sayı", deck.transform, "8 / 8", 34, UiKit.Accent, TopLeft, TL(272f, 18f, 200f, 40f), new Vector2(200f, 40f), TextAnchor.MiddleRight, true);
            RectTransform rows = UiKit.Rect("Satırlar", deck.transform, TopLeft, TL(20f, 66f, 460f, 344f), new Vector2(460f, 344f));
            var v = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 4f;
            v.childControlWidth = v.childControlHeight = false;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            Image rowImage = UiKit.Image("Satır Şablonu", rows, TopLeft, Vector2.zero, new Vector2(460f, 39f), new Color(0.1f, 0.25f, 0.3f, 0.7f));
            var rowButton = rowImage.gameObject.AddComponent<Button>();
            ColorBlock rc = rowButton.colors;
            rc.highlightedColor = new Color(1.4f, 1.3f, 1.3f, 1f);
            rowButton.colors = rc;
            Image rowIcon = UiKit.Image("Simge", rowImage.transform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(34f, 34f), Color.white, UiKit.Art("Arayuz/Kabarcik"));
            rowIcon.raycastTarget = false;
            UiKit.Text("Ad", rowImage.transform, "Yapı", 18, UiKit.Cream, new Vector2(0f, 0.5f), new Vector2(170f, 0f), new Vector2(230f, 30f), TextAnchor.MiddleLeft, true);
            Text rowKind = UiKit.Text("Tür", rowImage.transform, "Saldırı", 15, Color.white, new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(120f, 30f), TextAnchor.MiddleRight);
            rowKind.font = UiKit.HeadFont;
            Text warn = UiKit.Text("Uyarı", deck.transform, "Hazırsın, kaptan!", 17, new Color(0.62f, 1f, 0.78f, 1f), TopLeft, TL(24f, 418f, 452f, 30f), new Vector2(452f, 30f), TextAnchor.MiddleCenter, true);
            Button reset = UiKit.Button("Öneri", deck.transform, "ÖNERİYE DÖN", TopLeft, TL(24f, 458f, 150f, 80f), new Vector2(150f, 80f), 22);
            Button go = UiKit.Button("Savaşa Başla", deck.transform, "SAVAŞA BAŞLA  ›", TopLeft, TL(186f, 458f, 290f, 80f), new Vector2(290f, 80f), 34);

            Text footer = UiKit.Text("Alt Yazı", panel, UiKit.Spaced("STRATEJİ • DESTE • SAVAŞ"), 16, new Color(0.55f, 0.88f, 0.80f, 0.75f), TopLeft, TL(86f, 1030f, 1000f, 26f), new Vector2(1000f, 26f), TextAnchor.MiddleLeft);
            footer.font = UiKit.HeadFont;

            var view = panel.gameObject.AddComponent<LoadoutView>();
            UiKit.Set(view, "menu", menu);
            UiKit.Set(view, "summary", summary);
            UiKit.Set(view, "strategyTemplate", sButton);
            UiKit.Set(view, "buildingTemplate", bButton);
            UiKit.Set(view, "deckRowTemplate", rowImage.rectTransform);
            UiKit.Set(view, "deckCount", count);
            UiKit.Set(view, "warning", warn);
            UiKit.Set(view, "startButton", go);
            UiKit.Set(view, "resetButton", reset);
            return view;
        }

        static ShopView BuildShop(Transform root, MenuController menu)
        {
            RectTransform panel = Panel("Mağaza", root, "", menu, false);
            panel.GetComponent<Image>().color = new Color(0.01f, 0.05f, 0.09f, 0.32f);

            // Başlık
            Text kicker = UiKit.Text("Üst Başlık", panel, UiKit.Spaced("DERİNLİKLERİN EN ESKİ DÜKKÂNI"), 22, UiKit.Mint, TopLeft, TL(86f, 64f, 900f, 30f), new Vector2(900f, 30f), TextAnchor.MiddleLeft);
            kicker.font = UiKit.HeadFont;
            Text title = UiKit.Title("Başlık", panel, "BATIK PAZARI", 100, UiKit.Cream, TopLeft, TL(80f, 92f, 900f, 110f), new Vector2(900f, 110f));
            UiKit.Shade(title, 4f);
            Button back = UiKit.Button("Geri", panel, "‹  GERİ", TopRight, new Vector2(-420f, -60f), new Vector2(170f, 66f), 30);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(back.onClick, menu.Back);

            // ---- Sol: Bugünün Ganimeti
            Image loot = UiKit.Sliced("Ganimet", panel, TopLeft, TL(90f, 254f, 430f, 640f), new Vector2(430f, 640f), "Arayuz/Panel");
            UiKit.Title("Başlık", loot.transform, "BUGÜNÜN GANİMETİ", 34, UiKit.Cream, TopLeft, TL(34f, 28f, 370f, 40f), new Vector2(370f, 40f), TextAnchor.MiddleLeft, true);
            Text lootSub = UiKit.Text("Alt Başlık", loot.transform, UiKit.Spaced("ESKİDEN KALMA, DENİZDE İŞE YARAR"), 15, UiKit.Mint, TopLeft, TL(34f, 70f, 380f, 24f), new Vector2(380f, 24f), TextAnchor.MiddleLeft);
            lootSub.font = UiKit.HeadFont;

            RectTransform viewport = UiKit.Rect("Liste", loot.transform, TopLeft, TL(18f, 108f, 394f, 514f), new Vector2(394f, 514f));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = UiKit.Rect("İçerik", viewport, TopLeft, Vector2.zero, new Vector2(394f, 100f));
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 100f);
            var list = content.gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 10f;
            list.padding = new RectOffset(4, 4, 2, 10);
            list.childControlWidth = list.childControlHeight = true;
            list.childForceExpandWidth = true;
            list.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            Text section = UiKit.Text("Ara Başlık", content, "BÖLÜM", 20, UiKit.Mint, TopLeft, Vector2.zero, new Vector2(380f, 34f), TextAnchor.LowerLeft);
            section.font = UiKit.HeadFont;
            section.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;

            Image cardImage = UiKit.Sliced("Kart Şablonu", content, TopLeft, Vector2.zero, new Vector2(380f, 116f), "Arayuz/Kart");
            var card = cardImage.gameObject.AddComponent<Button>();
            ColorBlock colors = card.colors;
            colors.highlightedColor = new Color(1.15f, 1.2f, 1.2f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.75f);
            card.colors = colors;
            cardImage.gameObject.AddComponent<LayoutElement>().preferredHeight = 116f;
            Image chosen = UiKit.Sliced("Seçili", cardImage.transform, Center, Vector2.zero, Vector2.zero, "Arayuz/KartSecili");
            chosen.rectTransform.anchorMin = Vector2.zero;
            chosen.rectTransform.anchorMax = Vector2.one;
            chosen.rectTransform.sizeDelta = Vector2.zero;
            chosen.raycastTarget = false;
            Image disk = UiKit.Image("Simge", cardImage.transform, new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(82f, 82f), new Color(0.78f, 0.62f, 0.42f, 1f), UiKit.Art("Arayuz/IkonDaire"));
            disk.raycastTarget = false;
            SkinPreview cardPreview = BuildSkinPreview(disk.transform, Center, new Vector2(4f, 0f), 0.27f);
            cardPreview.name = "Önizleme";
            Image scrollIcon = UiKit.Image("Rulo", disk.transform, Center, Vector2.zero, new Vector2(66f, 66f), Color.white, UiKit.Art("Arayuz/HaritaRulosu"));
            scrollIcon.raycastTarget = false;
            Text cardName = UiKit.Text("Ad", cardImage.transform, "Ad", 23, UiKit.Cream, TopLeft, TL(112f, 14f, 258f, 30f), new Vector2(258f, 30f), TextAnchor.MiddleLeft, true);
            cardName.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text cardInfo = UiKit.Text("Açıklama", cardImage.transform, "Açıklama", 15, new Color(0.80f, 0.90f, 0.92f, 1f), TopLeft, TL(112f, 44f, 258f, 40f), new Vector2(258f, 40f), TextAnchor.UpperLeft);
            cardInfo.lineSpacing = 0.95f;
            UiKit.Text("Durum", cardImage.transform, "100 altın", 18, UiKit.Accent, TopLeft, TL(112f, 84f, 258f, 24f), new Vector2(258f, 24f), TextAnchor.MiddleLeft, true);

            // ---- Orta: tente, tezgâh, tabela, raf
            NativeArt("Tezgâh", panel, new Vector2(978f, -552f), "Pazar/Tezgah");
            NativeArt("Tente", panel, new Vector2(978f, -250f), "Pazar/Tente");
            Image sign = NativeArt("Tabela", panel, new Vector2(978f, -338f), "Pazar/Tabela");
            Text signText = UiKit.Title("Yazı", sign.transform, "BAY YENGEÇ'İN YERİ", 36, new Color(0.36f, 0.22f, 0.15f, 1f), Center, new Vector2(0f, 1f), new Vector2(360f, 60f), TextAnchor.MiddleCenter, true);
            signText.raycastTarget = false;

            RectTransform shelf = UiKit.Rect("Raf", panel, TopLeft, new Vector2(978f, -568f), new Vector2(10f, 10f));
            Image slotImage = UiKit.Image("Raf Şablonu", shelf, Center, Vector2.zero, new Vector2(156f, 118f), new Color(1f, 1f, 1f, 0f));
            var slot = slotImage.gameObject.AddComponent<Button>();
            slot.transition = Selectable.Transition.None;
            Image glow = UiKit.Image("Işık", slotImage.transform, Center, new Vector2(0f, 4f), new Vector2(180f, 180f), Color.white, UiKit.Art("Pazar/Vitrin"));
            glow.raycastTarget = false;
            SkinPreview shelfPreview = BuildSkinPreview(slotImage.transform, Center, new Vector2(4f, 2f), 0.46f);
            shelfPreview.name = "Önizleme";
            Image tag = UiKit.Image("Etiket", slotImage.transform, Center, new Vector2(40f, -74f), new Vector2(80f, 68f), Color.white, UiKit.Art("Pazar/Etiket"));
            tag.raycastTarget = false;
            UiKit.Text("Durum", tag.transform, "150", 17, UiKit.Ink, Center, new Vector2(0f, -6f), new Vector2(80f, 30f), TextAnchor.MiddleCenter, true);

            // ---- Sağ: dükkâncı ve konuşma balonu
            Vector2 crab = new Vector2(1592f, -566f);
            NativeArt("Bay Yengeç", panel, crab, "Pazar/BayYengec");
            Text hat = UiKit.Title("Şapka Yazısı", panel, "ANTİKA", 21, new Color(0.40f, 0.24f, 0.14f, 1f), TopLeft, crab + new Vector2(0f, 1.27f * 128f), new Vector2(140f, 24f), TextAnchor.MiddleCenter, true);
            hat.raycastTarget = false;
            Text apron = UiKit.Title("Önlük Yazısı", panel, "B. YENGEÇ", 24, UiKit.Cream, TopLeft, crab + new Vector2(0f, -0.72f * 128f), new Vector2(140f, 28f), TextAnchor.MiddleCenter, true);
            apron.raycastTarget = false;
            // Yengeç kendi tezgâhının arkasında durur
            NativeArt("Yengeç Tezgâhı", panel, crab + new Vector2(0f, -150f), "Pazar/Tezgah On");
            Text counterSign = UiKit.Title("Tezgâh Yazısı", panel, "ANTİKA", 26, new Color(0.36f, 0.22f, 0.15f, 1f), TopLeft, crab + new Vector2(0f, -149f), new Vector2(170f, 32f), TextAnchor.MiddleCenter, true);
            counterSign.raycastTarget = false;

            Image tail = UiKit.Image("Balon Kuyruğu", panel, TopLeft, new Vector2(1600f, -812f), new Vector2(77f, 51f), Color.white, UiKit.Art("Arayuz/BalonKuyrugu"));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            tail.raycastTarget = false;
            Image bubble = UiKit.Sliced("Konuşma Balonu", panel, TopLeft, new Vector2(1680f, -896f), new Vector2(430f, 150f), "Arayuz/Balon");
            bubble.raycastTarget = false;
            tail.transform.SetAsLastSibling();
            Text speech = UiKit.Text("Söz", bubble.transform, "“Her şeyin bir hikâyesi,\nher hikâyenin bir fiyatı var!”", 22, UiKit.Ink, Center, Vector2.zero, new Vector2(390f, 120f), TextAnchor.MiddleCenter, true);
            speech.lineSpacing = 1.05f;

            Text footer = UiKit.Text("Alt Yazı", panel, UiKit.Spaced("DERİNLİK SEVİYESİ • KIYI PAZARI • ALIŞVERİŞ"), 16, new Color(0.55f, 0.88f, 0.80f, 0.75f), TopLeft, TL(86f, 1016f, 1000f, 26f), new Vector2(1000f, 26f), TextAnchor.MiddleLeft);
            footer.font = UiKit.HeadFont;

            var view = panel.gameObject.AddComponent<ShopView>();
            UiKit.Set(view, "menu", menu);
            UiKit.Set(view, "cardTemplate", card);
            UiKit.Set(view, "sectionTemplate", section);
            UiKit.Set(view, "shelfTemplate", slot);
            UiKit.Set(view, "speech", speech);
            return view;
        }

        static HowToPlayView BuildHowTo(Transform root, MenuController menu)
        {
            RectTransform panel = Panel("Nasıl Oynanır", root, "Nasıl Oynanır", menu);
            Image card = UiKit.Image("Sayfa", panel, Center, new Vector2(0f, -30f), new Vector2(1500f, 700f), UiKit.PanelColor);
            Text title = UiKit.Text("Sayfa Başlığı", card.transform, "Başlık", 50, UiKit.Accent, Top, new Vector2(-180f, -60f), new Vector2(1080f, 70f), TextAnchor.MiddleLeft, true);
            Text body = UiKit.Text("Metin", card.transform, "", 30, Color.white, Top, new Vector2(-180f, -350f), new Vector2(1080f, 520f), TextAnchor.UpperLeft);
            body.lineSpacing = 1.15f;
            Image picture = UiKit.Image("Resim", card.transform, new Vector2(1f, 0.5f), new Vector2(-200f, 20f), new Vector2(300f, 300f), Color.white, UiKit.Art("Kaptan/Nur"));
            Text page = UiKit.Text("Sayfa No", card.transform, "1 / 5", 28, UiKit.Soft, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(200f, 40f));
            Button prev = UiKit.Button("Önceki", card.transform, "‹", new Vector2(0.5f, 0f), new Vector2(-170f, 45f), new Vector2(90f, 64f), 44);
            Button next = UiKit.Button("Sonraki", card.transform, "›", new Vector2(0.5f, 0f), new Vector2(170f, 45f), new Vector2(90f, 64f), 44);

            var view = panel.gameObject.AddComponent<HowToPlayView>();
            UiKit.Set(view, "title", title);
            UiKit.Set(view, "body", body);
            UiKit.Set(view, "picture", picture);
            UiKit.Set(view, "pageLabel", page);
            UiKit.Set(view, "previous", prev);
            UiKit.Set(view, "next", next);

            var so = new SerializedObject(view);
            SerializedProperty pages = so.FindProperty("pages");
            string[,] content =
            {
                { "Amaç", "Rakibin <b>Batık Kale</b>'sini yık, kendi kaleni koru.\n\nDenizaltınla üssünü kurarsın; kuleler kurar, onlarla ateş edersin. Mermiler kumu oyar: altı boşalan yapı düşer, kayar ya da devrilir.\n\nKale yıkılınca maç biter. Kazanınca <b>altın</b> kazanırsın; altınla mağazadan denizaltı görünümleri ve haritalar alınır.", "Arayuz/Altin" },
                { "Hareket ve inşa", "<b>WASD</b> ya da oklar: denizaltıyı yüzdür.\n<b>1–4</b>: alttaki yuvarlak menüden kategori aç (Ekonomi, Savunma, Saldırı, Destek), sonra yapının numarasına bas ya da tıkla.\n<b>Tab</b> basılı: çark açılır; fareyi kategoriye, sonra yapıya it, bırak.\n<b>Boşluk</b>: denizaltının altına kur.\n\nYapılar yalnızca kendi etki alanının içine kurulur. Yüzen Kabarcık suda süzülür ve alanı genişletir.", "Ciftlik/Inci" },
                { "Atış", "Bir kulenin yanına yüz: kule senindir.\n<b>Sol tık basılı</b>: güç toplar, bırakınca ateş eder. Nişan çizgisi yolu gösterir.\n\nAkıntı mermiyi iter; suyun direnci yavaşlatır. Ağır mermiler daha az savrulur.\n\nMaçtan önce Hazırlık ekranında stratejini ve en fazla 8 yapılık desteni seçersin; destedeki silahlar açık başlar. Cephanelikte (<b>C</b>) Bay Yengeç onları güçlendirir.", "Silah/Rampa" },
                { "Savunma", "<b>E</b>: Savuştur — mermi denizaltına çok yaklaştığında tam zamanında bas, geri yollar.\n<b>Q</b> basılı: Onar — yanındaki yapıyı onarır (onarırken ateş ve inşa yok).\n<b>G</b>: Kalkan — yanındaki baloncuk kubbesini büyütür ve doldurur.\n<b>F</b>: Yükselt — yanındaki yapıyı güçlendirir.\n\nDenizanalarına değme: şok olursun!", "Yaratik/Denizanasi" },
                { "Kaptanlar", "Her maçtan önce bir kaptan seç.\n\n<b>Kaptan Nur</b> — İnci Tüccarı: daha çok inci, V ile İnci Yağmuru.\n<b>Kaptan Tayfun</b> — Topçu Ustası: daha sert atışlar, V ile Ateş Fırtınası.\n<b>Kaptan Deniz</b> — Kabuk Bekçisi: hızlı denizaltı, V ile Mercan Zırhı.\n\n<b>V</b>: kaptan yeteneği (dolunca).", "Kaptan/Tayfun" }
            };
            pages.arraySize = content.GetLength(0);
            for (int i = 0; i < content.GetLength(0); i++)
            {
                SerializedProperty p = pages.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("title").stringValue = content[i, 0];
                p.FindPropertyRelative("body").stringValue = content[i, 1];
                p.FindPropertyRelative("picture").objectReferenceValue = UiKit.Art(content[i, 2]);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static SettingsView BuildSettings(Transform root, MenuController menu)
        {
            RectTransform panel = Panel("Ayarlar", root, "Ayarlar", menu);
            Image card = UiKit.Image("Kart", panel, Center, new Vector2(0f, -30f), new Vector2(1000f, 640f), UiKit.PanelColor);
            string[] sliders = { "Ana ses", "Müzik", "Efektler" };
            var made = new Slider[3];
            for (int i = 0; i < 3; i++)
            {
                UiKit.Text(sliders[i] + " Yazısı", card.transform, sliders[i], 34, Color.white, Top, new Vector2(-260f, -80f - i * 95f), new Vector2(380f, 50f), TextAnchor.MiddleLeft);
                made[i] = UiKit.Slider(sliders[i], card.transform, Top, new Vector2(170f, -80f - i * 95f), new Vector2(480f, 40f));
            }
            UiKit.Text("Sarsıntı Yazısı", card.transform, "Ekran sarsıntısı", 34, Color.white, Top, new Vector2(-260f, -370f), new Vector2(380f, 50f), TextAnchor.MiddleLeft);
            Toggle shake = UiKit.Toggle("Ekran sarsıntısı", card.transform, Top, new Vector2(-40f, -370f));
            UiKit.Text("Tam Ekran Yazısı", card.transform, "Tam ekran", 34, Color.white, Top, new Vector2(-260f, -455f), new Vector2(380f, 50f), TextAnchor.MiddleLeft);
            Toggle full = UiKit.Toggle("Tam ekran", card.transform, Top, new Vector2(-40f, -455f));
            Button reset = UiKit.Button("Sıfırla", card.transform, "İlerlemeyi sıfırla", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(440f, 70f), 30, new Color(0.45f, 0.14f, 0.16f, 0.95f));

            var view = panel.gameObject.AddComponent<SettingsView>();
            UiKit.Set(view, "master", made[0]);
            UiKit.Set(view, "music", made[1]);
            UiKit.Set(view, "sfx", made[2]);
            UiKit.Set(view, "shake", shake);
            UiKit.Set(view, "fullscreen", full);
            UiKit.Set(view, "resetProgress", reset);
            UiKit.Set(view, "resetLabel", reset.transform.Find("Ad").GetComponent<Text>());
            return view;
        }

        // ---------------- Denizaltı önizlemesi ----------------

        static SkinPreview BuildSkinPreview(Transform parent, Vector2 anchor, Vector2 position, float scale)
        {
            RectTransform root = UiKit.Rect("Denizaltı Önizlemesi", parent, anchor, position, new Vector2(10f, 10f));
            string[] layers = { "Pervane", "Kontur", "Govde", "Isik", "Kule", "Periskop", "LombozKontur", "Lomboz" };
            var images = new Dictionary<string, Image>();
            foreach (string layer in layers)
            {
                Sprite sprite = UiKit.Art("Denizalti/" + layer);
                if (sprite == null) continue;
                Vector2 size = sprite.rect.size * scale;
                RectTransform rt = UiKit.Rect(layer, root, Center, Vector2.zero, size);
                rt.pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
                rt.anchoredPosition = layer == "Pervane" ? new Vector2(-0.9f, 0f) * 128f * scale : Vector2.zero;
                var image = rt.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.raycastTarget = false;
                images[layer] = image;
            }
            if (images.TryGetValue("Pervane", out Image prop)) prop.gameObject.AddComponent<PropellerSpinUi>();
            var preview = root.gameObject.AddComponent<SkinPreview>();
            UiKit.Set(preview, "outline", images.ContainsKey("Kontur") ? images["Kontur"] : null);
            UiKit.Set(preview, "hull", images.ContainsKey("Govde") ? images["Govde"] : null);
            UiKit.Set(preview, "hullLight", images.ContainsKey("Isik") ? images["Isik"] : null);
            UiKit.Set(preview, "tower", images.ContainsKey("Kule") ? images["Kule"] : null);
            UiKit.Set(preview, "periscope", images.ContainsKey("Periskop") ? images["Periskop"] : null);
            UiKit.Set(preview, "portholeRim", images.ContainsKey("LombozKontur") ? images["LombozKontur"] : null);
            UiKit.Set(preview, "porthole", images.ContainsKey("Lomboz") ? images["Lomboz"] : null);
            UiKit.Set(preview, "propeller", images.ContainsKey("Pervane") ? images["Pervane"] : null);
            return preview;
        }
    }
}
