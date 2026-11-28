using CannonDeepSea.Core;
using CannonDeepSea.Levels;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CannonDeepSea.Meta
{
    /// <summary>
    /// Maç bitince ödülü verir ve kaydeder: kazanınca zorluğa göre altın, hikayede ilk kez kazanılan haritaya ek altın
    /// ve harita "kazanıldı" işareti (bölge açılması buna bakar). Kaybedince teselli altını.
    /// Sonuç yazısının altına kazanılanı ve tuşları yazar; M ile menüye döner.
    /// </summary>
    public sealed class MatchRewards : MonoBehaviour
    {
        [SerializeField] GameCatalog catalog;
        [SerializeField] MatchController match;
        [SerializeField] MapLoader mapLoader;
        [SerializeField] Text resultSubtitle;
        [SerializeField] string menuScene = "AnaMenu";

        public int LastReward { get; private set; }

        void OnEnable()
        {
            if (match != null) match.Ended += OnEnded;
        }

        void OnDisable()
        {
            if (match != null) match.Ended -= OnEnded;
        }

        void Update()
        {
            if (match == null || match.State == MatchController.MatchState.Playing || match.State == MatchController.MatchState.Preparing) return;
            if (KeyboardInput.MenuPressedThisFrame) GoToMenu();
        }

        public void GoToMenu()
        {
            Time.timeScale = 1f;
            MatchSetup.Clear();
            if (Application.CanStreamedLevelBeLoaded(menuScene)) SceneManager.LoadScene(menuScene);
        }

        void OnEnded(MatchController.MatchState result)
        {
            SaveData data = SaveSystem.Data;
            MapData map = mapLoader != null ? mapLoader.Current : MatchSetup.Map;
            bool story = MatchSetup.Mode == MatchMode.Story;
            int difficulty = GameSettings.DifficultyIndex;
            string extra = "";

            if (result == MatchController.MatchState.Won)
            {
                data.wins++;
                bool firstClear = story && map != null && !data.clearedMaps.Contains(map.name);
                int regionBefore = UnlockedRegions();
                if (story && map != null && !data.clearedMaps.Contains(map.name)) data.clearedMaps.Add(map.name);
                LastReward = catalog != null ? catalog.WinReward(difficulty, firstClear) : 40;
                int regionAfter = UnlockedRegions();
                if (catalog != null && regionAfter > regionBefore && regionAfter - 1 < catalog.regions.Count)
                    extra = "\nYeni bölge açıldı: " + catalog.regions[regionAfter - 1].displayName;
            }
            else
            {
                data.losses++;
                LastReward = catalog != null ? catalog.lossReward : 10;
            }

            SaveSystem.AddGold(LastReward); // kaydı da yazar

            if (resultSubtitle != null)
            {
                string head = result == MatchController.MatchState.Won ? "Rakibin kalesi dibe gömüldü." : "Kalen yıkıldı.";
                resultSubtitle.text = head + "   +" + LastReward + " altın" + extra + "\nR: Yeniden oyna    M: Menü";
            }
        }

        int UnlockedRegions()
        {
            if (catalog == null) return 0;
            int n = 0;
            for (int i = 0; i < catalog.regions.Count; i++) if (catalog.IsRegionUnlocked(i)) n = i + 1;
            return n;
        }
    }
}
