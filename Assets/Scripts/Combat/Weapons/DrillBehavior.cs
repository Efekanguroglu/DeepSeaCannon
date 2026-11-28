using CannonDeepSea.Buildings;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Kılıçbalığı Matkabı: zemine çarpınca patlamaz, burnuyla zemini oyarak düz bir tünel açar.
    /// Yolda bir düşman yapısına değince ya da tünel boyu bitince patlar. Bir tepeyi delip öbür yandan suya çıkarsa
    /// yeniden süzülür ve kalan tünel boyuyla bir sonraki zemine yine dalar.
    /// Düşman yapılarının altını boşaltıp devirmek için iyidir.
    /// </summary>
    public sealed class DrillBehavior : MonoBehaviour, IProjectileBehavior
    {
        [Tooltip("Zemin içinde ilerleme hızı (birim/sn).")]
        [SerializeField, Min(0.5f)] float drillSpeed = 7f;
        [Tooltip("Toplam tünel boyu (birim).")]
        [SerializeField, Min(0.5f)] float tunnelLength = 6f;
        [Tooltip("Her silah seviyesinde eklenen tünel boyu.")]
        [SerializeField, Min(0f)] float lengthPerLevel = 2f;
        [SerializeField, Min(0.1f)] float tunnelRadius = 0.45f;
        [Tooltip("Bu kadar ilerledikçe bir kez oyar.")]
        [SerializeField, Min(0.05f)] float carveStep = 0.3f;
        [Tooltip("Bu kadar yakındaki düşman yapısına değince patlar.")]
        [SerializeField, Min(0.05f)] float hitRadius = 0.4f;
        [Tooltip("Zeminden bu kadar dışarıda kalırsa suya çıkmış sayılır.")]
        [SerializeField, Min(0.1f)] float exitDistance = 0.6f;
        [Tooltip("Delerken çıkan bulanık su.")]
        [SerializeField] ParticleSystem drillDust;

        static readonly Collider2D[] s_hits = new Collider2D[8];

        DestructibleTerrain _terrain;
        Vector2 _lastVelocity;
        Vector2 _dir;
        float _remaining;
        float _sinceCarve;
        float _outside;
        float _drillTime;
        bool _drilling;

        public bool IsDrilling => _drilling;
        public float Remaining => _remaining;

        public void OnLaunch(Projectile projectile)
        {
            _terrain = projectile.Battlefield != null ? projectile.Battlefield.Terrain : FindAnyObjectByType<DestructibleTerrain>();
            _remaining = tunnelLength + lengthPerLevel * Mathf.Max(0, projectile.Level - 1);
            _lastVelocity = projectile.Body.linearVelocity;
            Dust(false);
        }

        public bool OnTick(Projectile projectile)
        {
            Rigidbody2D body = projectile.Body;
            if (!_drilling)
            {
                _lastVelocity = body.linearVelocity;
                return false;
            }

            float step = drillSpeed * Time.fixedDeltaTime;
            Vector2 position = body.position;
            _remaining -= step;
            _sinceCarve += step;
            _drillTime += Time.fixedDeltaTime;

            if (_sinceCarve >= carveStep && _terrain != null)
            {
                _sinceCarve = 0f;
                _terrain.Carve(position + _dir * tunnelRadius * 0.4f, tunnelRadius);
            }

            if (TouchesEnemy(projectile, position) || _remaining <= 0f || _drillTime > 6f
                || (projectile.Battlefield != null && projectile.Battlefield.IsOutOfBounds(position)))
            {
                projectile.Explode(position);
                return true;
            }

            // Önü boşsa suya çıkmıştır: yeniden süzülür
            bool solidAhead = _terrain != null && _terrain.IsSolidAt(position + _dir * (tunnelRadius * 1.4f + 0.12f));
            _outside = solidAhead ? 0f : _outside + step;
            if (_outside >= exitDistance) Surface(projectile);
            return true;
        }

        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other)
        {
            if (_drilling || other.GetComponentInParent<CannonDeepSea.Core.Health>() != null) return false;
            if (_remaining <= 0.5f) return false;

            Vector2 v = _lastVelocity.sqrMagnitude > 0.01f ? _lastVelocity : projectile.Body.linearVelocity;
            _dir = v.sqrMagnitude > 0.01f ? v.normalized : Vector2.down;
            _drilling = true;
            _outside = 0f;
            _sinceCarve = carveStep;
            Rigidbody2D body = projectile.Body;
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = _dir * drillSpeed;
            body.angularVelocity = 0f;
            Dust(true);
            return true;
        }

        void Surface(Projectile projectile)
        {
            _drilling = false;
            Rigidbody2D body = projectile.Body;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = projectile.Data.EffectiveGravity;
            body.linearDamping = projectile.Data.waterDrag;
            body.linearVelocity = _dir * drillSpeed * 1.1f;
            _lastVelocity = body.linearVelocity;
            Dust(false);
        }

        bool TouchesEnemy(Projectile projectile, Vector2 position)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(CannonDeepSea.Core.PhysicsLayers.BuildingMask);
            int count = Physics2D.OverlapCircle(position, hitRadius, filter, s_hits);
            for (int i = 0; i < count; i++)
            {
                Building building = s_hits[i].GetComponentInParent<Building>();
                if (building != null && building.Team != projectile.Team) return true;
            }
            return false;
        }

        void Dust(bool on)
        {
            if (drillDust == null) return;
            if (on) drillDust.Play(true);
            else drillDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
