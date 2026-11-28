using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Ekranın altındaki inşa çubuğu: her yapı için bir yuva (tuş, ad, fiyat, simge).
    /// Seçili yuva vurgulanır. Yuvalar, gizli şablon yuvanın kopyalarıdır.
    /// </summary>
    public sealed class BuildBarView : MonoBehaviour
    {
        [SerializeField] BuildController controller;
        [SerializeField] GameObject slotTemplate;
        [SerializeField] Color normalColor = new Color(0.06f, 0.10f, 0.20f, 0.78f);
        [SerializeField] Color selectedColor = new Color(0.22f, 0.58f, 0.88f, 0.95f);

        readonly List<Image> _backgrounds = new List<Image>();
        readonly List<CanvasGroup> _groups = new List<CanvasGroup>();

        void Start()
        {
            if (controller == null || slotTemplate == null) return;
            slotTemplate.SetActive(false);

            for (int i = 0; i < controller.Slots.Count; i++)
            {
                BuildingDefinition definition = controller.Slots[i];
                GameObject slot = Instantiate(slotTemplate, slotTemplate.transform.parent);
                slot.name = "Yuva " + (i + 1);
                slot.SetActive(true);

                SetText(slot, "Tus", i < 9 ? (i + 1).ToString() : i == 9 ? "0" : "");
                SetText(slot, "Ad", definition.displayName);
                SetText(slot, "Fiyat", definition.cost.ToString());

                Transform icon = slot.transform.Find("Simge");
                if (icon != null)
                {
                    Image image = icon.GetComponent<Image>();
                    if (definition.icon != null)
                    {
                        image.sprite = definition.icon;
                        image.color = Color.white;
                        image.preserveAspect = true;
                    }
                    else image.color = definition.tint;
                }

                _backgrounds.Add(slot.GetComponent<Image>());
                CanvasGroup group = slot.GetComponent<CanvasGroup>();
                if (group == null) group = slot.AddComponent<CanvasGroup>();
                _groups.Add(group);
            }

            FitToScreen();
            controller.SelectionChanged += Highlight;
            Highlight(controller.SelectedSlot);

            if (controller.Wallet != null) controller.Wallet.Changed += OnWalletChanged;
            RefreshAffordability();
        }

        // Yuvalar ekrana sığmazsa hepsini eşit daraltır (silah eklendikçe çubuk taşmasın)
        void FitToScreen()
        {
            var bar = (RectTransform)transform;
            var parent = bar.parent as RectTransform;
            var layout = GetComponent<HorizontalLayoutGroup>();
            var templateElement = slotTemplate.GetComponent<LayoutElement>();
            if (parent == null || layout == null || templateElement == null || _backgrounds.Count == 0) return;

            int n = _backgrounds.Count;
            float available = parent.rect.width - Mathf.Abs(bar.anchoredPosition.x) * 2f - layout.padding.horizontal;
            float width = Mathf.Min(templateElement.preferredWidth, (available - layout.spacing * (n - 1)) / n);
            foreach (Image background in _backgrounds)
            {
                var element = background.GetComponent<LayoutElement>();
                if (element != null) element.preferredWidth = width;
            }
        }

        void OnWalletChanged(Team team, int amount)
        {
            if (team == controller.Team) RefreshAffordability();
        }

        // Parası yetmeyen yapılar soluk görünür
        void RefreshAffordability()
        {
            for (int i = 0; i < _groups.Count; i++)
                _groups[i].alpha = controller.CanAfford(controller.Slots[i]) ? 1f : 0.4f;
        }

        void OnDestroy()
        {
            if (controller == null) return;
            controller.SelectionChanged -= Highlight;
            if (controller.Wallet != null) controller.Wallet.Changed -= OnWalletChanged;
        }

        void Highlight(int index)
        {
            for (int i = 0; i < _backgrounds.Count; i++)
                _backgrounds[i].color = i == index ? selectedColor : normalColor;
        }

        static void SetText(GameObject slot, string childName, string value)
        {
            Transform child = slot.transform.Find(childName);
            if (child != null) child.GetComponent<Text>().text = value;
        }
    }
}
