using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Ekranın altında, ortada duran yuvarlak yapı menüsü. Dört yuvarlak kategori düğmesi var
    /// (Ekonomi, Savunma, Saldırı, Destek). Bir kategoriye tıklanınca ya da 1–4 tuşuna basılınca
    /// o kategorinin yapıları düğmelerin üstünde yay biçiminde kabarcıklar olarak açılır;
    /// açıkken 1–9 tuşları ya da tıklama yapıyı seçer. Esc, sağ tık ya da dışarı tıklama kapatır.
    /// Her kategori düğmesi o kategoride en son seçilen yapının simgesini gösterir.
    /// </summary>
    public sealed class BuildDock : MonoBehaviour
    {
        [SerializeField] BuildController controller;
        [Tooltip("Kategori düğmeleri, BuildCategories.All sırasıyla. Çocuklar: Halka, Simge, Ad, Tus.")]
        [SerializeField] RectTransform[] categoryButtons = new RectTransform[4];
        [Tooltip("Kabarcıkların açıldığı kök (düğme sırasının ortasında).")]
        [SerializeField] RectTransform fan;
        [Tooltip("Gizli şablon kabarcık. Çocuklar: Simge, Fiyat, Tus.")]
        [SerializeField] RectTransform bubbleTemplate;
        [Tooltip("Yelpazenin üstündeki ad ve fiyat yazısı.")]
        [SerializeField] Text info;

        [Header("Yerleşim")]
        [SerializeField, Min(40f)] float radius = 175f;
        [SerializeField, Min(40f)] float wideRadius = 255f;
        [SerializeField, Range(20f, 180f)] float maxSpread = 160f;
        [Tooltip("Yayın, düğmelerin üstünde kalması için yukarı kaydırılması.")]
        [SerializeField] float lift = 36f;
        [SerializeField, Min(0.05f)] float popTime = 0.18f;

        [Header("Renkler")]
        [SerializeField] Color idleRing = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] Color priceColor = new Color(1f, 0.93f, 0.74f, 1f);
        [SerializeField] Color expensiveColor = new Color(1f, 0.55f, 0.5f, 1f);

        sealed class Bubble
        {
            public int Slot;
            public RectTransform Rect;
            public Image Icon;
            public Text Price;
            public GameObject Lock;
            public Vector2 Target;
            public float Scale;
        }

        readonly List<int>[] _items = new List<int>[4];
        readonly int[] _lastPick = { -1, -1, -1, -1 };
        readonly List<Bubble> _bubbles = new List<Bubble>();
        MatchController _match;
        int _open = -1;
        float _openTime;
        int _hover = -1;
        bool _captured;

        public bool IsOpen => _open >= 0;

        void Start()
        {
            _match = FindAnyObjectByType<MatchController>();
            if (bubbleTemplate != null) bubbleTemplate.gameObject.SetActive(false);
            if (controller == null) return;

            for (int c = 0; c < _items.Length; c++) _items[c] = new List<int>();
            for (int i = 0; i < controller.Slots.Count; i++)
                _items[(int)controller.Slots[i].category].Add(i);

            for (int c = 0; c < categoryButtons.Length; c++)
            {
                RectTransform button = categoryButtons[c];
                if (button == null) continue;
                bool used = _items[c].Count > 0;
                button.gameObject.SetActive(used);
                SetText(button, "Ad", BuildCategories.Name(BuildCategories.All[c]));
                SetText(button, "Tus", (c + 1).ToString());
                int category = c;
                if (button.TryGetComponent(out Button b)) b.onClick.AddListener(() => Toggle(category));
            }

            controller.SlotKeyMap = MapKey;
            controller.SelectionChanged += OnSelected;
            OnSelected(controller.SelectedSlot);
        }

        void OnDestroy()
        {
            if (controller == null) return;
            controller.SelectionChanged -= OnSelected;
            if (controller.SlotKeyMap == (System.Func<int, int>)MapKey) controller.SlotKeyMap = null;
            if (_captured) UiFocus.Captured = false;
        }

        void OnDisable()
        {
            Close();
            if (_captured) { UiFocus.Captured = false; _captured = false; }
        }

        // Sayı tuşları: menü kapalıyken kategori açar, açıkken o kategorideki yapıyı seçer
        int MapKey(int key)
        {
            if (!Playable) return -1;
            if (_open < 0)
            {
                if (key < 4 && _items[key].Count > 0) Open(key);
                return -1;
            }
            List<int> items = _items[_open];
            if (key >= items.Count) return -1;
            int slot = items[key];
            if (!controller.IsAvailable(controller.Slots[slot])) return -1;
            Close();
            return slot;
        }

        bool Playable => controller != null && controller.PlayerControlled &&
                         (_match == null || _match.State == MatchController.MatchState.Playing);

        void OnSelected(int slot)
        {
            if (slot < 0 || slot >= controller.Slots.Count) return;
            _lastPick[(int)controller.Slots[slot].category] = slot;
            RefreshButtons();
        }

        void RefreshButtons()
        {
            int active = controller.SelectedSlot >= 0 && controller.SelectedSlot < controller.Slots.Count
                ? (int)controller.Slots[controller.SelectedSlot].category : -1;
            for (int c = 0; c < categoryButtons.Length; c++)
            {
                RectTransform button = categoryButtons[c];
                if (button == null || _items[c].Count == 0) continue;
                int shown = _lastPick[c] >= 0 ? _lastPick[c] : _items[c][0];
                Transform icon = button.Find("Simge");
                if (icon != null && icon.TryGetComponent(out Image image))
                {
                    image.sprite = controller.Slots[shown].icon;
                    image.preserveAspect = true;
                    image.enabled = image.sprite != null;
                }
                Color color = BuildCategories.Color(BuildCategories.All[c]);
                Transform ring = button.Find("Halka");
                if (ring != null && ring.TryGetComponent(out Image r))
                    r.color = c == active || c == _open ? color : Color.Lerp(idleRing, color, 0.35f);
            }
        }

        public void Toggle(int category)
        {
            if (!Playable) return;
            if (_open == category) Close();
            else Open(category);
        }

        void Open(int category)
        {
            Close();
            _open = category;
            _openTime = Time.unscaledTime;
            _hover = -1;
            if (fan == null || bubbleTemplate == null) return;

            List<int> items = _items[category];
            int n = items.Count;
            float r = n > 5 ? wideRadius : radius;
            float spread = n <= 1 ? 0f : Mathf.Min(maxSpread, (n - 1) * (n > 5 ? 18f : 34f));
            for (int i = 0; i < n; i++)
            {
                int slot = items[i];
                BuildingDefinition definition = controller.Slots[slot];
                RectTransform rect = Instantiate(bubbleTemplate, fan);
                rect.gameObject.name = "Kabarcık " + definition.displayName;
                rect.gameObject.SetActive(true);
                float angle = (90f + spread * 0.5f - (n <= 1 ? 0f : spread * i / (n - 1))) * Mathf.Deg2Rad;
                var bubble = new Bubble
                {
                    Slot = slot,
                    Rect = rect,
                    Icon = rect.Find("Simge").GetComponent<Image>(),
                    Price = rect.Find("Fiyat").GetComponent<Text>(),
                    Lock = rect.Find("Kilit") != null ? rect.Find("Kilit").gameObject : null,
                    Target = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r + new Vector2(0f, lift),
                    Scale = 0f
                };
                bubble.Icon.sprite = definition.icon;
                bubble.Icon.preserveAspect = true;
                bubble.Icon.enabled = definition.icon != null;
                SetText(rect, "Tus", (i + 1).ToString());
                if (rect.TryGetComponent(out Button button)) button.onClick.AddListener(() => Pick(bubble.Slot));
                _bubbles.Add(bubble);
            }
            RefreshButtons();
            Animate();
        }

        void Close()
        {
            foreach (Bubble b in _bubbles) if (b.Rect != null) Destroy(b.Rect.gameObject);
            _bubbles.Clear();
            _open = -1;
            _hover = -1;
            if (info != null) info.text = "";
            if (controller != null && _items[0] != null) RefreshButtons();
        }

        void Pick(int slot)
        {
            if (!controller.IsAvailable(controller.Slots[slot])) return;
            controller.Select(slot);
            Close();
        }

        void Update()
        {
            if (controller == null) return;
            bool over = PointerOverDock();
            if (over != _captured)
            {
                _captured = over;
                UiFocus.Captured = over;
            }

            if (_open < 0) return;
            if (!Playable || KeyboardInput.CancelPressedThisFrame || PointerInput.SecondaryPressedThisFrame ||
                (PointerInput.PrimaryPressedThisFrame && !over))
            {
                Close();
                return;
            }
            Animate();
        }

        bool PointerOverDock()
        {
            Vector2 screen = PointerInput.ScreenPosition;
            foreach (RectTransform button in categoryButtons)
                if (button != null && button.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(button, screen, null)) return true;
            foreach (Bubble b in _bubbles)
                if (RectTransformUtility.RectangleContainsScreenPoint(b.Rect, screen, null)) return true;
            return false;
        }

        void Animate()
        {
            float now = Time.unscaledTime - _openTime;
            float dt = Time.unscaledDeltaTime;
            Vector2 screen = PointerInput.ScreenPosition;
            _hover = -1;

            for (int i = 0; i < _bubbles.Count; i++)
            {
                Bubble b = _bubbles[i];
                BuildingDefinition definition = controller.Slots[b.Slot];
                bool hovered = RectTransformUtility.RectangleContainsScreenPoint(b.Rect, screen, null);
                if (hovered) _hover = b.Slot;
                bool selected = b.Slot == controller.SelectedSlot;

                float appear = Mathf.Clamp01((now - i * 0.025f) / popTime);
                float target = hovered ? 1.15f : selected ? 1.06f : 1f;
                b.Scale = Mathf.Lerp(b.Scale, target, 1f - Mathf.Exp(-16f * dt));
                float bob = Mathf.Sin(Time.unscaledTime * 2.1f + i * 1.4f) * 3f;
                b.Rect.anchoredPosition = b.Target * EaseOutCubic(appear) + new Vector2(0f, bob);
                b.Rect.localScale = Vector3.one * EaseOutBack(appear) * b.Scale;

                bool available = controller.IsAvailable(definition);
                bool affordable = controller.CanAfford(definition);
                b.Icon.color = affordable ? Color.white : new Color(0.62f, 0.66f, 0.72f, 0.7f);
                b.Price.color = affordable ? priceColor : expensiveColor;
                bool locked = !available && IsLockedWeapon(definition);
                b.Price.text = available ? definition.cost.ToString() : locked ? "" : "Kurulu";
                if (b.Lock != null) b.Lock.SetActive(locked);
            }

            if (info == null) return;
            int shown = _hover >= 0 ? _hover : controller.SelectedSlot;
            if (shown < 0 || shown >= controller.Slots.Count || (int)controller.Slots[shown].category != _open)
            {
                info.text = BuildCategories.Name(BuildCategories.All[_open]);
                return;
            }
            BuildingDefinition chosen = controller.Slots[shown];
            string state = !controller.IsAvailable(chosen)
                ? (IsLockedWeapon(chosen) ? "Bay Yengeç'ten açılır" : "Bundan yalnız bir tane kurulur")
                : chosen.cost + " inci" + (controller.CanAfford(chosen) ? "" : " (yetmiyor)");
            info.text = "<b>" + chosen.displayName + "</b>   " + state;
        }

        bool IsLockedWeapon(BuildingDefinition definition) =>
            Arsenal.Instance != null && !Arsenal.Instance.CanBuild(controller.Team, definition);

        static float EaseOutCubic(float t) { t = 1f - t; return 1f - t * t * t; }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        static void SetText(Component root, string child, string value)
        {
            Transform t = root.transform.Find(child);
            if (t != null && t.TryGetComponent(out Text text)) text.text = value;
        }
    }
}
