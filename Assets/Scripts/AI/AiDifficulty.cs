using UnityEngine;

namespace CannonDeepSea.AI
{
    /// <summary>
    /// Rakibin bir zorluk seviyesi: ne kadar isabetli, ne kadar hızlı ve ne kadar dikkatli oynadığı.
    /// Kolay / Normal / Zor / Çok Zor birer varlıktır (Data/AI); değerleri Inspector'dan ayarlanır.
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Yapay Zeka/Zorluk", fileName = "Zorluk")]
    public sealed class AiDifficulty : ScriptableObject
    {
        public string displayName = "Normal";
        [TextArea(2, 4)] public string description;

        [Header("Topçu")]
        [Tooltip("Yeni bir hedefe ilk atışta bilerek verilen sapma (birim).")]
        [Min(0f)] public float initialError = 3.5f;

        [Tooltip("Aynı hedefe her atıştan sonra sapma bu oranla küçülür.")]
        [Range(0f, 1f)] public float errorDecay = 0.6f;

        [Tooltip("Her atışa eklenen rastgele dağılım (birim). Kolayda hep biraz ıskalar.")]
        [Min(0f)] public float scatter = 0.6f;

        [Tooltip("Akıntıyı hesaba ne kadar katar (0: hiç, 1: tamamen). Eksik kalanı atış atış düzeltir.")]
        [Range(0f, 1f)] public float currentAwareness = 0.5f;

        [Tooltip("Iskanın ne kadarını bir sonraki atışta düzeltir.")]
        [Range(0f, 1f)] public float learnRate = 0.7f;

        [Tooltip("Kule hazır olduktan sonra ateş etmeden önce düşünme süresi (sn): en az / en çok.")]
        public Vector2 thinkTime = new Vector2(1.2f, 2.5f);

        [Tooltip("Namluyu hedefe çevirme süresi (sn). Oyuncu atışın geldiğini görebilsin.")]
        [Min(0f)] public float aimTime = 0.8f;

        [Tooltip("Açıksa yalnızca denizaltısının yanındaki kuleyle ateş eder (oyuncu gibi). Kapalıysa tüm kuleleri aynı anda kullanır.")]
        public bool mustVisitTowerToFire = true;

        [Header("İnşaatçı")]
        [Tooltip("Bir yapıyı kurduktan sonra yenisine geçmeden önceki mola (sn): en az / en çok.")]
        public Vector2 buildPause = new Vector2(3f, 5f);

        [Header("Kaptan")]
        [Tooltip("Canı bu oranın altına düşen yapısını onarmaya gider.")]
        [Range(0f, 1f)] public float repairThreshold = 0.6f;

        [Tooltip("Ne sıklıkla yeniden karar verir (sn).")]
        [Min(0.05f)] public float decisionInterval = 0.7f;

        [Tooltip("Denizaltısının hız çarpanı.")]
        [Min(0.1f)] public float submarineSpeed = 1f;

        [Header("Savunma")]
        [Tooltip("Denizaltısına yakın gelen düşman mermisini savuşturma olasılığı (her mermi için bir kez).")]
        [Range(0f, 1f)] public float parryChance = 0.2f;
    }
}
