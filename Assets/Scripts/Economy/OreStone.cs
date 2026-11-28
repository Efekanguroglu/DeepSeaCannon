using System.Collections.Generic;
using UnityEngine;

namespace CannonDeepSea.Economy
{
    /// <summary>
    /// Toprağın içindeki inci taşı. Bir Şamandıra zincirle bağlanıp onu kırdıkça inci verir;
    /// incisi bitince parçalanıp yok olur. Çatlaklar ne kadar kırıldığını gösterir.
    /// Bir taşa aynı anda tek şamandıra bağlanabilir; o şamandıra yıkılırsa taş boşa çıkar.
    /// </summary>
    public sealed class OreStone : MonoBehaviour
    {
        static readonly List<OreStone> s_all = new List<OreStone>();

        /// <summary>Haritadaki bütün taşlar.</summary>
        public static IReadOnlyList<OreStone> All => s_all;

        [Tooltip("Taşın toplam incisi.")]
        [SerializeField, Min(1f)] float reserve = 36f;

        [Header("Görsel")]
        [Tooltip("Kırıldıkça belirginleşen çatlaklar.")]
        [SerializeField] SpriteRenderer cracks;
        [Tooltip("Her vuruşta saçılan kırıntı, taş tozu ve kabarcık.")]
        [SerializeField] ParticleSystem chips;
        [SerializeField, Min(0)] int chipsPerHit = 7;
        [Tooltip("Taş bitince oynatılan parçalanma; taştan ayrılır ve bitince kendini siler.")]
        [SerializeField] ParticleSystem shatter;

        float _remaining;
        float _shake;
        Vector3 _basePosition;

        public float Reserve => reserve;
        public float Remaining => _remaining;
        public float Remaining01 => reserve > 0f ? _remaining / reserve : 0f;
        public bool IsDepleted => _remaining <= 0.001f;

        /// <summary>Taşı şu an kıran (yoksa null).</summary>
        public Object ClaimedBy { get; private set; }

        public event System.Action<OreStone> Depleted;

        void Awake()
        {
            _remaining = reserve;
            _basePosition = transform.localPosition;
            UpdateCracks();
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        /// <summary>Taşın incisini ayarlar (taş alanı yerleştirirken).</summary>
        public void Setup(float pearls)
        {
            reserve = Mathf.Max(1f, pearls);
            _remaining = reserve;
            _basePosition = transform.localPosition;
            UpdateCracks();
        }

        public bool IsFreeFor(Object owner) => !IsDepleted && (ClaimedBy == null || ClaimedBy == owner);

        public bool TryClaim(Object owner)
        {
            if (!IsFreeFor(owner)) return false;
            ClaimedBy = owner;
            return true;
        }

        public void Release(Object owner)
        {
            if (ClaimedBy == owner) ClaimedBy = null;
        }

        /// <summary>Erişimdeki en yakın boş taş (owner'ın kendi taşı da boş sayılır).</summary>
        public static OreStone FindFree(Vector2 from, float reach, Object owner)
        {
            OreStone best = null;
            float bestDistance = reach;
            foreach (OreStone stone in s_all)
            {
                if (stone == null || !stone.IsFreeFor(owner)) continue;
                float distance = Vector2.Distance(from, stone.transform.position);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = stone;
                }
            }
            return best;
        }

        /// <summary>Taştan inci koparır; gerçekten kopan miktarı döner. İncisi biterse parçalanır.</summary>
        public float Extract(float amount)
        {
            if (IsDepleted || amount <= 0f) return 0f;
            float taken = Mathf.Min(amount, _remaining);
            _remaining -= taken;
            _shake = 1f;
            if (chips != null) chips.Emit(chipsPerHit);
            UpdateCracks();
            if (IsDepleted) Break();
            return taken;
        }

        void Update()
        {
            if (_shake <= 0f) return;
            _shake = Mathf.Max(0f, _shake - Time.deltaTime * 5f);
            Vector2 jitter = Random.insideUnitCircle * 0.05f * _shake;
            transform.localPosition = _basePosition + new Vector3(jitter.x, jitter.y, 0f);
        }

        void UpdateCracks()
        {
            if (cracks == null) return;
            Color c = cracks.color;
            c.a = Mathf.Clamp01((1f - Remaining01) * 1.25f);
            cracks.color = c;
        }

        /// <summary>Çevresindeki toprak oyulunca taş dağılır; incisi kaybolur.</summary>
        public void Shatter()
        {
            if (IsDepleted) return;
            _remaining = 0f;
            Break();
        }

        void Break()
        {
            Depleted?.Invoke(this);
            if (shatter != null)
            {
                shatter.transform.SetParent(null, true);
                ParticleSystem.MainModule main = shatter.main;
                main.stopAction = ParticleSystemStopAction.Destroy;
                shatter.Play(true);
            }
            Destroy(gameObject);
        }
    }
}
