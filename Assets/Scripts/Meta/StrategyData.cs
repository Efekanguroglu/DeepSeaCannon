using System.Collections.Generic;
using CannonDeepSea.Buildings;
using UnityEngine;

namespace CannonDeepSea.Meta
{
    /// <summary>
    /// Maç öncesi seçilen oyun tarzı: kısa açıklaması ve önerdiği yapı destesi.
    /// Oyuncu desteyi Hazırlık ekranında değiştirebilir; rakip stratejiyi olduğu gibi kullanır.
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Strateji", fileName = "Strateji")]
    public sealed class StrategyData : ScriptableObject
    {
        public string displayName = "Strateji";
        [Tooltip("Kartın altındaki tek satırlık slogan.")]
        public string motto;
        [TextArea] public string description;
        public Color color = Color.white;
        [Tooltip("Kartta gösterilen simge (genelde destenin öne çıkan yapısı).")]
        public Sprite icon;
        [Tooltip("Önerilen deste, menüde ve rakipte bu sırayla.")]
        public List<BuildingDefinition> buildings = new List<BuildingDefinition>();
    }
}
