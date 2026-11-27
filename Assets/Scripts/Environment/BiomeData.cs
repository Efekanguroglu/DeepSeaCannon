using UnityEngine;

namespace CannonDeepSea.EnvironmentSystem
{
    /// <summary>Biyomun zeminindeki vurgu deseni: dağınık lekeler ya da ince damarlar.</summary>
    public enum AccentPattern
    {
        Spots,
        Veins
    }

    /// <summary>
    /// Bir deniz biyomu: görünüm materyalleri ve akıntı karakteri.
    /// Renk paleti materyallerin içindedir; Inspector'dan materyal üzerinden değiştirilir.
    /// </summary>
    [CreateAssetMenu(fileName = "Biome", menuName = "Cannon DeepSea/Biome")]
    public sealed class BiomeData : ScriptableObject
    {
        public string displayName;
        [TextArea] public string description;

        [Header("Görünüm")]
        [Tooltip("Zemin materyali (Anime Terrain): katman renkleri, kontur, ışık kenarı.")]
        public Material terrainMaterial;
        [Tooltip("Su materyali (Anime Water): su renkleri, ışık huzmeleri, spiraller.")]
        public Material waterMaterial;

        [Header("Akıntı")]
        [Min(0f)] public float currentMaxStrength = 3f;
        [Tooltip("Akıntı kaç saniyede bir değişir. 0 = sabit.")]
        [Min(0f)] public float currentChangeInterval = 8f;
    }
}
