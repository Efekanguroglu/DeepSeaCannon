using System.Collections.Generic;
using CannonDeepSea.AI;
using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Submarine;
using CannonDeepSea.UI;
using UnityEngine;

namespace CannonDeepSea.Meta
{
    /// <summary>
    /// Oyun sahnesini menüdeki seçime göre kurar: oyuncunun denizaltı görünümü, zorluk ve (hikayede) bölge diyaloğu.
    /// Harita MapLoader tarafından seçimden okunur. Sahne doğrudan açılmışsa (seçim yoksa) zorluk paneli eskisi gibi çıkar.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameSceneSetup : MonoBehaviour
    {
        [SerializeField] GameCatalog catalog;
        [SerializeField] SubmarineSkinView playerSkin;
        [SerializeField] DifficultyPanel difficultyPanel;
        [SerializeField] DialoguePanel dialogue;

        /// <summary>Rakibin bu maç için seçtiği strateji (Hazırlık yoksa boş).</summary>
        public static StrategyData RivalStrategy { get; private set; }

        void Start()
        {
            ApplyDecks();
            if (catalog != null && playerSkin != null && catalog.SelectedSkin != null) playerSkin.Skin = catalog.SelectedSkin;
            ApplyDisplay();

            if (!MatchSetup.HasSetup || difficultyPanel == null) return;

            // Seçim menüden geldi: zorluk paneli gösterilmez
            difficultyPanel.gameObject.SetActive(false);
            int region = MatchSetup.Region;
            if (MatchSetup.PlayDialogue && dialogue != null && catalog != null && region >= 0 && region < catalog.regions.Count)
            {
                MatchSetup.PlayDialogue = false;
                dialogue.Play(catalog.regions[region], catalog.SelectedCaptain, () => difficultyPanel.Choose(MatchSetup.Difficulty));
            }
            else
            {
                difficultyPanel.Choose(MatchSetup.Difficulty);
            }
        }

        // Hazırlık destesi: oyuncunun yapı menüsü yalnız seçtiklerini gösterir, destedeki silahlar açık başlar.
        // Rakip rastgele bir strateji seçip onun destesiyle oynar.
        void ApplyDecks()
        {
            RivalStrategy = null;
            if (!MatchSetup.HasSetup || catalog == null) return;
            var builders = FindObjectsByType<BuildController>(FindObjectsSortMode.None);

            List<BuildingDefinition> player = MatchSetup.PlayerDeck;
            if (player != null && player.Count > 0)
            {
                foreach (BuildController b in builders) if (b.Team == Team.Left) b.UseSlots(player);
                Grant(Team.Left, player);
            }

            if (catalog.strategies.Count == 0) return;
            RivalStrategy = catalog.strategies[Random.Range(0, catalog.strategies.Count)];
            List<BuildingDefinition> rival = RivalStrategy.buildings;
            foreach (BuildController b in builders) if (b.Team == Team.Right) b.UseSlots(rival);
            foreach (AiBuilder ai in FindObjectsByType<AiBuilder>(FindObjectsSortMode.None)) if (ai.Team == Team.Right) ai.Restrict(rival);
            Grant(Team.Right, rival);
        }

        static void Grant(Team team, List<BuildingDefinition> deck)
        {
            Arsenal arsenal = Arsenal.Instance;
            if (arsenal == null) return;
            foreach (BuildingDefinition d in deck) arsenal.Grant(team, arsenal.WeaponFor(d));
        }

        static void ApplyDisplay()
        {
            bool full = SaveSystem.Data.fullscreen;
            if (Screen.fullScreen != full) Screen.fullScreen = full;
        }
    }
}
