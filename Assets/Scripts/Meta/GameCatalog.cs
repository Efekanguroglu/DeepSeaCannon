using System;
using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Levels;
using CannonDeepSea.Submarine;
using UnityEngine;

namespace CannonDeepSea.Meta
{
    [Serializable]
    public struct SkinOffer
    {
        public SubmarineSkin skin;
        [Min(0)] public int price;
    }

    [Serializable]
    public struct MapOffer
    {
        public MapData map;
        [Tooltip("0 = baştan açık.")]
        [Min(0)] public int price;
    }

    /// <summary>
    /// Oyunun içerik kataloğu: hikaye bölgeleri, kaptanlar, mağazadaki görünümler ve haritalar.
    /// Hem menü hem oyun sahnesi buradan okur; ilerleme ve sahiplik kontrolleri de buradadır.
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Oyun Kataloğu", fileName = "OyunKatalogu")]
    public sealed class GameCatalog : ScriptableObject
    {
        public List<RegionData> regions = new List<RegionData>();
        public List<CaptainData> captains = new List<CaptainData>();
        public List<SkinOffer> skins = new List<SkinOffer>();
        public List<MapOffer> maps = new List<MapOffer>();

        [Header("Hazırlık (maç öncesi deste)")]
        public List<StrategyData> strategies = new List<StrategyData>();
        [Tooltip("Destesine alınabilecek bütün yapılar, menüde bu sırayla.")]
        public List<BuildingDefinition> deckPool = new List<BuildingDefinition>();
        [Min(1)] public int deckSize = 8;

        [Header("Ödüller (altın)")]
        public int winBase = 40;
        public int winPerDifficulty = 20;
        public int firstClearBonus = 50;
        public int lossReward = 10;

        // ---------------- Kaptan ve görünüm ----------------

        public CaptainData SelectedCaptain
        {
            get
            {
                string id = SaveSystem.Data.selectedCaptain;
                foreach (CaptainData c in captains) if (c != null && c.name == id) return c;
                return captains.Count > 0 ? captains[0] : null;
            }
        }

        public StrategyData SelectedStrategy
        {
            get
            {
                string id = SaveSystem.Data.selectedStrategy;
                foreach (StrategyData s in strategies) if (s != null && s.name == id) return s;
                return strategies.Count > 0 ? strategies[strategies.Count - 1] : null;
            }
        }

        /// <summary>Kayıtlı deste; boşsa seçili stratejinin önerisi.</summary>
        public List<BuildingDefinition> CurrentDeck()
        {
            var deck = new List<BuildingDefinition>();
            foreach (string id in SaveSystem.Data.deck)
                foreach (BuildingDefinition d in deckPool)
                    if (d != null && d.name == id && !deck.Contains(d)) deck.Add(d);
            if (deck.Count == 0 && SelectedStrategy != null) deck.AddRange(SelectedStrategy.buildings);
            if (deck.Count > deckSize) deck.RemoveRange(deckSize, deck.Count - deckSize);
            return deck;
        }

        public void SaveDeck(List<BuildingDefinition> deck)
        {
            SaveSystem.Data.deck.Clear();
            foreach (BuildingDefinition d in deck) if (d != null) SaveSystem.Data.deck.Add(d.name);
            SaveSystem.Save();
        }

        /// <summary>Stratejiyi seçer ve desteyi onun önerisine sıfırlar.</summary>
        public void SelectStrategy(StrategyData strategy)
        {
            if (strategy == null) return;
            SaveSystem.Data.selectedStrategy = strategy.name;
            SaveDeck(strategy.buildings);
        }

        public SubmarineSkin SelectedSkin
        {
            get
            {
                string id = SaveSystem.Data.selectedSkin;
                foreach (SkinOffer s in skins) if (s.skin != null && s.skin.name == id && OwnsSkin(s)) return s.skin;
                return skins.Count > 0 ? skins[0].skin : null;
            }
        }

        public bool OwnsSkin(SkinOffer offer) => offer.skin != null && (SaveSystem.IsAdmin || offer.price == 0 || SaveSystem.Data.ownedSkins.Contains(offer.skin.name));

        public bool TryBuySkin(SkinOffer offer)
        {
            if (OwnsSkin(offer) || !SaveSystem.TrySpendGold(offer.price)) return false;
            SaveSystem.Data.ownedSkins.Add(offer.skin.name);
            SaveSystem.Data.selectedSkin = offer.skin.name;
            SaveSystem.Save();
            return true;
        }

        public void SelectSkin(SkinOffer offer)
        {
            if (!OwnsSkin(offer)) return;
            SaveSystem.Data.selectedSkin = offer.skin.name;
            SaveSystem.Save();
        }

        // ---------------- Haritalar ----------------

        public int PriceOf(MapData map)
        {
            foreach (MapOffer m in maps) if (m.map == map) return m.price;
            return 0;
        }

        /// <summary>Serbest maçta oynanabilir mi: baştan açık, satın alınmış ya da hikayede kazanılmış.</summary>
        public bool OwnsMap(MapData map)
        {
            if (map == null) return false;
            SaveData d = SaveSystem.Data;
            return SaveSystem.IsAdmin || PriceOf(map) == 0 || d.ownedMaps.Contains(map.name) || d.clearedMaps.Contains(map.name);
        }

        public bool TryBuyMap(MapData map)
        {
            if (OwnsMap(map) || !SaveSystem.TrySpendGold(PriceOf(map))) return false;
            SaveSystem.Data.ownedMaps.Add(map.name);
            SaveSystem.Save();
            return true;
        }

        // ---------------- Hikaye ----------------

        public bool IsCleared(MapData map) => map != null && SaveSystem.Data.clearedMaps.Contains(map.name);

        public bool IsRegionCleared(int index)
        {
            if (index < 0 || index >= regions.Count) return false;
            foreach (MapData m in regions[index].maps) if (!IsCleared(m)) return false;
            return true;
        }

        public bool IsRegionUnlocked(int index) => SaveSystem.IsAdmin || index == 0 || IsRegionCleared(index - 1);

        public int RegionOf(MapData map)
        {
            for (int i = 0; i < regions.Count; i++) if (regions[i] != null && regions[i].maps.Contains(map)) return i;
            return -1;
        }

        /// <summary>Kazanılan maçın ödülü: zorluğa göre altın, hikayede ilk kez kazanılan haritaya ek ödül.</summary>
        public int WinReward(int difficulty, bool firstClear) => winBase + winPerDifficulty * Mathf.Max(0, difficulty) + (firstClear ? firstClearBonus : 0);
    }
}
