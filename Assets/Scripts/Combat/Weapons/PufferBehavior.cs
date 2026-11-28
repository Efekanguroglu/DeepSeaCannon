using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Balon Balığı Mayını: suda hafif, akıntıyla süzülür. Bir düşman yapısının yakınına gelince,
    /// bir yere çarpınca ya da fitili bitince şişer ve etrafa diken saçarak patlar.
    /// Dikenler küçük ama çok sayıdadır; kubbelerin kenarını ve dağınık üsleri yorar.
    /// Her güçlendirme seviyesi diken ekler.
    /// </summary>
    public sealed class PufferBehavior : MonoBehaviour, IProjectileBehavior
    {
        [SerializeField] Projectile spikePrefab;
        [SerializeField] ProjectileData spikeData;
        [SerializeField, Range(3, 24)] int spikes = 8;
        [SerializeField, Min(0)] int spikesPerLevel = 2;
        [SerializeField, Min(0.5f)] float spikeSpeed = 7.5f;
        [Tooltip("Bu kadar yakında bir düşman yapısı görürse şişer.")]
        [SerializeField, Min(0.1f)] float triggerRadius = 1.3f;
        [Tooltip("Fırlatıldıktan sonra bu kadar süre yakınlığa bakmaz (sn).")]
        [SerializeField, Min(0f)] float armTime = 0.35f;
        [Tooltip("Hiçbir şey olmazsa bu kadar sonra kendiliğinden patlar (sn).")]
        [SerializeField, Min(0.5f)] float fuse = 8f;
        [SerializeField, Min(0.05f)] float inflateTime = 0.3f;
        [SerializeField, Min(1f)] float inflateScale = 1.8f;

        static readonly Collider2D[] s_hits = new Collider2D[8];

        bool _inflating;
        float _inflate;
        Vector2 _normal;
        bool _hemisphere;
        Vector3 _baseScale;

        public bool IsInflating => _inflating;

        public void OnLaunch(Projectile projectile)
        {
            _baseScale = transform.localScale;
        }

        public bool OnTick(Projectile projectile)
        {
            Rigidbody2D body = projectile.Body;
            if (_inflating)
            {
                _inflate += Time.fixedDeltaTime;
                float t = Mathf.Clamp01(_inflate / inflateTime);
                float s = Mathf.Lerp(1f, inflateScale, 1f - (1f - t) * (1f - t));
                transform.localScale = _baseScale * s;
                body.linearVelocity *= 0.8f;
                if (t >= 1f) Burst(projectile);
                return true;
            }

            if (projectile.Age >= fuse)
            {
                Inflate(projectile, Vector2.up, false);
                return true;
            }
            if (projectile.Age >= armTime && EnemyNear(projectile, body.position))
            {
                Inflate(projectile, Vector2.up, false);
                return true;
            }
            return false;
        }

        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other)
        {
            if (_inflating) return true;
            Vector2 away = projectile.Body.position - point;
            Inflate(projectile, away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up, other.GetComponentInParent<Health>() == null);
            projectile.Body.bodyType = RigidbodyType2D.Kinematic;
            projectile.Body.linearVelocity = Vector2.zero;
            return true;
        }

        void Inflate(Projectile projectile, Vector2 normal, bool hemisphere)
        {
            _inflating = true;
            _inflate = 0f;
            _normal = normal;
            _hemisphere = hemisphere;
        }

        bool EnemyNear(Projectile projectile, Vector2 position)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(PhysicsLayers.BuildingMask);
            int count = Physics2D.OverlapCircle(position, triggerRadius, filter, s_hits);
            for (int i = 0; i < count; i++)
            {
                Building building = s_hits[i].GetComponentInParent<Building>();
                if (building != null && building.Team != projectile.Team) return true;
            }
            return false;
        }

        void Burst(Projectile projectile)
        {
            Vector2 origin = projectile.Body.position;
            int n = spikes + spikesPerLevel * Mathf.Max(0, projectile.Level - 1);
            float baseAngle = Mathf.Atan2(_normal.y, _normal.x) * Mathf.Rad2Deg;
            float arc = _hemisphere ? 170f : 360f;

            if (spikePrefab != null && spikeData != null)
            {
                for (int i = 0; i < n; i++)
                {
                    float t = _hemisphere ? (n == 1 ? 0.5f : i / (float)(n - 1)) : i / (float)n;
                    float angle = (baseAngle - arc * 0.5f + arc * t + Random.Range(-6f, 6f)) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Projectile spike = Instantiate(spikePrefab, origin + dir * 0.2f, Quaternion.identity);
                    spike.DamageMultiplier = projectile.DamageMultiplier;
                    spike.Launch(dir * spikeSpeed * Random.Range(0.85f, 1.1f), spikeData, projectile.Battlefield, projectile.Team);
                }
            }

            projectile.Explode(origin, 0.6f, 0.4f);
        }
    }
}
