using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>
    /// Hikaye: bölge haritası. Beş bölge derinleşen bir yol üzerinde sıralanır; her bölgede iki harita vardır.
    /// Bir bölgenin iki haritası da kazanılınca sıradaki açılır. Kazanılan haritada işaret çıkar.
    /// </summary>
    public sealed class RegionMapView : MonoBehaviour
    {
        [SerializeField] MenuController menu;
        [SerializeField] RectTransform regionTemplate;
        [Tooltip("Bölgelerin yol üzerindeki yerleri (kabın sol alt köşesine göre, 0–1).")]
        [SerializeField] Vector2[] positions =
        {
            new Vector2(0.12f, 0.72f), new Vector2(0.31f, 0.42f), new Vector2(0.5f, 0.7f), new Vector2(0.69f, 0.4f), new Vector2(0.88f, 0.66f)
        };
        [SerializeField] Color lockedColor = new Color(0.25f, 0.3f, 0.4f, 1f);

        void OnEnable() => Build();

        void Build()
        {
            GameCatalog catalog = menu.Catalog;
            if (catalog == null || regionTemplate == null) return;
            regionTemplate.gameObject.SetActive(false);
            MenuWidgets.ClearClones(regionTemplate.parent, regionTemplate.gameObject);
            var area = (RectTransform)regionTemplate.parent;

            for (int i = 0; i < catalog.regions.Count; i++)
            {
                RegionData region = catalog.regions[i];
                RectTransform card = MenuWidgets.Clone(regionTemplate);
                card.name = "Bölge " + (i + 1);
                Vector2 p = i < positions.Length ? positions[i] : new Vector2((i + 0.5f) / catalog.regions.Count, 0.5f);
                card.anchorMin = card.anchorMax = p;
                card.anchoredPosition = Vector2.zero;

                bool unlocked = catalog.IsRegionUnlocked(i);
                bool cleared = catalog.IsRegionCleared(i);
                MenuWidgets.SetText(card, "Numara", (i + 1).ToString());
                MenuWidgets.SetText(card, "Ad", region.displayName);
                MenuWidgets.SetText(card, "Alt", unlocked ? region.subtitle : "Önceki bölgeyi bitir");
                MenuWidgets.SetColor(card, "Şerit", unlocked ? region.color : lockedColor);
                MenuWidgets.SetActive(card, "Kilit", !unlocked);
                MenuWidgets.SetActive(card, "Tamam", cleared);

                for (int j = 0; j < 2; j++)
                {
                    Transform slot = card.Find("Haritalar/Harita " + (j + 1));
                    if (slot == null) continue;
                    bool exists = j < region.maps.Count;
                    slot.gameObject.SetActive(exists);
                    if (!exists) continue;
                    MapData map = region.maps[j];
                    int regionIndex = i;
                    MenuWidgets.SetText(slot, "Ad", map.displayName);
                    MenuWidgets.SetActive(slot, "Tik", catalog.IsCleared(map));
                    var button = slot.GetComponent<Button>();
                    button.interactable = unlocked;
                    MenuWidgets.OnClick(button, () => menu.OpenPreMatch(map, MatchMode.Story, regionIndex));
                }
            }
        }
    }
}
