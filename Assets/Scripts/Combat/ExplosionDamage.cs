using System.Collections.Generic;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Patlamalar çevredeki canı olan her şeye hasar verir; merkeze yakın olan daha çok etkilenir.
    /// </summary>
    [RequireComponent(typeof(Battlefield))]
    public sealed class ExplosionDamage : MonoBehaviour
    {
        [Tooltip("Hasar alanı, krater yarıçapının kaç katı.")]
        [SerializeField, Min(0.1f)] float radiusMultiplier = 1.8f;

        [Tooltip("Alanın en dış kenarındaki hasar oranı (merkezde 1).")]
        [SerializeField, Range(0f, 1f)] float edgeDamage = 0.4f;

        Battlefield _battlefield;
        readonly List<Collider2D> _hits = new List<Collider2D>();
        readonly HashSet<Health> _damaged = new HashSet<Health>();

        void Awake() => _battlefield = GetComponent<Battlefield>();
        void OnEnable() => _battlefield.Exploded += OnExploded;
        void OnDisable() => _battlefield.Exploded -= OnExploded;

        void OnExploded(Explosion explosion)
        {
            if (explosion.Damage <= 0f) return;

            float radius = explosion.Radius * radiusMultiplier;
            _hits.Clear();
            _damaged.Clear();
            var filter = new ContactFilter2D { useTriggers = false }; // kubbe gibi tetikleyici alanlar hasar almaz
            Physics2D.OverlapCircle(explosion.Point, radius, filter, _hits);

            foreach (Collider2D hit in _hits)
            {
                Health health = hit.GetComponentInParent<Health>();
                if (health == null || !_damaged.Add(health)) continue;

                float distance = Vector2.Distance(explosion.Point, hit.ClosestPoint(explosion.Point));
                float falloff = Mathf.Lerp(1f, edgeDamage, Mathf.Clamp01(distance / radius));
                health.Damage(explosion.Damage * falloff);
            }
        }
    }
}
