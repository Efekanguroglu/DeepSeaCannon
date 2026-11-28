using UnityEngine;

namespace CannonDeepSea.Meta
{
    public enum CaptainAbility
    {
        /// <summary>Anında inci.</summary>
        PearlRain,
        /// <summary>Bir süre kulelerin dolma süresi kısalır.</summary>
        FireStorm,
        /// <summary>Tüm yapılara can, kubbelere güçlendirme.</summary>
        CoralArmor
    }

    /// <summary>
    /// Bir kaptan: her maçta işleyen bir pasif ve V ile kullanılan bir yetenek.
    /// Kaptanlar oyunun biçimini değiştirir: biri ekonomiyle, biri saldırıyla, biri savunmayla öne çıkar.
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Kaptan", fileName = "Kaptan")]
    public sealed class CaptainData : ScriptableObject
    {
        public string displayName = "Kaptan";
        public string title = "";
        [TextArea(2, 4)] public string story;
        public Color color = Color.white;
        public Sprite emblem;

        [Header("Pasif")]
        [TextArea(1, 3)] public string passiveText;
        [Tooltip("İnci geliri artışı (0.2 = %20).")]
        [Min(0f)] public float incomeBonus;
        [Tooltip("Silah hasarı artışı.")]
        [Min(0f)] public float damageBonus;
        [Tooltip("Denizaltı hız artışı.")]
        [Min(0f)] public float speedBonus;
        [Tooltip("Savuşturma alanı artışı.")]
        [Min(0f)] public float parryRadiusBonus;

        [Header("Yetenek (V)")]
        public CaptainAbility ability;
        public string abilityName = "";
        [TextArea(1, 3)] public string abilityText;
        [Min(1f)] public float cooldown = 50f;
        [Tooltip("İnci miktarı / can miktarı.")]
        [Min(0f)] public float amount = 40f;
        [Tooltip("Etki süresi (sn).")]
        [Min(0f)] public float duration = 8f;
        [Tooltip("Ateş Fırtınası: dolma süresi çarpanı.")]
        [Range(0.1f, 1f)] public float cooldownScale = 0.4f;
    }
}
