using System;
using System.Collections.Generic;

namespace CannonDeepSea.Meta
{
    /// <summary>
    /// Kalıcı oyuncu kaydı: altın, sahip olunan görünümler ve haritalar, hikaye ilerlemesi, seçili kaptan ve ayarlar.
    /// JSON olarak saklanır (SaveSystem). Alan eklerken varsayılan değer vermek eski kayıtları bozmaz.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;

        public int gold;
        public int totalGoldEarned;
        public int wins;
        public int losses;

        public string selectedSkin = "";
        public List<string> ownedSkins = new List<string>();
        public List<string> ownedMaps = new List<string>();

        /// <summary>Hikayede kazanılmış haritalar (MapData adları).</summary>
        public List<string> clearedMaps = new List<string>();

        public string selectedCaptain = "";
        public int difficulty = 1;

        /// <summary>Hazırlık ekranında seçilen strateji (StrategyData adı) ve yapı destesi (BuildingDefinition adları).</summary>
        public string selectedStrategy = "";
        public List<string> deck = new List<string>();

        public float masterVolume = 0.9f;
        public float musicVolume = 0.6f;
        public float sfxVolume = 0.9f;
        public bool screenShake = true;
        public bool fullscreen = true;

        public bool seenHowToPlay;

        /// <summary>Yönetici: her şey açık (yayın sürümünde elle açılır).</summary>
        public bool admin;
    }
}
