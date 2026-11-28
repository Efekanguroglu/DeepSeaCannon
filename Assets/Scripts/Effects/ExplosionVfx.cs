using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Tek bir patlamanın görüntüsü: parlama, kıvılcım, saçılan kum, bulanık is, kabarcıklar ve şok dalgası.
    /// Havuzdan alınır, oynatılır, bitince havuza döner; her patlamada yeniden yaratılmaz.
    /// Boyutu patlama yarıçapıyla, kum ve is rengi o haritanın zemin renkleriyle ayarlanır.
    /// </summary>
    public sealed class ExplosionVfx : MonoBehaviour
    {
        [Tooltip("Efekt bu yarıçaptaki patlama için çizildi; diğerleri orantılı büyür ya da küçülür.")]
        [SerializeField, Min(0.01f)] float referenceRadius = 0.8f;

        [Tooltip("Birlikte oynatılan parçalar. Boşsa alt nesnelerdeki tüm parçacık sistemleri kullanılır.")]
        [SerializeField] ParticleSystem[] parts;

        [Tooltip("Rengi zeminden gelen kum parçacıkları.")]
        [SerializeField] ParticleSystem sand;

        [Tooltip("Rengi zeminin yanık renginden gelen bulanık is.")]
        [SerializeField] ParticleSystem smoke;

        [Tooltip("Efektin tamamen bitmesi için gereken süre (sn); sonra havuza döner.")]
        [SerializeField, Min(0.1f)] float duration = 1.2f;

        public float Duration => duration;

        void Awake()
        {
            if (parts == null || parts.Length == 0) parts = GetComponentsInChildren<ParticleSystem>(true);
        }

        public void Play(Vector2 point, float radius, Color sandA, Color sandB, Color smokeColor)
        {
            transform.position = new Vector3(point.x, point.y, 0f);
            transform.localScale = Vector3.one * Mathf.Max(0.25f, radius / referenceRadius);

            if (sand != null)
            {
                ParticleSystem.MainModule main = sand.main;
                main.startColor = new ParticleSystem.MinMaxGradient(sandA, sandB);
            }
            if (smoke != null)
            {
                ParticleSystem.MainModule main = smoke.main;
                Color c = smokeColor;
                c.a = 0.55f;
                main.startColor = c;
            }

            foreach (ParticleSystem part in parts)
            {
                part.Clear(false);
                part.Play(false);
            }
        }

        /// <summary>Şu an ekranda olan parçacık sayısı (test ve hata ayıklama için).</summary>
        public int ParticleCount
        {
            get
            {
                int count = 0;
                foreach (ParticleSystem part in parts) count += part.particleCount;
                return count;
            }
        }
    }
}
