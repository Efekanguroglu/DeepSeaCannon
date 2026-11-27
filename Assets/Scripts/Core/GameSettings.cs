using UnityEngine;

namespace CannonDeepSea.Core
{
    /// <summary>
    /// Oyuncunun kalıcı ayarları; oyun kapanınca da kalır.
    /// Şimdilik rakip zorluğu. Ana menü ve ayarlar ekranı gelince ses vb. de buraya eklenecek.
    /// </summary>
    public static class GameSettings
    {
        const string DifficultyKey = "CannonDeepSea.Difficulty";

        /// <summary>Hiç seçim yapılmamışsa: Normal.</summary>
        public const int DefaultDifficulty = 1;

        /// <summary>Seçili zorluğun sırası (0: Kolay, 1: Normal, 2: Zor, 3: Çok Zor).</summary>
        public static int DifficultyIndex
        {
            get => PlayerPrefs.GetInt(DifficultyKey, DefaultDifficulty);
            set
            {
                PlayerPrefs.SetInt(DifficultyKey, value);
                PlayerPrefs.Save();
            }
        }
    }
}
