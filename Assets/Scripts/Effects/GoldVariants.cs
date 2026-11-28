using System;
using System.Collections.Generic;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Silah parçalarının altın (en üst seviye) çizimleri: normal sprite → altın sprite.
    /// Resources/AltinGorunumler varlığında durur; çizim aracı (BuildingArt) doldurur.
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Altın Görünümler", fileName = "AltinGorunumler")]
    public sealed class GoldVariants : ScriptableObject
    {
        [Serializable]
        public struct Pair
        {
            public Sprite normal;
            public Sprite gold;
        }

        public List<Pair> pairs = new List<Pair>();

        static GoldVariants s_instance;
        static Dictionary<Sprite, Sprite> s_map;

        public static Sprite GoldOf(Sprite normal)
        {
            if (normal == null) return null;
            if (s_map == null)
            {
                s_instance = Resources.Load<GoldVariants>("AltinGorunumler");
                s_map = new Dictionary<Sprite, Sprite>();
                if (s_instance != null)
                    foreach (Pair p in s_instance.pairs)
                        if (p.normal != null && p.gold != null) s_map[p.normal] = p.gold;
            }
            return s_map.TryGetValue(normal, out Sprite gold) ? gold : null;
        }
    }
}
