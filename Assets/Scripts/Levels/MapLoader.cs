using System;
using CannonDeepSea.EnvironmentSystem;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Levels
{
    /// <summary>
    /// Seçili haritayı sahneye uygular: zemin şekli, biyom materyalleri ve akıntı ayarları.
    /// Zeminden önce çalışır, böylece zemin ilk kurulumda doğru haritayı okur.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MapLoader : MonoBehaviour
    {
        [SerializeField] MapData map;
        [SerializeField] DestructibleTerrain terrain;
        [SerializeField] SpriteRenderer waterRenderer;
        [SerializeField] WaterCurrent current;

        /// <summary>Yeni harita uygulandığında tetiklenir.</summary>
        public event Action<MapData> Loaded;

        public MapData Current => map;

        void Awake()
        {
            // Menüden bir harita seçildiyse o yüklenir
            if (CannonDeepSea.Meta.MatchSetup.Map != null) map = CannonDeepSea.Meta.MatchSetup.Map;

            // Zemini yeniden kurma: DestructibleTerrain kendi Awake'inde kuracak.
            Apply(rebuildTerrain: false);
        }

        /// <summary>Oyun sırasında başka bir haritaya geçer.</summary>
        public void Load(MapData newMap)
        {
            map = newMap;
            Apply(rebuildTerrain: true);
        }

        [ContextMenu("Haritayı Uygula")]
        public void ApplyInEditor() => Apply(rebuildTerrain: true);

        void Apply(bool rebuildTerrain)
        {
            if (map == null || map.map == null || terrain == null) return;

            var terrainRenderer = terrain.GetComponent<SpriteRenderer>();
            terrainRenderer.sprite = map.map;

            BiomeData biome = map.biome;
            if (biome != null)
            {
                if (biome.terrainMaterial != null) terrainRenderer.sharedMaterial = biome.terrainMaterial;
                if (waterRenderer != null && biome.waterMaterial != null) waterRenderer.sharedMaterial = biome.waterMaterial;
                if (current != null) current.Configure(biome.currentMaxStrength, biome.currentChangeInterval);
            }

            terrain.SetMap(map.map.texture, rebuildTerrain);
            Loaded?.Invoke(map);
        }
    }
}
