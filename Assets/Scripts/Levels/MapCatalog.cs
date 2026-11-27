using System.Collections.Generic;
using UnityEngine;

namespace CannonDeepSea.Levels
{
    /// <summary>Oyundaki haritaların sıralı listesi. Bölüm seçme ekranı bunu kullanacak.</summary>
    [CreateAssetMenu(fileName = "MapCatalog", menuName = "Cannon DeepSea/Map Catalog")]
    public sealed class MapCatalog : ScriptableObject
    {
        public List<MapData> maps = new List<MapData>();
    }
}
