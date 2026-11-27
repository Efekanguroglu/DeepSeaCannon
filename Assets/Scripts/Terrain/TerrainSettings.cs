using UnityEngine;

namespace CannonDeepSea.TerrainSystem
{
    /// <summary>
    /// Zeminin ayarları. Kod değiştirmeden Inspector'dan ayarlanır.
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainSettings", menuName = "Cannon DeepSea/Terrain Settings")]
    public sealed class TerrainSettings : ScriptableObject
    {
        [Header("Izgara")]
        [Tooltip("Haritadaki bir pikselin dünya birimi cinsinden boyu. 0.1 = 1 birimde 10 piksel. Harita sprite'ının Pixels Per Unit değeri 1 / cellSize olmalı.")]
        [Min(0.01f)] public float cellSize = 0.1f;

        [Tooltip("Collider'lar bu kadar hücrelik parçalara bölünür. Oyulunca yalnızca etkilenen parçalar yeniden kurulur.")]
        [Min(8)] public int chunkSize = 32;

        [Tooltip("Alfa değeri bunun üstündeki pikseller katı zemin sayılır.")]
        [Range(0.01f, 1f)] public float solidAlphaThreshold = 0.5f;

        [Header("Krater görünümü")]
        [Tooltip("Krater kenarı yanık izi alsın mı?")]
        public bool tintCraterRim = true;

        [Tooltip("Her patlamanın kenara eklediği yanık miktarı (0–1). Renk, zemin materyalindeki Yanık Rengi'nden gelir.")]
        [Range(0f, 1f)] public float craterScorch = 0.45f;

        [Tooltip("Krater kenarının kalınlığı (hücre).")]
        [Min(0f)] public float craterRimWidth = 2f;
    }
}
