using System.Collections.Generic;
using CannonDeepSea.AI;
using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>
    /// Maç öncesi seçim: harita bilgisi, kaptan (pasif ve yeteneğiyle) ve rakip zorluğu. Başla ile oyun sahnesi açılır.
    /// Seçimler kayda yazılır; bir sonraki maçta aynısı seçili gelir.
    /// </summary>
    public sealed class PreMatchView : MonoBehaviour
    {
        [SerializeField] MenuController menu;
        [SerializeField] AiDifficultySet difficulties;
        [SerializeField] Text mapName;
        [SerializeField] Text mapIntro;
        [SerializeField] Text modeLabel;
        [SerializeField] Button captainTemplate;
        [SerializeField] Button difficultyTemplate;
        [SerializeField] Button startButton;
        [SerializeField] SkinPreview skinPreview;
        [SerializeField] Color normalColor = new Color(0.08f, 0.14f, 0.27f, 0.95f);
        [SerializeField] Color selectedColor = new Color(0.2f, 0.52f, 0.8f, 1f);

        MapData _map;
        MatchMode _mode;
        int _region;
        readonly List<Button> _captainButtons = new List<Button>();
        readonly List<Button> _difficultyButtons = new List<Button>();

        public void Configure(MapData map, MatchMode mode, int region)
        {
            _map = map;
            _mode = mode;
            _region = region;
        }

        void OnEnable()
        {
            GameCatalog catalog = menu.Catalog;
            if (catalog == null || _map == null) return;
            if (mapName != null) mapName.text = _map.displayName;
            if (mapIntro != null) mapIntro.text = "“" + _map.intro + "”";
            if (modeLabel != null) modeLabel.text = _mode == MatchMode.Story ? "Hikaye · " + catalog.regions[_region].displayName : "Serbest maç";
            if (skinPreview != null) skinPreview.Apply(catalog.SelectedSkin);
            BuildCaptains(catalog);
            BuildDifficulties();
            if (startButton != null) MenuWidgets.OnClick(startButton, () => menu.OpenLoadout(_map, _mode, _region));
        }

        void BuildCaptains(GameCatalog catalog)
        {
            captainTemplate.gameObject.SetActive(false);
            MenuWidgets.ClearClones(captainTemplate.transform.parent, captainTemplate.gameObject);
            _captainButtons.Clear();
            CaptainData selected = catalog.SelectedCaptain;
            foreach (CaptainData captain in catalog.captains)
            {
                Button card = MenuWidgets.Clone(captainTemplate);
                card.name = captain.displayName;
                MenuWidgets.SetText(card, "Ad", captain.displayName);
                MenuWidgets.SetText(card, "Unvan", captain.title);
                MenuWidgets.SetText(card, "Pasif", "<b>Pasif:</b> " + captain.passiveText);
                MenuWidgets.SetText(card, "Yetenek", "<b>V · " + captain.abilityName + ":</b> " + captain.abilityText + " (" + Mathf.RoundToInt(captain.cooldown) + " sn)");
                MenuWidgets.SetColor(card, "Şerit", captain.color);
                Transform emblem = card.transform.Find("Amblem");
                if (emblem != null && emblem.TryGetComponent(out Image image)) { image.sprite = captain.emblem; image.color = Color.white; }
                CaptainData c = captain;
                MenuWidgets.OnClick(card, () =>
                {
                    SaveSystem.Data.selectedCaptain = c.name;
                    SaveSystem.Save();
                    Highlight(_captainButtons, catalog.captains.IndexOf(c));
                });
                _captainButtons.Add(card);
            }
            Highlight(_captainButtons, Mathf.Max(0, catalog.captains.IndexOf(selected)));
        }

        void BuildDifficulties()
        {
            difficultyTemplate.gameObject.SetActive(false);
            MenuWidgets.ClearClones(difficultyTemplate.transform.parent, difficultyTemplate.gameObject);
            _difficultyButtons.Clear();
            int count = difficulties != null ? difficulties.Count : 4;
            for (int i = 0; i < count; i++)
            {
                Button b = MenuWidgets.Clone(difficultyTemplate);
                AiDifficulty d = difficulties != null ? difficulties.Get(i) : null;
                MenuWidgets.SetText(b, "Ad", d != null ? d.displayName : (i + 1).ToString());
                int index = i;
                MenuWidgets.OnClick(b, () =>
                {
                    SaveSystem.Data.difficulty = index;
                    SaveSystem.Save();
                    Highlight(_difficultyButtons, index);
                });
                _difficultyButtons.Add(b);
            }
            Highlight(_difficultyButtons, Mathf.Clamp(SaveSystem.Data.difficulty, 0, count - 1));
        }

        void Highlight(List<Button> buttons, int index)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].targetGraphic != null) buttons[i].targetGraphic.color = i == index ? selectedColor : normalColor;
                MenuWidgets.SetActive(buttons[i], "Seçili", i == index);
            }
        }
    }
}
