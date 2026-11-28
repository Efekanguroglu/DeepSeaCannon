using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Bir mermi türünün ayarları. Her silah kendi verisini kullanır (torpido, matkap, mayın...).
    /// </summary>
    [CreateAssetMenu(fileName = "ProjectileData", menuName = "Cannon DeepSea/Projectile Data")]
    public sealed class ProjectileData : ScriptableObject
    {
        public string displayName = "Torpido";

        [Tooltip("Çarptığı yerde açacağı kraterin yarıçapı (birim).")]
        [Min(0f)] public float craterRadius = 0.8f;

        [Tooltip("Yapılara vereceği hasar (yapılar eklenince kullanılacak).")]
        [Min(0f)] public float damage = 25f;

        [Tooltip("Yerçekiminin etkisi. Su altında 1'den az olabilir.")]
        [Min(0f)] public float gravityScale = 1f;

        [Tooltip("Akıntının bu mermiyi ne kadar ittiği. 0 = hiç etkilenmez.")]
        [Min(0f)] public float currentInfluence = 1f;

        [Header("Su")]
        [Tooltip("Kütle: ağır mermiyi akıntı ve patlama daha az iter.")]
        [Min(0.05f)] public float mass = 1f;

        [Tooltip("Suyun direnci: büyüdükçe mermi çabuk yavaşlar, menzili kısalır.")]
        [Min(0f)] public float waterDrag = 0.12f;

        [Tooltip("Kaldırma: yerçekiminin ne kadarını su karşılar. 0 = taş gibi batar, 1 = asılı kalır, 1'den büyük = yükselir.")]
        [Min(0f)] public float buoyancy = 0.2f;

        /// <summary>Kaldırma düşüldükten sonra kalan yerçekimi çarpanı.</summary>
        public float EffectiveGravity => gravityScale * (1f - buoyancy);

        [Header("Savuşturma")]
        [Tooltip("Denizaltı savuşturarak geri yollayabilir mi? (Atom gibi dev mermiler hayır.)")]
        public bool parryable = true;

        [Tooltip("Hiçbir şeye çarpmazsa kaç saniye sonra yok olur.")]
        [Min(0.5f)] public float lifetime = 12f;
    }
}
