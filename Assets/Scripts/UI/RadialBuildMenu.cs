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
    /// Tab çarkı, iki katlı: Tab basılı tutulunca imlecin çevresinde dört kategori kabarcığı açılır
    /// (solda Ekonomi, üstte Savunma, sağda Saldırı, altta Destek). Fare bir kategoriye doğru itilince
    /// o kategorinin yapıları dışarıda bir yay üzerinde belirir; fare yapıya doğru itilip Tab bırakılınca
    /// (ya da tıklanınca) o yapı seçilir. Yalnız kategoride bırakılırsa o kategoride en son seçilen yapı seçilir.
    /// Esc ya da sağ tık vazgeçer. Menü açıkken nişan, ateş ve inşa durur; zaman akmaya devam eder.
    /// </summary>
    public sealed class RadialBuildMenu : MonoBehaviour
    {
        [SerializeField] BuildController controller;
        [Tooltip("Açılıp kapanan kök.")]
        [SerializeField] RectTransform root;
        [Tooltip("Gizli şablon kabarcık: Image + çocuklar Simge (Image), Ad (Text), Fiyat (Text).")]
        [SerializeField] RectTransform slotTemplate;
        [SerializeField] Image ring;
        [SerializeField] Text centerTitle;
        [SerializeField] Text centerInfo;

        [Header("Yerleşim")]
        [Tooltip("Kategori kabarcıklarının yarıçapı.")]
        [SerializeField, Min(10f)] float radius = 120f;
        [Tooltip("Yapı kabarcıklarının yarıçapı.")]
        [SerializeField, Min(10f)] float outerRadius = 250f;
        [Tooltip("İmleç merkeze bu kadar yakınken seçim değişmez (piksel).")]
        [SerializeField, Min(0f)] float deadZone = 38f;
        [SerializeField, Min(0.05f)] float popTime = 0.2f;
        [SerializeField, Min(0f)] float stagger = 0.03f;

        [Header("Renkler")]
        [SerializeField] Color bubbleColor = new Color(0.62f, 0.9f, 1f, 0.5f);
        [SerializeField] Color selectedColor = new Color(0.55f, 1f, 0.95f, 0.95f);
        [SerializeField] Color priceColor = new Color(1f, 0.95f, 0.8f, 1f);
        [SerializeField] Color expensiveColor = new Color(1f, 0.5f, 0.45f, 1f);

        // Kategori yönleri (BuildCategories.All sırasıyla): sol, üst, sağ, alt
        static readonly float[] CategoryAngles = { 180f, 90f, 0f, 270f };

        sealed class Bubble
        {
            public RectTransform Rect;
            public Image Back;
            public Image Icon;
            public Text Name;
            public Text Price;
            public Vector2 Direction;
            public float Distance;
            public float Scale;
            public float Shown;
            public int Slot = -1;      // yapı kabarcığıysa
            public int Category;
        }

        readonly List<Bubble> _categories = new List<Bubble>();
        readonly List<Bubble> _items = new List<Bubble>();
        readonly int[] _lastPick = { -1, -1, -1, -1 };
        MatchController _match;
        RectTransform _area;
        bool _open;
        float _openTime;
        int _category = -1;
        int _hoverItem = -1;

        public bool IsOpen => _open;

        void Start()
        {
            _match = FindAnyObjectByType<MatchController>();
            _area = root != null ? root.parent as RectTransform : null;
            if (slotTemplate != null) slotTemplate.gameObject.SetActive(false);
            BuildBubbles();
            if (controller != null) controller.SelectionChanged += Remember;
            Show(false);
        }

        void OnDestroy()
        {
            if (controller != null) controller.SelectionChanged -= Remember;
        }

        void OnDisable()
        {
            if (_open) UiFocus.Captured = false;
            _open = false;
        }

        void Remember(int slot)
        {
            if (slot >= 0 && slot < controller.Slots.Count) _lastPick[(int)controller.Slots[slot].category] = slot;
        }

        Bubble Make(string name)
        {
            RectTransform rect = Instantiate(slotTemplate, slotTemplate.parent);
            rect.gameObject.name = name;
            rect.gameObject.SetActive(true);
            return new Bubble
            {
                Rect = rect,
                Back = rect.GetComponent<Image>(),
                Icon = rect.Find("Simge").GetComponent<Image>(),
                Name = rect.Find("Ad").GetComponent<Text>(),
                Price = rect.Find("Fiyat").GetComponent<Text>()
            };
        }

        void BuildBubbles()
        {
            if (controller == null || slotTemplate == null) return;
            var perCategory = new List<int>[4];
            for (int c = 0; c < 4; c++) perCategory[c] = new List<int>();
            for (int i = 0; i < controller.Slots.Count; i++) perCategory[(int)controller.Slots[i].category].Add(i);

            for (int c = 0; c < 4; c++)
            {
                if (perCategory[c].Count == 0) continue;
                Bubble cat = Make("Kategori " + BuildCategories.Name(BuildCategories.All[c]));
                float a = CategoryAngles[c] * Mathf.Deg2Rad;
                cat.Direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                cat.Distance = radius;
                cat.Category = c;
                cat.Name.text = BuildCategories.Name(BuildCategories.All[c]);
                cat.Price.text = perCategory[c].Count + " yapı";
                PlaceLabels(cat);
                _categories.Add(cat);

                // Yapılar kategorinin yönünde, dış yay üzerinde
                int n = perCategory[c].Count;
                float step = n > 5 ? 17f : 24f;
                for (int k = 0; k < n; k++)
                {
                    int slot = perCategory[c][k];
                    BuildingDefinition definition = controller.Slots[slot];
                    Bubble item = Make("Kabarcık " + definition.displayName);
                    float angle = (CategoryAngles[c] + (k - (n - 1) * 0.5f) * -step) * Mathf.Deg2Rad;
                    item.Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    item.Distance = outerRadius + (n > 5 && k % 2 == 1 ? 40f : 0f);
                    item.Slot = slot;
                    item.Category = c;
                    item.Icon.sprite = definition.icon;
                    item.Icon.preserveAspect = true;
                    item.Icon.enabled = definition.icon != null;
                    item.Name.text = (k + 1) + "  " + definition.displayName;
                    PlaceLabels(item);
                    item.Name.enabled = false;
                    _items.Add(item);
                }
            }
        }

        // Ad ve fiyat kabarcığın dışına, çarkın merkezinden uzağa yazılır
        static void PlaceLabels(Bubble b)
        {
            float side = b.Direction.x;
            float pivotX = side > 0.3f ? 0f : side < -0.3f ? 1f : 0.5f;
            TextAnchor align = side > 0.3f ? TextAnchor.MiddleLeft : side < -0.3f ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            Vector2 offset = new Vector2(Mathf.Abs(side) > 0.3f ? Mathf.Sign(side) * 62f : 0f, b.Direction.y * (Mathf.Abs(side) > 0.3f ? 26f : 76f));
            foreach (Text text in new[] { b.Name, b.Price })
            {
                text.rectTransform.pivot = new Vector2(pivotX, 0.5f);
                text.alignment = align;
            }
            b.Name.rectTransform.anchoredPosition = offset + new Vector2(0f, 12f);
            b.Price.rectTransform.anchoredPosition = offset + new Vector2(0f, -12f);
        }

        void Update()
        {
            if (controller == null) return;

            bool playable = controller.PlayerControlled && (_match == null || _match.State == MatchController.MatchState.Playing);
            bool held = playable && KeyboardInput.BuildMenuHeld;

            if (!_open)
            {
                if (held) Open();
                return;
            }

            if (!playable || KeyboardInput.CancelPressedThisFrame || PointerInput.SecondaryPressedThisFrame)
            {
                Close(-1);
                return;
            }

            UpdateHover();
            if (!held || PointerInput.PrimaryPressedThisFrame)
            {
                int pick = _hoverItem >= 0 ? _hoverItem : _category >= 0 ? _lastPick[_category] : -1;
                if (pick < 0 && _category >= 0) pick = FirstOf(_category);
                Close(pick);
                return;
            }

            Animate();
        }

        int FirstOf(int category)
        {
            foreach (Bubble b in _items) if (b.Category == category) return b.Slot;
            return -1;
        }

        void Open()
        {
            _open = true;
            _openTime = Time.unscaledTime;
            _hoverItem = -1;
            int selected = controller.SelectedSlot;
            _category = selected >= 0 && selected < controller.Slots.Count ? (int)controller.Slots[selected].category : -1;
            UiFocus.Captured = true;

            if (_area != null && root != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, PointerInput.ScreenPosition, null, out Vector2 local))
            {
                Rect r = _area.rect;
                float margin = outerRadius + 110f;
                local.x = Mathf.Clamp(local.x, r.xMin + margin, r.xMax - margin);
                local.y = Mathf.Clamp(local.y, r.yMin + margin * 0.85f, r.yMax - margin * 0.85f);
                root.anchoredPosition = local;
            }

            foreach (Bubble b in _categories) { b.Scale = 0f; b.Shown = 0f; }
            foreach (Bubble b in _items) { b.Scale = 0f; b.Shown = 0f; }
            Show(true);
            Animate();
        }

        void Close(int pick)
        {
            _open = false;
            UiFocus.Captured = false;
            if (pick >= 0 && pick < controller.Slots.Count && controller.IsAvailable(controller.Slots[pick])) controller.Select(pick);
            Show(false);
        }

        void Show(bool visible)
        {
            if (root != null) root.gameObject.SetActive(visible);
        }

        void UpdateHover()
        {
            if (_area == null || root == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, PointerInput.ScreenPosition, null, out Vector2 local)) return;

            Vector2 delta = local - root.anchoredPosition;
            float distance = delta.magnitude;
            if (distance < deadZone) { _hoverItem = -1; return; }
            Vector2 direction = delta / distance;

            // İç halkada: kategori seçimi
            if (distance < (radius + outerRadius) * 0.5f)
            {
                _hoverItem = -1;
                _category = NearestCategory(direction);
                return;
            }

            // Dış halkada: açık kategorinin yapıları; yön çok uzaksa kategori değişir
            int item = NearestItem(direction, _category, out float dot);
            if (item < 0 || dot < 0.82f)
            {
                _category = NearestCategory(direction);
                item = NearestItem(direction, _category, out _);
            }
            _hoverItem = item >= 0 ? _items[item].Slot : -1;
        }

        int NearestCategory(Vector2 direction)
        {
            float best = float.MinValue;
            int category = -1;
            foreach (Bubble b in _categories)
            {
                float dot = Vector2.Dot(direction, b.Direction);
                if (dot > best) { best = dot; category = b.Category; }
            }
            return category;
        }

        int NearestItem(Vector2 direction, int category, out float best)
        {
            best = float.MinValue;
            int index = -1;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Category != category) continue;
                float dot = Vector2.Dot(direction, _items[i].Direction);
                if (dot > best) { best = dot; index = i; }
            }
            return index;
        }

        void Animate()
        {
            float now = Time.unscaledTime - _openTime;
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-14f * dt);

            if (ring != null)
            {
                float t = Mathf.Clamp01(now / popTime);
                ring.rectTransform.localScale = Vector3.one * EaseOutBack(t) * (radius / 120f);
                ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -now * 10f);
            }

            for (int i = 0; i < _categories.Count; i++)
            {
                Bubble b = _categories[i];
                bool active = b.Category == _category;
                Color color = BuildCategories.Color(BuildCategories.All[b.Category]);
                float appear = Mathf.Clamp01((now - i * stagger) / popTime);
                b.Scale = Mathf.Lerp(b.Scale, active ? 1.12f : 0.92f, k);
                b.Rect.anchoredPosition = b.Direction * b.Distance * EaseOutCubic(appear);
                b.Rect.localScale = Vector3.one * EaseOutBack(appear) * b.Scale;
                b.Back.color = active ? Color.Lerp(selectedColor, color, 0.5f) : Color.Lerp(bubbleColor, color, 0.25f);
                int shown = _lastPick[b.Category] >= 0 ? _lastPick[b.Category] : FirstOf(b.Category);
                b.Icon.sprite = shown >= 0 ? controller.Slots[shown].icon : null;
                b.Icon.preserveAspect = true;
                b.Icon.enabled = b.Icon.sprite != null;
                b.Name.color = active ? color : Color.white;
            }

            int order = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                Bubble b = _items[i];
                bool visible = b.Category == _category;
                b.Shown = Mathf.MoveTowards(b.Shown, visible ? 1f : 0f, dt / popTime);
                b.Rect.gameObject.SetActive(b.Shown > 0.001f);
                if (b.Shown <= 0.001f) continue;

                BuildingDefinition definition = controller.Slots[b.Slot];
                bool hovered = b.Slot == _hoverItem;
                bool affordable = controller.CanAfford(definition);
                bool available = controller.IsAvailable(definition);
                float appear = Mathf.Clamp01(b.Shown * 1.2f - order++ * 0.04f);
                b.Scale = Mathf.Lerp(b.Scale, hovered ? 1.18f : 0.9f, k);
                float bob = Mathf.Sin(Time.unscaledTime * 2.2f + i * 1.3f) * 3f;
                b.Rect.anchoredPosition = b.Direction * Mathf.Lerp(radius, b.Distance, EaseOutCubic(appear)) + new Vector2(0f, bob);
                b.Rect.localScale = Vector3.one * EaseOutBack(appear) * b.Scale;
                b.Back.color = hovered ? selectedColor : bubbleColor;
                b.Icon.color = affordable ? Color.white : new Color(0.6f, 0.6f, 0.68f, 0.75f);
                b.Name.enabled = hovered;
                b.Price.color = affordable ? priceColor : expensiveColor;
                b.Price.text = available ? definition.cost.ToString() : IsLockedWeapon(definition) ? "Kilitli" : "Kurulu";
            }

            if (centerTitle == null && centerInfo == null) return;
            if (_hoverItem >= 0)
            {
                BuildingDefinition chosen = controller.Slots[_hoverItem];
                if (centerTitle != null) centerTitle.text = chosen.displayName;
                if (centerInfo != null)
                {
                    string money = !controller.IsAvailable(chosen)
                        ? (IsLockedWeapon(chosen) ? "Bay Yengeç'ten açılır (Cephanelik)" : "Bundan yalnız bir tane kurulur")
                        : controller.CanAfford(chosen) ? chosen.cost + " inci" : chosen.cost + " inci (yetmiyor)";
                    centerInfo.text = string.IsNullOrEmpty(chosen.description) ? money : chosen.description + "\n" + money;
                }
            }
            else
            {
                if (centerTitle != null) centerTitle.text = _category >= 0 ? BuildCategories.Name(BuildCategories.All[_category]) : "İnşa";
                if (centerInfo != null) centerInfo.text = "Fareyi bir yapıya doğru it";
            }
        }

        bool IsLockedWeapon(BuildingDefinition definition) =>
            Arsenal.Instance != null && !Arsenal.Instance.CanBuild(controller.Team, definition);

        static float EaseOutCubic(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u;
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
