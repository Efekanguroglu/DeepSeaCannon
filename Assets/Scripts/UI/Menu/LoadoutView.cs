using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>
    /// Hazırlık ekranı (maçtan hemen önce): oyuncu bir strateji seçer, strateji önerdiği yapıları desteye koyar;
    /// oyuncu yapı kartlarına tıklayarak desteyi değiştirir (en fazla catalog.deckSize). Maçta yapı menüsünde
    /// yalnız destedeki yapılar görünür ve destedeki silahlar açık başlar; böylece oyun içi menü sade kalır.
    /// </summary>
    public sealed class LoadoutView : MonoBehaviour
    {
        [SerializeField] MenuController menu;
        [Tooltip("Harita, mod ve zorluk özeti.")]
        [SerializeField] Text summary;
        [Tooltip("Strateji kartı şablonu. Çocuklar: Seçili, Simge/İkon, Ad, Slogan, Açıklama.")]
        [SerializeField] Button strategyTemplate;
        [Tooltip("Yapı kartı şablonu. Çocuklar: Seçili, Simge/İkon, Tik, Ad, Tür, Açıklama, Fiyat.")]
        [SerializeField] Button buildingTemplate;
        [Tooltip("Deste satırı şablonu. Çocuklar: Simge, Ad, Tür.")]
        [SerializeField] RectTransform deckRowTemplate;
        [SerializeField] Text deckCount;
        [SerializeField] Text warning;
        [SerializeField] Button startButton;
        [SerializeField] Button resetButton;
        [SerializeField] Color warningColor = new Color(1f, 0.62f, 0.5f, 1f);
        [SerializeField] Color okColor = new Color(0.62f, 1f, 0.78f, 1f);

        readonly List<Button> _strategyCards = new List<Button>();
        readonly Dictionary<BuildingDefinition, Button> _buildingCards = new Dictionary<BuildingDefinition, Button>();
        readonly List<GameObject> _rows = new List<GameObject>();
        List<BuildingDefinition> _deck = new List<BuildingDefinition>();
        MapData _map;
        MatchMode _mode;
        int _region;
        float _flashUntil;

        GameCatalog Catalog => menu != null ? menu.Catalog : null;

        public void Configure(MapData map, MatchMode mode, int region)
        {
            _map = map;
            _mode = mode;
            _region = region;
        }

        void OnEnable()
        {
            GameCatalog catalog = Catalog;
            if (catalog == null) return;
            _deck = catalog.CurrentDeck();
            if (summary != null && _map != null)
            {
                string mode = _mode == MatchMode.Story && _region >= 0 ? "Hikaye · " + catalog.regions[_region].displayName : "Serbest maç";
                string captain = catalog.SelectedCaptain != null ? catalog.SelectedCaptain.displayName : "";
                summary.text = _map.displayName.ToUpperInvariant() + "   ·   " + mode + "   ·   " + captain;
            }
            BuildStrategies(catalog);
            BuildBuildings(catalog);
            if (startButton != null) MenuWidgets.OnClick(startButton, StartMatch);
            if (resetButton != null) MenuWidgets.OnClick(resetButton, () =>
            {
                if (catalog.SelectedStrategy != null) _deck = new List<BuildingDefinition>(catalog.SelectedStrategy.buildings);
                Changed();
            });
            Refresh();
        }

        void Update()
        {
            if (warning != null && _flashUntil > 0f && Time.unscaledTime > _flashUntil)
            {
                _flashUntil = 0f;
                Refresh();
            }
        }

        void BuildStrategies(GameCatalog catalog)
        {
            if (strategyTemplate == null) return;
            strategyTemplate.gameObject.SetActive(false);
            MenuWidgets.ClearClones(strategyTemplate.transform.parent, strategyTemplate.gameObject);
            _strategyCards.Clear();
            foreach (StrategyData strategy in catalog.strategies)
            {
                if (strategy == null) continue;
                Button card = MenuWidgets.Clone(strategyTemplate);
                card.name = strategy.displayName;
                MenuWidgets.SetText(card, "Ad", strategy.displayName.ToUpperInvariant());
                MenuWidgets.SetText(card, "Slogan", strategy.motto);
                MenuWidgets.SetText(card, "Açıklama", strategy.description);
                MenuWidgets.SetColor(card, "Slogan", strategy.color);
                SetIcon(card, strategy.icon, Color.Lerp(strategy.color, new Color(0.08f, 0.2f, 0.24f), 0.45f));
                StrategyData s = strategy;
                MenuWidgets.OnClick(card, () =>
                {
                    catalog.SelectStrategy(s);
                    _deck = new List<BuildingDefinition>(s.buildings);
                    Refresh();
                });
                _strategyCards.Add(card);
            }
        }

        void BuildBuildings(GameCatalog catalog)
        {
            if (buildingTemplate == null) return;
            buildingTemplate.gameObject.SetActive(false);
            MenuWidgets.ClearClones(buildingTemplate.transform.parent, buildingTemplate.gameObject);
            _buildingCards.Clear();
            foreach (BuildingDefinition definition in catalog.deckPool)
            {
                if (definition == null || _buildingCards.ContainsKey(definition)) continue;
                Button card = MenuWidgets.Clone(buildingTemplate);
                card.name = definition.displayName;
                BuildCategory category = definition.category;
                MenuWidgets.SetText(card, "Ad", definition.displayName);
                MenuWidgets.SetText(card, "Tür", BuildCategories.Name(category).ToUpperInvariant());
                MenuWidgets.SetColor(card, "Tür", BuildCategories.Color(category));
                MenuWidgets.SetText(card, "Açıklama", (definition.description ?? "").Replace("\n", " "));
                MenuWidgets.SetText(card, "Fiyat", definition.cost + " inci");
                SetIcon(card, definition.icon, Color.Lerp(BuildCategories.Color(category), new Color(0.08f, 0.2f, 0.24f), 0.55f));
                BuildingDefinition d = definition;
                MenuWidgets.OnClick(card, () => Toggle(d));
                _buildingCards[definition] = card;
            }
        }

        static void SetIcon(Button card, Sprite sprite, Color disk)
        {
            Transform icon = card.transform.Find("Simge");
            if (icon == null) return;
            if (icon.TryGetComponent(out Image back)) back.color = disk;
            Transform inner = icon.Find("İkon");
            if (inner != null && inner.TryGetComponent(out Image image))
            {
                image.sprite = sprite;
                image.enabled = sprite != null;
                image.preserveAspect = true;
            }
        }

        void Toggle(BuildingDefinition definition)
        {
            GameCatalog catalog = Catalog;
            if (_deck.Contains(definition)) _deck.Remove(definition);
            else if (_deck.Count < catalog.deckSize) _deck.Add(definition);
            else
            {
                Flash("Deste dolu (" + catalog.deckSize + "). Önce bir kartı çıkar.");
                return;
            }
            Changed();
        }

        void Changed()
        {
            Catalog.SaveDeck(_deck);
            Refresh();
        }

        void Flash(string text)
        {
            if (warning == null) return;
            warning.text = text;
            warning.color = warningColor;
            _flashUntil = Time.unscaledTime + 2.5f;
        }

        int CountOf(BuildCategory category)
        {
            int n = 0;
            foreach (BuildingDefinition d in _deck) if (d != null && d.category == category) n++;
            return n;
        }

        void Refresh()
        {
            GameCatalog catalog = Catalog;
            if (catalog == null) return;

            StrategyData selected = catalog.SelectedStrategy;
            for (int i = 0; i < _strategyCards.Count; i++)
                MenuWidgets.SetActive(_strategyCards[i], "Seçili", i < catalog.strategies.Count && catalog.strategies[i] == selected);

            foreach (KeyValuePair<BuildingDefinition, Button> pair in _buildingCards)
            {
                bool inDeck = _deck.Contains(pair.Key);
                MenuWidgets.SetActive(pair.Value, "Seçili", inDeck);
                MenuWidgets.SetActive(pair.Value, "Tik", inDeck);
                if (pair.Value.TryGetComponent(out CanvasGroup group)) group.alpha = inDeck || _deck.Count < catalog.deckSize ? 1f : 0.55f;
            }

            if (deckCount != null) deckCount.text = _deck.Count + " / " + catalog.deckSize;
            RebuildRows();

            bool economy = CountOf(BuildCategory.Ekonomi) > 0;
            bool attack = CountOf(BuildCategory.Saldiri) > 0;
            if (startButton != null) startButton.interactable = economy && attack;
            if (warning != null && Time.unscaledTime >= _flashUntil)
            {
                _flashUntil = 0f;
                warning.color = economy && attack ? okColor : warningColor;
                warning.text = !economy ? "İnci kazanmak için en az bir ekonomi yapısı al."
                    : !attack ? "Rakibi vurmak için en az bir saldırı yapısı al."
                    : "Hazırsın, kaptan!";
            }
        }

        void RebuildRows()
        {
            if (deckRowTemplate == null) return;
            deckRowTemplate.gameObject.SetActive(false);
            foreach (GameObject row in _rows) if (row != null) Destroy(row);
            _rows.Clear();
            var ordered = new List<BuildingDefinition>(_deck);
            ordered.Sort((a, b) => a.category != b.category ? a.category.CompareTo(b.category) : a.cost.CompareTo(b.cost));
            foreach (BuildingDefinition d in ordered)
            {
                RectTransform row = Instantiate(deckRowTemplate, deckRowTemplate.parent);
                row.gameObject.SetActive(true);
                MenuWidgets.SetText(row, "Ad", d.displayName);
                MenuWidgets.SetText(row, "Tür", BuildCategories.Name(d.category));
                MenuWidgets.SetColor(row, "Tür", BuildCategories.Color(d.category));
                Transform icon = row.Find("Simge");
                if (icon != null && icon.TryGetComponent(out Image image))
                {
                    image.sprite = d.icon;
                    image.enabled = d.icon != null;
                    image.preserveAspect = true;
                }
                if (row.TryGetComponent(out Button remove))
                {
                    BuildingDefinition x = d;
                    MenuWidgets.OnClick(remove, () => Toggle(x));
                }
                _rows.Add(row.gameObject);
            }
        }

        void StartMatch()
        {
            GameCatalog catalog = Catalog;
            catalog.SaveDeck(_deck);
            menu.StartMatch(_map, _mode, _region, SaveSystem.Data.difficulty, new List<BuildingDefinition>(_deck));
        }
    }
}
