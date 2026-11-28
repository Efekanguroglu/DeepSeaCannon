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
