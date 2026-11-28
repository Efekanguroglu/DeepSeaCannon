using System;
using System.IO;
using UnityEngine;

namespace CannonDeepSea.Meta
{
    /// <summary>
    /// Kaydı okur ve yazar (Application.persistentDataPath/kayit.json). Altın harcama ve kazanma buradan geçer.
    /// Bozuk ya da eski bir kayıt bulunursa yedeğini alıp temiz bir kayıtla başlar.
    /// </summary>
    public static class SaveSystem
    {
        const string FileName = "kayit.json";
        static SaveData s_data;

        /// <summary>
        /// Yönetici (geliştirici): bütün görünümler, haritalar ve bölgeler açık. Editörde ve geliştirme sürümünde
        /// kendiliğinden açıktır; yayınlanan sürümde yalnızca kayıttaki işaretle açılır.
        /// </summary>
        public static bool IsAdmin => Application.isEditor || Debug.isDebugBuild || Data.admin;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Kayıt değişince (altın, sahip olunanlar, ayarlar) tetiklenir.</summary>
        public static event Action Changed;

        public static SaveData Data
        {
            get
            {
                if (s_data == null) Load();
                return s_data;
            }
        }

        public static void Load()
        {
            s_data = null;
            try
            {
                if (File.Exists(FilePath)) s_data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Kayıt okunamadı, yenisi açılıyor: {e.Message}");
                try { File.Copy(FilePath, FilePath + ".bozuk", true); } catch { }
            }
            if (s_data == null) s_data = new SaveData();
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Kayıt yazılamadı: {e.Message}");
            }
            Changed?.Invoke();
        }

        public static void AddGold(int amount)
        {
            if (amount <= 0) return;
            Data.gold += amount;
            Data.totalGoldEarned += amount;
            Save();
        }

        public static bool TrySpendGold(int amount)
        {
            if (amount < 0 || Data.gold < amount) return false;
            Data.gold -= amount;
            Save();
            return true;
        }

        /// <summary>Kaydı sıfırlar (ayarlar korunur).</summary>
        public static void ResetProgress()
        {
            SaveData old = Data;
            s_data = new SaveData
            {
                masterVolume = old.masterVolume,
                musicVolume = old.musicVolume,
                sfxVolume = old.sfxVolume,
                screenShake = old.screenShake,
                fullscreen = old.fullscreen
            };
            Save();
        }
    }
}
