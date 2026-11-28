using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.EditorTools
{
    /// <summary>Sahne kurucularının arayüz yardımcıları: panel, yazı, düğme, kaydırıcı, onay kutusu.</summary>
    public static class UiKit
    {
        public static readonly Color PanelColor = new Color(0.03f, 0.09f, 0.18f, 0.94f);
        public static readonly Color CardColor = new Color(0.07f, 0.14f, 0.27f, 0.95f);
        public static readonly Color ButtonColor = new Color(0.08f, 0.17f, 0.32f, 0.95f);
        public static readonly Color Accent = new Color(1f, 0.86f, 0.45f, 1f);
        public static readonly Color Soft = new Color(0.8f, 0.9f, 1f, 0.92f);

        public static readonly Color Cream = new Color(0.98f, 0.93f, 0.82f, 1f);
        public static readonly Color Mint = new Color(0.55f, 0.88f, 0.80f, 1f);
        public static readonly Color Ink = new Color(0.30f, 0.18f, 0.12f, 1f);

        public static Font Builtin => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        static Font LoadFont(string file) => AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/" + file) ?? Builtin;
        /// <summary>Gövde yazısı (Fira Sans SemiBold).</summary>
        public static Font Font => LoadFont("FiraSans-SemiBold.ttf");
        /// <summary>Kalın gövde yazısı (Fira Sans Bold).</summary>
        public static Font BoldFont => LoadFont("FiraSans-Bold.ttf");
        /// <summary>Başlık yazısı (Barlow Condensed ExtraBold).</summary>
        public static Font TitleFont => LoadFont("BarlowCondensed-ExtraBold.ttf");
        /// <summary>Ara başlık ve düğme yazısı (Barlow Condensed Bold).</summary>
        public static Font HeadFont => LoadFont("BarlowCondensed-Bold.ttf");

        /// <summary>Harf aralığı açık yazı: harfler ince boşlukla, sözcükler geniş boşlukla ayrılır.</summary>
        public static string Spaced(string value)
        {
            var sb = new System.Text.StringBuilder();
            foreach (string word in value.Split(' '))
            {
                if (sb.Length > 0) sb.Append("   ");
                for (int i = 0; i < word.Length; i++)
                {
                    if (i > 0) sb.Append('\u2009');
                    sb.Append(word[i]);
                }
            }
            return sb.ToString();
        }

        /// <summary>Hazır boyanmış dokuz parçalı sprite (Arayuz/Panel, Kart, Dugme, Balon) ile görüntü.</summary>
        public static Image Sliced(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string art, Color? tint = null)
        {
            Image image = Image(name, parent, anchor, position, size, tint ?? Color.white, Art(art));
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.preserveAspect = false;
            return image;
        }

        /// <summary>Başlık yazısı (Barlow).</summary>
        public static Text Title(string name, Transform parent, string value, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box, TextAnchor align = TextAnchor.MiddleLeft, bool head = false)
        {
            Text t = Text(name, parent, value, size, color, anchor, position, box, align);
            t.font = head ? HeadFont : TitleFont;
            return t;
        }
        public static Sprite Rounded => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        public static Sprite Back => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        public static Sprite Knob => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        public static Sprite Check => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        public static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Art/" + name + ".png");

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float margin = 0f)
        {
            RectTransform rt = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
            return rt;
        }

        public static Image Image(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, Sprite sprite = null, bool sliced = true)
        {
            RectTransform rt = Rect(name, parent, anchor, position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : Rounded;
            image.type = sprite == null && sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.preserveAspect = sprite != null;
            image.color = color;
            return image;
        }

        public static Text Text(string name, Transform parent, string value, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            RectTransform rt = Rect(name, parent, anchor, position, box);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            if (bold) text.font = BoldFont;
            return text;
        }

        public static Shadow Shade(Graphic g, float distance = 3f)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0.02f, 0.08f, 0.6f);
            s.effectDistance = new Vector2(distance, -distance);
            return s;
        }

        public static Button Button(string name, Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, int fontSize = 36, Color? color = null)
        {
            Image image = color.HasValue || Art("Arayuz/Dugme") == null
                ? Image(name, parent, anchor, position, size, color ?? ButtonColor)
                : Sliced(name, parent, anchor, position, size, "Arayuz/Dugme");
            var button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.3f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.85f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            if (!string.IsNullOrEmpty(label))
            {
                Text t = Text("Ad", image.transform, label, Mathf.RoundToInt(fontSize * 1.08f), Cream, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter);
                t.font = HeadFont;
                Shade(t, 2f);
            }
            return button;
        }

        public static Slider Slider(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform root = Rect(name, parent, anchor, position, size);
            var bg = Image("Arka", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 14f), new Color(0.15f, 0.25f, 0.4f, 1f), Back);
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            RectTransform fillArea = Stretch("Dolgu Alanı", root);
            fillArea.offsetMin = new Vector2(10f, size.y * 0.5f - 7f);
            fillArea.offsetMax = new Vector2(-10f, -(size.y * 0.5f - 7f));
            Image fill = Image("Dolgu", fillArea, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.45f, 0.85f, 1f, 1f), Back);
            fill.type = UnityEngine.UI.Image.Type.Sliced;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);
            RectTransform handleArea = Stretch("Tutamak Alanı", root);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            Image handle = Image("Tutamak", handleArea, Vector2.zero, Vector2.zero, new Vector2(34f, 34f), Color.white, Knob);
            handle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        public static Toggle Toggle(string name, Transform parent, Vector2 anchor, Vector2 position)
        {
            RectTransform root = Rect(name, parent, anchor, position, new Vector2(56f, 56f));
            Image bg = Image("Kutu", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f), new Color(0.15f, 0.25f, 0.4f, 1f));
            Image check = Image("İşaret", bg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f), new Color(0.6f, 1f, 0.75f, 1f), Check);
            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.isOn = true;
            return toggle;
        }

        public static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null) { Debug.LogWarning("Alan yok: " + property + " (" + target.GetType().Name + ")"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
