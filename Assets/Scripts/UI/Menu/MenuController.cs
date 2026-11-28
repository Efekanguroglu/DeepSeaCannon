using System.Collections.Generic;
using CannonDeepSea.Core;
using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>
    /// Ana menünün yöneticisi: paneller arası geçiş (Esc ile geri), altın göstergesi ve maçı başlatma.
    /// Paneller sahnede hazır durur; her biri kendi içeriğini katalogtan kurar.
    /// </summary>
    public sealed class MenuController : MonoBehaviour
    {
        [SerializeField] GameCatalog catalog;
        [SerializeField] string gameScene = "Prototip_Arazi";
        [SerializeField] Text goldLabel;
        [SerializeField] GameObject mainPanel;
        [SerializeField] RegionMapView regions;
        [SerializeField] FreePlayView freePlay;
        [SerializeField] PreMatchView preMatch;
        [SerializeField] LoadoutView loadout;
        [SerializeField] ShopView shop;
        [SerializeField] HowToPlayView howToPlay;
        [SerializeField] SettingsView settings;

        readonly Stack<GameObject> _history = new Stack<GameObject>();
        GameObject _current;

        public GameCatalog Catalog => catalog;

        void Start()
        {
            Time.timeScale = 1f;
            UiFocus.Captured = false;
            SaveSystem.Changed += RefreshGold;
            RefreshGold();
            foreach (GameObject panel in Panels()) if (panel != null) panel.SetActive(false);
            Open(mainPanel, false);
            if (Screen.fullScreen != SaveSystem.Data.fullscreen) Screen.fullScreen = SaveSystem.Data.fullscreen;
        }

        void OnDestroy() => SaveSystem.Changed -= RefreshGold;

        void Update()
        {
            if (KeyboardInput.CancelPressedThisFrame) Back();
        }

        IEnumerable<GameObject> Panels()
        {
            yield return mainPanel;
            if (regions != null) yield return regions.gameObject;
            if (freePlay != null) yield return freePlay.gameObject;
            if (preMatch != null) yield return preMatch.gameObject;
            if (loadout != null) yield return loadout.gameObject;
            if (shop != null) yield return shop.gameObject;
            if (howToPlay != null) yield return howToPlay.gameObject;
            if (settings != null) yield return settings.gameObject;
        }

        void RefreshGold()
        {
            if (goldLabel != null) goldLabel.text = SaveSystem.Data.gold.ToString();
        }

        void Open(GameObject panel, bool remember = true)
        {
            if (panel == null) return;
            if (_current != null)
            {
                if (remember) _history.Push(_current);
                _current.SetActive(false);
            }
            _current = panel;
            _current.SetActive(true);
        }

        public void Back()
        {
            if (_history.Count == 0) return;
            if (_current != null) _current.SetActive(false);
            _current = _history.Pop();
            _current.SetActive(true);
        }

        public void OpenStory() => Open(regions.gameObject);
        public void OpenFreePlay() => Open(freePlay.gameObject);
        public void OpenShop() => Open(shop.gameObject);
        public void OpenHowToPlay() => Open(howToPlay.gameObject);
        public void OpenSettings() => Open(settings.gameObject);

        public void OpenPreMatch(MapData map, MatchMode mode, int region)
        {
            preMatch.Configure(map, mode, region);
            Open(preMatch.gameObject);
        }

        /// <summary>Hazırlık ekranı: strateji ve yapı destesi. Ekran yoksa maç hemen başlar.</summary>
        public void OpenLoadout(MapData map, MatchMode mode, int region)
        {
            if (loadout == null)
            {
                StartMatch(map, mode, region, SaveSystem.Data.difficulty);
                return;
            }
            loadout.Configure(map, mode, region);
            Open(loadout.gameObject);
        }

        public void StartMatch(MapData map, MatchMode mode, int region, int difficulty, List<CannonDeepSea.Buildings.BuildingDefinition> deck = null)
        {
            // Hikayede bölgenin ilk haritasına ilk girişte bölge diyaloğu oynar
            bool dialogue = mode == MatchMode.Story && region >= 0 && catalog != null
                && catalog.regions[region].maps.Count > 0 && catalog.regions[region].maps[0] == map && !catalog.IsCleared(map);
            MatchSetup.Set(mode, map, region, difficulty, dialogue);
            MatchSetup.PlayerDeck = deck != null ? deck : catalog != null ? catalog.CurrentDeck() : null;
            GameSettings.DifficultyIndex = difficulty;
            SceneManager.LoadScene(gameScene);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
