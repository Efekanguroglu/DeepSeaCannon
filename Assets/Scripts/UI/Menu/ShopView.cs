using System.Collections.Generic;
using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using CannonDeepSea.Submarine;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>
    /// Batık Pazarı: Bay Yengeç'in tezgâhı. Solda "Bugünün Ganimeti" listesi (denizaltı boyaları ve
    /// serbest maç haritaları), ortada raflarda sergilenen denizaltılar, sağda dükkâncının konuşma balonu.
    /// Sahip olunan boyaya tıklamak onu seçer; alınmamış olana tıklamak altınla satın alır.
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] MenuController menu;
        [Tooltip("Sol listedeki kart şablonu. Çocuklar: Seçili, Simge (Önizleme, Rulo), Ad, Açıklama, Durum.")]
        [SerializeField] Button cardTemplate;
        [Tooltip("Sol listedeki ara başlık şablonu.")]
        [SerializeField] Text sectionTemplate;
        [Tooltip("Rafta sergilenen denizaltı şablonu. Çocuklar: Işık, Önizleme, Etiket/Durum, Ad.")]
        [SerializeField] Button shelfTemplate;
        [Tooltip("Rafın orta bölmesindeki yerler (yerel konum).")]
        [SerializeField] Vector2[] shelfPositions = { new Vector2(-288f, 0f), new Vector2(-144f, 0f), new Vector2(0f, 0f), new Vector2(144f, 0f), new Vector2(288f, 0f) };
        [Tooltip("Bay Yengeç'in konuşma balonundaki yazı.")]
        [SerializeField] Text speech;
        [SerializeField] Color ownedColor = new Color(0.62f, 1f, 0.78f, 1f);
        [SerializeField] Color priceColor = new Color(1f, 0.84f, 0.42f, 1f);
        [SerializeField, Min(1f)] float quoteInterval = 7f;
        [SerializeField, TextArea] string[] quotes =
        {
            "Her şeyin bir hikâyesi,\nher hikâyenin bir fiyatı var!",
            "Pazarlık mı? Benim\ntezgâhımda mı? Hah!",
            "Bu boya bir batıktan çıktı,\ndaha kurumadı bile.",
            "Altın parlıyorsa,\nBay Yengeç bakıyordur.",
            "Haritalar eski ama sular\nhâlâ aynı tehlikeli."
        };

        static readonly Dictionary<string, string> SkinBlurbs = new Dictionary<string, string>
        {
            { "Sarı", "Klasik. Her kaptanın ilk göz ağrısı." },
            { "Mercan", "Resifte kamuflaj, limanda gösteriş." },
            { "Nane", "Ferah görünür. Hız aynı, his farklı." },
            { "Gece", "Karanlık sularda bir gölge gibi." },
            { "Altın", "Pahalı mı? Evet. Değer mi? Kesinlikle." }
        };

        readonly List<GameObject> _spawned = new List<GameObject>();
        float _nextQuote;
        int _quote;

        void OnEnable()
        {
            _quote = Random.Range(0, Mathf.Max(1, quotes.Length));
            ShowQuote();
            Build();
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextQuote && quotes.Length > 0)
            {
                _quote = (_quote + 1) % quotes.Length;
                ShowQuote();
            }
        }

        void ShowQuote()
        {
            if (quotes.Length > 0) Say("“" + quotes[_quote % quotes.Length] + "”", quoteInterval);
        }

        void Say(string text, float hold)
        {
            if (speech != null) speech.text = text;
            _nextQuote = Time.unscaledTime + hold;
        }

        void Build()
        {
            foreach (GameObject go in _spawned) if (go != null) Destroy(go);
            _spawned.Clear();
            GameCatalog catalog = menu != null ? menu.Catalog : null;
            if (catalog == null) return;
            if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);
            if (sectionTemplate != null) sectionTemplate.gameObject.SetActive(false);
            if (shelfTemplate != null) shelfTemplate.gameObject.SetActive(false);

            Section("DENİZALTI BOYALARI");
            SubmarineSkin selected = catalog.SelectedSkin;
            int shelf = 0;
            foreach (SkinOffer offer in catalog.skins)
            {
                if (offer.skin == null) continue;
                bool owned = catalog.OwnsSkin(offer);
                bool isSelected = owned && offer.skin == selected;
                string status = isSelected ? "Seçili" : owned ? "Senin · seçmek için tıkla" : offer.price + " altın";
                SkinOffer o = offer;

                Button card = Card(offer.skin.displayName, Blurb(offer.skin.displayName), status, owned ? ownedColor : priceColor, isSelected);
                ShowIcon(card, offer.skin, null);
                MenuWidgets.OnClick(card, () => BuySkin(catalog, o));

                if (shelfTemplate != null && shelf < shelfPositions.Length)
                {
                    Button item = Spawn(shelfTemplate);
                    ((RectTransform)item.transform).anchoredPosition = shelfPositions[shelf++];
                    MenuWidgets.SetText(item, "Ad", offer.skin.displayName);
                    Transform tag = item.transform.Find("Etiket");
                    if (tag != null) MenuWidgets.SetText(tag, "Durum", isSelected ? "SEÇİLİ" : owned ? "SENİN" : offer.price.ToString());
                    MenuWidgets.SetActive(item, "Işık", isSelected);
                    Transform preview = item.transform.Find("Önizleme");
                    if (preview != null && preview.TryGetComponent(out SkinPreview sp)) sp.Apply(offer.skin);
                    MenuWidgets.OnClick(item, () => BuySkin(catalog, o));
                }
            }

            Section("SERBEST MAÇ HARİTALARI");
            foreach (MapOffer offer in catalog.maps)
            {
                if (offer.map == null || offer.price == 0) continue;
                MapData map = offer.map;
                bool owned = catalog.OwnsMap(map);
                int region = catalog.RegionOf(map);
                Color tint = region >= 0 ? catalog.regions[region].color : Color.white;
                Button card = Card(map.displayName, string.IsNullOrEmpty(map.intro) ? "Serbest maçta oynanır." : map.intro,
                    owned ? "Açık" : offer.price + " altın", owned ? ownedColor : priceColor, false);
                ShowIcon(card, null, tint);
                card.interactable = !owned;
                MenuWidgets.OnClick(card, () =>
                {
                    if (catalog.TryBuyMap(map)) Say("“" + map.displayName + " artık senin.\nİyi avlar, kaptan!”", 5f);
                    else Say("“Altın yoksa pazarlık da yok,\nevlat.”", 5f);
                    Build();
                });
            }
        }

        void BuySkin(GameCatalog catalog, SkinOffer offer)
        {
            if (catalog.OwnsSkin(offer))
            {
                catalog.SelectSkin(offer);
                Say("“" + offer.skin.displayName + " sana çok yakıştı!”", 4f);
            }
            else if (catalog.TryBuySkin(offer)) Say("“Gözünü sevdiğim müşteri!\n" + offer.skin.displayName + " artık senin.”", 5f);
            else Say("“Altın yoksa pazarlık da yok,\nevlat.”", 5f);
            Build();
        }

        static string Blurb(string skin) => SkinBlurbs.TryGetValue(skin, out string text) ? text : "Gövde boyası.";

        T Spawn<T>(T template) where T : Component
        {
            T copy = MenuWidgets.Clone(template);
            _spawned.Add(copy.gameObject);
            return copy;
        }

        void Section(string title)
        {
            if (sectionTemplate == null) return;
            Text t = Spawn(sectionTemplate);
            t.text = title;
        }

        Button Card(string title, string description, string status, Color statusColor, bool selected)
        {
            Button card = Spawn(cardTemplate);
            card.name = title;
            MenuWidgets.SetText(card, "Ad", title);
            MenuWidgets.SetText(card, "Açıklama", description);
            MenuWidgets.SetText(card, "Durum", status);
            MenuWidgets.SetColor(card, "Durum", statusColor);
            MenuWidgets.SetActive(card, "Seçili", selected);
            return card;
        }

        static void ShowIcon(Button card, SubmarineSkin skin, Color? mapTint)
        {
            Transform icon = card.transform.Find("Simge");
            if (icon == null) return;
            Transform preview = icon.Find("Önizleme");
            Transform scroll = icon.Find("Rulo");
            if (preview != null)
            {
                preview.gameObject.SetActive(skin != null);
                if (skin != null && preview.TryGetComponent(out SkinPreview sp)) sp.Apply(skin);
            }
            if (scroll != null) scroll.gameObject.SetActive(skin == null);
            if (mapTint.HasValue && icon.TryGetComponent(out Image disk)) disk.color = Color.Lerp(mapTint.Value, new Color(0.78f, 0.58f, 0.4f), 0.5f);
            else if (icon.TryGetComponent(out Image d)) d.color = new Color(0.78f, 0.62f, 0.42f, 1f);
        }
    }
}
