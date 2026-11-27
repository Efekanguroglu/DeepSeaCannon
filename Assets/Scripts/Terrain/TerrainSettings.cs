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
        [Tooltip("Krater kenarındaki pikseller koyulaşsın mı?")]
        public bool tintCraterRim = true;

        [Tooltip("Krater kenarı rengi.")]
        public Color craterRimColor = new Color(0.45f, 0.32f, 0.18f, 1f);

        [Tooltip("Krater kenarının kalınlığı (hücre).")]
        [Min(0f)] public float craterRimWidth = 1.5f;
    }
}
