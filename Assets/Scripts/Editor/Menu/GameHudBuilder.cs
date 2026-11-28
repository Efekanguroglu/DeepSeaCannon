using CannonDeepSea.Buildings;
using CannonDeepSea.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// Oyun sahnesinin arayüzünü yeniler: alttaki uzun inşa çubuğunun yerine ortada küçük,
    /// yuvarlak kategorili yapı menüsü; ipucu satırı sol alta; yazı tipleri; Tab çarkının ölçüleri.
    /// Menü: Cannon DeepSea > Sahneler > Oyun Arayüzünü Yenile (oyun sahnesi açıkken).
    /// </summary>
    public static class GameHudBuilder
    {
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2[] CategorySlots = { new Vector2(-165f, 0f), new Vector2(-55f, 0f), new Vector2(55f, 0f), new Vector2(165f, 0f) };

        [MenuItem("Cannon DeepSea/Sahneler/Oyun Arayüzünü Yenile")]
        public static void Build()
        {
            GameObject canvas = GameObject.Find("Arayüz");
            GameObject player = GameObject.Find("Denizaltı (Oyuncu)");
            if (canvas == null || player == null)
            {
                Debug.LogError("Oyun sahnesi açık olmalı (Arayüz ve Denizaltı (Oyuncu) bulunamadı).");
                return;
            }
            var controller = player.GetComponent<BuildController>();

            Remove(canvas.transform, "İnşa Çubuğu");
            Remove(canvas.transform, "Yapı Menüsü");
            BuildDock(canvas.transform, controller);
            PlaceHint(canvas.transform);
            TuneRadial(canvas.transform);
            BuildArmory(canvas.transform);
            BuildCurrent(canvas.transform);
            ApplyFonts(SceneManager.GetActiveScene());

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Oyun arayüzü yenilendi: yuvarlak yapı menüsü kuruldu.");
        }

        static void Remove(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        static void BuildDock(Transform canvas, BuildController controller)
        {
            RectTransform root = UiKit.Rect("Yapı Menüsü", canvas, Bottom, new Vector2(0f, 84f), new Vector2(480f, 130f));
            root.SetSiblingIndex(Mathf.Max(0, canvas.Find("İpucu") != null ? canvas.Find("İpucu").GetSiblingIndex() : 0));
            Image bed = UiKit.Sliced("Altlık", root, Center, new Vector2(0f, -6f), new Vector2(470f, 120f), "Arayuz/Panel");
            bed.color = new Color(1f, 1f, 1f, 0.82f);
            bed.raycastTarget = false;

            var buttons = new RectTransform[4];
            for (int c = 0; c < 4; c++)
            {
                BuildCategory category = BuildCategories.All[c];
                Image disk = UiKit.Image("Kategori " + BuildCategories.Name(category), root, Center, CategorySlots[c] + new Vector2(0f, 10f), new Vector2(86f, 86f),
                    new Color(0.07f, 0.19f, 0.24f, 0.96f), UiKit.Art("Arayuz/IkonDaire"));
                var button = disk.gameObject.AddComponent<Button>();
                ColorBlock colors = button.colors;
                colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
                colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                button.colors = colors;

                Image ring = UiKit.Image("Halka", disk.transform, Center, Vector2.zero, new Vector2(96f, 96f), BuildCategories.Color(category), UiKit.Art("Arayuz/Kabarcik"));
                ring.raycastTarget = false;
                Image icon = UiKit.Image("Simge", disk.transform, Center, new Vector2(0f, 2f), new Vector2(58f, 58f), Color.white, UiKit.Art("Arayuz/Kabarcik"));
                icon.raycastTarget = false;
                Text label = UiKit.Text("Ad", disk.transform, BuildCategories.Name(category), 19, UiKit.Cream, Center, new Vector2(0f, -56f), new Vector2(120f, 26f));
                label.font = UiKit.HeadFont;
                UiKit.Shade(label, 2f);
                Text key = UiKit.Text("Tus", disk.transform, (c + 1).ToString(), 18, UiKit.Mint, Center, new Vector2(-34f, 34f), new Vector2(28f, 28f));
                key.font = UiKit.BoldFont;
                UiKit.Shade(key, 2f);
                buttons[c] = disk.rectTransform;
            }

            RectTransform fan = UiKit.Rect("Yelpaze", root, Center, new Vector2(0f, 10f), new Vector2(10f, 10f));
            Image bubble = UiKit.Image("Kabarcık Şablonu", fan, Center, Vector2.zero, new Vector2(84f, 84f), new Color(0.75f, 0.95f, 1f, 0.92f), UiKit.Art("Arayuz/Kabarcik"));
            bubble.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            Image bubbleIcon = UiKit.Image("Simge", bubble.transform, Center, new Vector2(0f, 4f), new Vector2(56f, 56f), Color.white, UiKit.Art("Arayuz/Kabarcik"));
            bubbleIcon.raycastTarget = false;
            Text price = UiKit.Text("Fiyat", bubble.transform, "25", 17, UiKit.Cream, Center, new Vector2(0f, -36f), new Vector2(90f, 24f));
            price.font = UiKit.BoldFont;
            price.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.08f, 0.12f, 0.9f);
            Image lockIcon = UiKit.Image("Kilit", bubble.transform, Center, new Vector2(0f, -30f), new Vector2(30f, 34f), Color.white, UiKit.Art("Arayuz/Kilit"));
            lockIcon.raycastTarget = false;
            lockIcon.gameObject.SetActive(false);
            Text bubbleKey = UiKit.Text("Tus", bubble.transform, "1", 17, UiKit.Mint, Center, new Vector2(-31f, 30f), new Vector2(26f, 26f));
            bubbleKey.font = UiKit.BoldFont;
            bubbleKey.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.08f, 0.12f, 0.9f);

            Text info = UiKit.Text("Bilgi", root, "", 24, UiKit.Cream, Center, new Vector2(0f, 330f), new Vector2(700f, 36f));
            info.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.06f, 0.1f, 0.9f);

            var dock = root.gameObject.AddComponent<BuildDock>();
            var so = new SerializedObject(dock);
            so.FindProperty("controller").objectReferenceValue = controller;
            SerializedProperty list = so.FindProperty("categoryButtons");
            list.arraySize = 4;
            for (int c = 0; c < 4; c++) list.GetArrayElementAtIndex(c).objectReferenceValue = buttons[c];
            so.FindProperty("fan").objectReferenceValue = fan;
            so.FindProperty("bubbleTemplate").objectReferenceValue = bubble.rectTransform;
            so.FindProperty("info").objectReferenceValue = info;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Vector2 TL(float x, float y, float w, float h) => new Vector2(x + w * 0.5f, -(y + h * 0.5f));
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        /// <summary>Bay Yengeç'in Cephanesi: Batık Pazarı'nın tarzında, silah kartlı oyun içi dükkân.</summary>
        static void BuildArmory(Transform canvas)
        {
            ShopPanel shop = canvas.GetComponentInChildren<ShopPanel>(true);
            if (shop == null) return;
            Transform root = shop.transform;
            for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);

            RectTransform overlay = UiKit.Stretch("Pencere", root);
            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.04f, 0.08f, 0.55f);
            Image window = UiKit.Sliced("Çerçeve", overlay, Center, Vector2.zero, new Vector2(1200f, 700f), "Arayuz/Panel");

            // Sol: dükkâncı ve konuşma balonu
            Image crab = UiKit.Image("Bay Yengeç", window.transform, TopLeft, new Vector2(196f, -430f), new Vector2(330f, 340f), Color.white, UiKit.Art("Pazar/BayYengec"));
            crab.raycastTarget = false;
            // Yengeç tezgâhın arkasında durur
            Image counter = UiKit.Image("Tezgâh", window.transform, TopLeft, new Vector2(196f, -540f), new Vector2(390f, 186f), Color.white, UiKit.Art("Pazar/Tezgah On"));
            counter.raycastTarget = false;
            Text counterSign = UiKit.Title("Tabela", counter.transform, "CEPHANE", 21, new Color(0.36f, 0.22f, 0.15f, 1f), Center, new Vector2(0f, 1f), new Vector2(130f, 28f), TextAnchor.MiddleCenter, true);
            counterSign.raycastTarget = false;
            Image bubble = UiKit.Sliced("Balon", window.transform, TopLeft, new Vector2(196f, -150f), new Vector2(330f, 130f), "Arayuz/Balon");
            bubble.raycastTarget = false;
            Image tail = UiKit.Image("Balon Kuyruğu", window.transform, TopLeft, new Vector2(170f, -228f), new Vector2(64f, 43f), Color.white, UiKit.Art("Arayuz/BalonKuyrugu"));
            tail.raycastTarget = false;
            Text speech = UiKit.Text("Söz", bubble.transform, "Hoş geldin kaptan!", 21, UiKit.Ink, Center, Vector2.zero, new Vector2(296f, 110f), TextAnchor.MiddleCenter, true);

            // Başlık ve inci sayacı
            Text kicker = UiKit.Text("Üst Başlık", window.transform, UiKit.Spaced("SİLAHLARINI GÜÇLENDİR"), 18, UiKit.Mint, TopLeft, TL(392f, 34f, 520f, 24f), new Vector2(520f, 24f), TextAnchor.MiddleLeft);
            kicker.font = UiKit.HeadFont;
            UiKit.Title("Başlık", window.transform, "BAY YENGEÇ'İN CEPHANESİ", 58, UiKit.Cream, TopLeft, TL(388f, 56f, 640f, 66f), new Vector2(640f, 66f));
            Image purse = UiKit.Sliced("İnci Kesesi", window.transform, new Vector2(1f, 1f), new Vector2(-130f, -64f), new Vector2(200f, 64f), "Arayuz/Kart");
            UiKit.Image("İnci", purse.transform, new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(38f, 38f), Color.white, UiKit.Art("Ciftlik/Inci")).raycastTarget = false;
            Text pearls = UiKit.Text("Sayı", purse.transform, "0 inci", 26, UiKit.Cream, Center, new Vector2(22f, 0f), new Vector2(140f, 40f), TextAnchor.MiddleLeft, true);

            // Silah kartları (kaydırılabilir iki sütun)
            RectTransform viewport = UiKit.Rect("Liste", window.transform, TopLeft, TL(380f, 140f, 790f, 500f), new Vector2(790f, 500f));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = UiKit.Rect("İçerik", viewport, TopLeft, Vector2.zero, new Vector2(790f, 100f));
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 100f);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(386f, 152f);
            grid.spacing = new Vector2(14f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            Image card = UiKit.Sliced("Satır Şablonu", content, TopLeft, Vector2.zero, new Vector2(386f, 152f), "Arayuz/Kart");
            Image disk = UiKit.Image("Disk", card.transform, TopLeft, new Vector2(62f, -66f), new Vector2(96f, 96f), new Color(0.16f, 0.36f, 0.4f, 1f), UiKit.Art("Arayuz/IkonDaire"));
            disk.raycastTarget = false;
            Image icon = UiKit.Image("Simge", card.transform, TopLeft, new Vector2(62f, -66f), new Vector2(80f, 80f), Color.white, UiKit.Art("Arayuz/Kabarcik"));
            icon.raycastTarget = false;
            Text name = UiKit.Text("Ad", card.transform, "Silah", 22, UiKit.Cream, TopLeft, TL(122f, 14f, 252f, 28f), new Vector2(252f, 28f), TextAnchor.MiddleLeft, true);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text info = UiKit.Text("Bilgi", card.transform, "Açıklama", 14, new Color(0.80f, 0.90f, 0.92f, 1f), TopLeft, TL(122f, 44f, 252f, 52f), new Vector2(252f, 52f), TextAnchor.UpperLeft);
            info.lineSpacing = 0.92f;
            Text level = UiKit.Text("Seviye", card.transform, "KİLİTLİ", 16, UiKit.Accent, TopLeft, TL(16f, 116f, 100f, 24f), new Vector2(100f, 24f), TextAnchor.MiddleCenter);
            level.font = UiKit.HeadFont;
            Button buy = UiKit.Button("Düğme", card.transform, "", TopLeft, TL(196f, 100f, 176f, 42f), new Vector2(176f, 42f));
            Text label = UiKit.Text("Etiket", buy.transform, "GÜÇLENDİR 50", 19, UiKit.Cream, Center, Vector2.zero, new Vector2(170f, 40f));
            label.font = UiKit.HeadFont;

            Text footer = UiKit.Text("Kapat", window.transform, UiKit.Spaced("C YA DA ESC: KAPAT"), 15, new Color(0.55f, 0.88f, 0.80f, 0.8f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(600f, 24f));
            footer.font = UiKit.HeadFont;

            var so = new SerializedObject(shop);
            so.FindProperty("panel").objectReferenceValue = overlay.gameObject;
            so.FindProperty("rowTemplate").objectReferenceValue = card.rectTransform;
            so.FindProperty("speech").objectReferenceValue = speech;
            so.FindProperty("pearls").objectReferenceValue = pearls;
            so.FindProperty("shopkeeper").objectReferenceValue = crab.rectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
            overlay.gameObject.SetActive(false);
        }

        /// <summary>Sağ üst köşede akıntı göstergesi; dünyada akıntıyla süzülen su çizgileri.</summary>
        static void BuildCurrent(Transform canvas)
        {
            Remove(canvas, "Akıntı Göstergesi");
            // Eski dalga çizgisini kapat
            foreach (CurrentIndicator old in Object.FindObjectsByType<CurrentIndicator>(FindObjectsInactive.Include))
                old.gameObject.SetActive(false);
            var water = Object.FindAnyObjectByType<CannonDeepSea.EnvironmentSystem.WaterCurrent>();

            // Sade gösterge: kutusuz, ince dalgalı ok ve küçük yazı; asıl akıntı sudaki çizgilerden okunur
            RectTransform box = UiKit.Rect("Akıntı Göstergesi", canvas, new Vector2(1f, 1f), new Vector2(-96f, -46f), new Vector2(160f, 64f));
            Image arrow = UiKit.Image("Ok", box, Center, new Vector2(0f, 8f), new Vector2(74f, 44f), Color.white, UiKit.Art("Arayuz/AkintiOku"));
            arrow.raycastTarget = false;
            Text label = UiKit.Text("Yazı", box, "Durgun", 14, new Color(0.85f, 0.95f, 0.96f, 0.8f), Center, new Vector2(0f, -20f), new Vector2(160f, 20f));
            label.font = UiKit.HeadFont;
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0.02f, 0.08f, 0.12f, 0.6f);

            var gauge = box.gameObject.AddComponent<CurrentGauge>();
            var so = new SerializedObject(gauge);
            so.FindProperty("current").objectReferenceValue = water;
            so.FindProperty("arrow").objectReferenceValue = arrow.rectTransform;
            so.FindProperty("arrowImage").objectReferenceValue = arrow;
            so.FindProperty("bars").arraySize = 0;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("calm").colorValue = new Color(0.8f, 0.9f, 0.94f, 0.45f);
            so.FindProperty("strong").colorValue = new Color(0.78f, 0.95f, 1f, 0.85f);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Dünyada akıntı çizgileri
            GameObject old2 = GameObject.Find("Akıntı Çizgileri");
            if (old2 != null) Object.DestroyImmediate(old2);
            var go = new GameObject("Akıntı Çizgileri", typeof(ParticleSystem));
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new Color(0.85f, 0.97f, 1f, 0.22f);
            main.maxParticles = 250;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2f;
            r.velocityScale = 0.2f;
            r.sortingOrder = 3;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Effects/Efekt_Nokta_Isik.mat");
            if (mat == null) foreach (string guid in AssetDatabase.FindAssets("Efekt_Nokta_Isik t:Material")) mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat != null) r.sharedMaterial = mat;
            var streaks = go.AddComponent<CannonDeepSea.Effects.CurrentStreaks>();
            var sso = new SerializedObject(streaks);
            sso.FindProperty("current").objectReferenceValue = water;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceHint(Transform canvas)
        {
            Transform hint = canvas.Find("İpucu");
            if (hint == null || !hint.TryGetComponent(out Text text)) return;
            var rt = (RectTransform)hint;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(22f, 14f);
            rt.sizeDelta = new Vector2(560f, 60f);
            text.alignment = TextAnchor.LowerLeft;
            text.fontSize = 17;
            text.color = new Color(0.86f, 0.94f, 0.96f, 0.85f);
            text.text = "WASD yüz  ·  Sol tık ateş  ·  Boşluk inşa  ·  1–4 ya da Tab: yapı menüsü\nE savuştur  ·  Q onar  ·  G kalkan  ·  V kaptan  ·  F yükselt  ·  C cephanelik";
        }

        static void TuneRadial(Transform canvas)
        {
            var radial = canvas.GetComponentInChildren<RadialBuildMenu>(true);
            if (radial == null) return;
            var so = new SerializedObject(radial);
            so.FindProperty("radius").floatValue = 120f;
            so.FindProperty("outerRadius").floatValue = 255f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Hazır yazı tipini yeni yazı tipleriyle değiştirir (büyük yazılar başlık yazı tipine geçer).</summary>
        [MenuItem("Cannon DeepSea/Görsel/Yazı Tiplerini Sahneye Uygula")]
        public static void ApplyFontsToActive()
        {
            ApplyFonts(SceneManager.GetActiveScene());
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        public static void ApplyFonts(Scene scene)
        {
            Font builtin = UiKit.Builtin;
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Text text in root.GetComponentsInChildren<Text>(true))
                {
                    if (text.font != null && text.font != builtin) continue;
                    bool bold = text.fontStyle == FontStyle.Bold || text.fontStyle == FontStyle.BoldAndItalic;
                    text.font = text.fontSize >= 44 ? UiKit.TitleFont : bold ? UiKit.BoldFont : UiKit.Font;
                    text.fontStyle = FontStyle.Normal;
                    EditorUtility.SetDirty(text);
                    count++;
                }
            }
            Debug.Log("Yazı tipi değişti: " + count + " yazı");
        }
    }
}
