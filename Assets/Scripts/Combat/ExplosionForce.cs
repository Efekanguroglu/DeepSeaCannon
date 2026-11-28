using System.Collections.Generic;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Patlamanın şok dalgası: çevresindeki fizik cisimlerini iter. Yapılar sarsılır, büyük patlamada devrilip
    /// yamaçtan yuvarlanabilir; denizaltılar savrulur; uçan mermiler yön değiştirir.
    /// Hafif cisim daha çok, ağır cisim daha az savrulur (itme sabittir, hızı kütle belirler).
    /// Su altında olduğu için dalga biraz yukarı kaldırır.
    /// </summary>
    [RequireComponent(typeof(Battlefield))]
    public sealed class ExplosionForce : MonoBehaviour
    {
        [Tooltip("İtme alanı, krater yarıçapının kaç katı.")]
        [SerializeField, Min(0.1f)] float radiusMultiplier = 2.6f;
        [Tooltip("Krater yarıçapı başına itme (dürtü).")]
        [SerializeField, Min(0f)] float impulsePerRadius = 7f;
        [Tooltip("Hasar başına ek itme.")]
        [SerializeField, Min(0f)] float impulsePerDamage = 0.1f;
        [Tooltip("Yukarı doğru ek pay: su altı patlaması nesneleri biraz kaldırır.")]
        [SerializeField, Range(0f, 1f)] float upwardBias = 0.35f;
        [SerializeField, Min(0f)] float maxImpulse = 60f;
        [Tooltip("Yapıya bu hızdan (birim/sn) fazlasını verecek itme yapıyı serbest bırakır: sallanır, devrilebilir.")]
        [SerializeField, Min(0f)] float loosenSpeed = 0.2f;

        Battlefield _battlefield;
        readonly List<Collider2D> _hits = new List<Collider2D>();
        readonly HashSet<Rigidbody2D> _pushed = new HashSet<Rigidbody2D>();

        void Awake() => _battlefield = GetComponent<Battlefield>();
        void OnEnable() => _battlefield.Exploded += OnExploded;
        void OnDisable() => _battlefield.Exploded -= OnExploded;

        void OnExploded(Explosion explosion)
        {
            float strength = Mathf.Min(maxImpulse, explosion.Radius * impulsePerRadius + explosion.Damage * impulsePerDamage);
            if (strength <= 0f) return;

            float radius = explosion.Radius * radiusMultiplier;
            _hits.Clear();
            _pushed.Clear();
            var filter = new ContactFilter2D { useTriggers = false };
            Physics2D.OverlapCircle(explosion.Point, radius, filter, _hits);

            foreach (Collider2D hit in _hits)
            {
                Rigidbody2D body = hit.attachedRigidbody;
                if (body == null || body.bodyType != RigidbodyType2D.Dynamic || !_pushed.Add(body)) continue;

                Vector2 closest = hit.ClosestPoint(explosion.Point);
                Vector2 dir = body.worldCenterOfMass - explosion.Point;
                dir = dir.sqrMagnitude < 0.0001f ? Vector2.up : dir.normalized;
                dir = (dir + Vector2.up * upwardBias).normalized;

                float falloff = 1f - Mathf.Clamp01(Vector2.Distance(explosion.Point, closest) / radius);
                float impulse = strength * falloff;
                var knockable = body.GetComponent<CannonDeepSea.Core.IKnockback>();
                if (knockable != null)
                {
                    knockable.Knock(dir * impulse / body.mass);
                    continue;
                }
                var building = body.GetComponent<CannonDeepSea.Buildings.Building>();
                if (building != null && impulse / body.mass > loosenSpeed) building.Loosen();
                body.AddForceAtPosition(dir * impulse, closest, ForceMode2D.Impulse);
            }
        }
    }
}
