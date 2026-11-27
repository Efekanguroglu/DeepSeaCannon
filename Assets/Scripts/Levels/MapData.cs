using CannonDeepSea.EnvironmentSystem;
using UnityEngine;

namespace CannonDeepSea.Levels
{
    /// <summary>
    /// Bir harita: şekli (PNG), biyomu ve bölüm açılış cümlesi.
    /// </summary>
    [CreateAssetMenu(fileName = "Map", menuName = "Cannon DeepSea/Map")]
    public sealed class MapData : ScriptableObject
    {
        public string displayName;

        [Tooltip("Bölüm açılırken gösterilecek kısa cümle.")]
        [TextArea] public string intro;

        public BiomeData biome;

        [Tooltip("Harita: renkli PNG, saydam alanlar boş. Assets/Sprites/Terrain klasöründe olmalı.")]
        public Sprite map;
    }
}
