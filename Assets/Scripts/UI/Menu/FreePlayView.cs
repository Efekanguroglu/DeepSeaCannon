using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>
    /// Serbest maç: açık haritalardan biri seçilip istenen kaptan ve zorlukla oynanır.
    /// Kilitli harita altınla burada da alınabilir (ya da hikayede kazanılınca açılır).
    /// </summary>
    public sealed class FreePlayView : MonoBehaviour
    {
        [SerializeField] MenuController menu;
        [SerializeField] Button cardTemplate;
        [SerializeField] Text message;

        void OnEnable()
        {
            if (message != null) message.text = "";
            Build();
        }

        void Build()
        {
            GameCatalog catalog = menu.Catalog;
            if (catalog == null || cardTemplate == null) return;
            cardTemplate.gameObject.SetActive(false);
            MenuWidgets.ClearClones(cardTemplate.transform.parent, cardTemplate.gameObject);

            foreach (MapOffer offer in catalog.maps)
            {
                MapData map = offer.map;
                if (map == null) continue;
                Button card = MenuWidgets.Clone(cardTemplate);
                card.name = map.displayName;
                int region = catalog.RegionOf(map);
                bool owned = catalog.OwnsMap(map);
                MenuWidgets.SetText(card, "Ad", map.displayName);
                MenuWidgets.SetText(card, "Bölge", region >= 0 ? catalog.regions[region].displayName : "");
                MenuWidgets.SetText(card, "Durum", owned ? "Oyna" : "Satın al: " + offer.price + " altın");
                MenuWidgets.SetActive(card, "Kilit", !owned);
                if (region >= 0) MenuWidgets.SetColor(card, "Şerit", catalog.regions[region].color);
                MenuWidgets.OnClick(card, () =>
                {
                    if (catalog.OwnsMap(map)) menu.OpenPreMatch(map, MatchMode.Free, catalog.RegionOf(map));
                    else if (catalog.TryBuyMap(map)) Build();
                    else if (message != null) message.text = "Yeterli altın yok. Maç kazanarak altın topla.";
                });
            }
        }
    }
}
