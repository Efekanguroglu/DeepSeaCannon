using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>İnşa menüsünün kategorileri.</summary>
    public enum BuildCategory { Ekonomi, Savunma, Saldiri, Destek }

    public static class BuildCategories
    {
        public static readonly BuildCategory[] All = { BuildCategory.Ekonomi, BuildCategory.Savunma, BuildCategory.Saldiri, BuildCategory.Destek };

        public static string Name(BuildCategory c) => c switch
        {
            BuildCategory.Ekonomi => "Ekonomi",
            BuildCategory.Savunma => "Savunma",
            BuildCategory.Saldiri => "Saldırı",
            _ => "Destek"
        };

        public static UnityEngine.Color Color(BuildCategory c) => c switch
        {
            BuildCategory.Ekonomi => new UnityEngine.Color(1f, 0.84f, 0.42f, 1f),
            BuildCategory.Savunma => new UnityEngine.Color(0.5f, 0.92f, 1f, 1f),
            BuildCategory.Saldiri => new UnityEngine.Color(1f, 0.52f, 0.48f, 1f),
            _ => new UnityEngine.Color(0.78f, 0.66f, 1f, 1f)
        };
    }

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

        [Tooltip("İnşa çarkında ve önizlemede görünen çizim (yapının tamamı, alt orta pivotlu). Menüden üretilir.")]
        public Sprite icon;

        [Tooltip("İnşa çarkında görünen kısa açıklama.")]
        [TextArea] public string description;

        [Tooltip("0'dan büyükse yapı ancak bu uzaklık içinde boşta bir inci taşı varken kurulabilir (Şamandıra).")]
        [Min(0f)] public float stoneReach;

        [Tooltip("Takım başına yalnız bir tane kurulabilir (Cephanelik).")]
        public bool unique;

        [Header("İnşa menüsü")]
        [Tooltip("İnşa çarkında ve alt çubukta hangi kategoride durur.")]
        public BuildCategory category = BuildCategory.Ekonomi;

        [Tooltip("Suda yüzer: zemine değil, denizaltının altındaki suya kurulur; yerçekimi yoktur.")]
        public bool floating;
    }
}
