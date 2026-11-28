using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Baloncuk kubbesi: rakip mermilerini kenarında zararsızca yutar, kendi takımının atışlarını geçirir.
    /// Her yuttuğu mermi enerjisini azaltır; enerji biterse kubbe söner, yeterince dolunca geri gelir.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class ShieldDome : MonoBehaviour, IUpgradeHandler
    {
        [SerializeField, Min(1f)] float maxEnergy = 100f;
        [SerializeField, Min(0f)] float regenPerSecond = 12f;
        [Tooltip("Son darbeden sonra dolmaya başlama süresi (sn).")]
        [SerializeField, Min(0f)] float regenDelay = 2f;
        [Tooltip("Sönen kubbe, enerjisi bu orana ulaşınca geri gelir.")]
        [SerializeField, Range(0.1f, 1f)] float restoreThreshold = 0.5f;

        [Header("Görsel")]
        [SerializeField] SpriteRenderer bubble;
        [SerializeField] LineRenderer rim;
        [SerializeField, Range(16, 128)] int rimSegments = 72;
        [SerializeField] Color bubbleColor = new Color(0.55f, 0.95f, 1f, 0.16f);
        [SerializeField] Color rimColor = new Color(0.85f, 1f, 1f, 0.85f);
        [SerializeField] Color hitColor = new Color(1f, 1f, 1f, 0.45f);

        CircleCollider2D _collider;
        Building _owner;
        float _energy;
        float _sinceHit;
        float _flash;
        bool _up = true;

        public Team Team => _owner != null ? _owner.Team : Team.Left;
        public bool IsUp => _up;
        public float Energy01 => _energy / maxEnergy;

        float _boostLeft;
        float _boostScale = 1f;
        float _scale = 1f;
        Vector3 _baseScale = Vector3.one;

        /// <summary>Denizaltı güçlendirdi mi (büyümüş ve dolu)?</summary>
        public bool IsBoosted => _boostLeft > 0f;
        public float BoostLeft => _boostLeft;

        /// <summary>Kubbeyi bir süre büyütür, enerjisini doldurur; sönmüşse hemen geri getirir.</summary>
        public void Boost(float duration, float radiusScale)
        {
            _boostLeft = Mathf.Max(_boostLeft, duration);
            _boostScale = Mathf.Max(1f, radiusScale);
            _energy = maxEnergy;
            _sinceHit = regenDelay;
            _flash = 1f;
            if (!_up) SetUp(true);
        }

        float _baseMaxEnergy = -1f;
        float _baseRegen;

        /// <summary>Yükseltme: her seviye kalkan enerjisi %40, dolma hızı %30 artar.</summary>
        public void ApplyLevel(int level)
        {
            if (_baseMaxEnergy < 0f)
            {
                _baseMaxEnergy = maxEnergy;
                _baseRegen = regenPerSecond;
            }
            int extra = Mathf.Max(0, level - 1);
            float before = maxEnergy;
            maxEnergy = _baseMaxEnergy * (1f + 0.4f * extra);
            regenPerSecond = _baseRegen * (1f + 0.3f * extra);
            _energy += maxEnergy - before;
        }

        void Awake()
        {
            _collider = GetComponent<CircleCollider2D>();
            _collider.isTrigger = true;
            _owner = GetComponentInParent<Building>();
            _energy = maxEnergy;
            _baseScale = transform.localScale;
            BuildRim();
        }

        void Update()
        {
            // Şoklu kubbe söner ve şok bitene kadar dolmaz
            if (_owner != null && _owner.IsStunned)
            {
                if (_up) { _energy = 0f; SetUp(false); }
                _sinceHit = 0f;
                return;
            }

            _sinceHit += Time.deltaTime;
            if (_sinceHit >= regenDelay) _energy = Mathf.Min(maxEnergy, _energy + regenPerSecond * Time.deltaTime);
            if (!_up && _energy >= maxEnergy * restoreThreshold) SetUp(true);

            if (_boostLeft > 0f) _boostLeft -= Time.deltaTime;
            float targetScale = _boostLeft > 0f ? _boostScale : 1f;
            if (!Mathf.Approximately(_scale, targetScale))
            {
                _scale = Mathf.MoveTowards(_scale, targetScale, Time.deltaTime * 1.6f);
                transform.localScale = _baseScale * _scale;
            }

            _flash = Mathf.Max(0f, _flash - Time.deltaTime * 4f);
            float strength = 0.4f + 0.6f * Energy01;

            if (bubble != null)
            {
                Color c = Color.Lerp(bubbleColor, hitColor, _flash);
                c.a *= strength;
                bubble.color = c;
            }
            if (rim != null)
            {
                Color c = Color.Lerp(rimColor, Color.white, _flash);
                c.a *= strength;
                rim.startColor = c;
                rim.endColor = c;
            }
        }

        /// <summary>Bir mermiyi yutar ve hasarı kadar enerji harcar.</summary>
        public void Absorb(float damage)
        {
            _energy -= Mathf.Max(damage, 1f);
            _sinceHit = 0f;
            _flash = 1f;
            if (_energy <= 0f)
            {
                _energy = 0f;
                SetUp(false);
            }
        }

        void SetUp(bool up)
        {
            _up = up;
            _collider.enabled = up;
            if (bubble != null) bubble.enabled = up;
            if (rim != null) rim.enabled = up;
        }

        void BuildRim()
        {
            if (rim == null) return;
            rim.useWorldSpace = false;
            rim.loop = true;
            rim.positionCount = rimSegments;
            float r = _collider.radius;
            for (int i = 0; i < rimSegments; i++)
            {
                float a = i / (float)rimSegments * Mathf.PI * 2f;
                rim.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f) + (Vector3)_collider.offset);
            }
        }
    }
}
