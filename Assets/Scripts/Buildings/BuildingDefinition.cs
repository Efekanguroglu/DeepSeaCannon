using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Bir yapı türü: hangi prefab, fiyatı, canı, kapladığı alan ve etki alanına katkısı.
    /// </summary>
    [CreateAssetMenu(fileName = "Building", menuName = "Cannon DeepSea/Building Definition")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        public string displayName = "Yapı";

        [Tooltip("İnşa edilecek prefab (Building bileşeni olmalı).")]
        public Building prefab;

        [Tooltip("İnci cinsinden fiyat (ekonomi gelince kullanılacak).")]
        [Min(0)] public int cost = 10;

        [Min(1f)] public float maxHealth = 100f;

        [Tooltip("Bu yapının etki alanına eklediği yarıçap (birim). 0 = alan genişletmez.")]
        [Min(0f)] public float influenceRadius = 2.5f;

        [Tooltip("Yapının kapladığı alan (birim): genişlik, yükseklik.")]
        public Vector2 size = new Vector2(1f, 1f);

        [Tooltip("Karargâh mı? Takımın karargâhı yıkılınca maçı kaybeder.")]
        public bool isHeadquarters;

        [Tooltip("Arayüzdeki simgenin ve yer tutucu çizimin rengi.")]
        public Color tint = Color.white;
    }
}
