using CannonDeepSea.Combat;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Torpidonun arkasındaki kabarcık izi. Mermi patlayınca iz yerinde kalır ve kendiliğinden söner,
    /// böylece kabarcıklar bir anda yok olmaz.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class BubbleTrail : MonoBehaviour
    {
        [SerializeField] Projectile projectile;

        ParticleSystem _particles;

        void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
            if (projectile == null) projectile = GetComponentInParent<Projectile>();
            if (projectile != null) projectile.Finished += OnFinished;
        }

        void OnFinished(Projectile source, ProjectileOutcome outcome, Vector2 point)
        {
            transform.SetParent(null, true);
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(gameObject, _particles.main.startLifetime.constantMax + 0.1f);
        }
    }
}
