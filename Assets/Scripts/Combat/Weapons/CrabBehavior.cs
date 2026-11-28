using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Bombacı Topu mermisi: zemine düşünce patlamaz, içinden sırtı patlayıcılı bir yengeç çıkar.
    /// Doğrudan bir yapıya çarparsa hemen patlar.
    /// </summary>
    public sealed class CrabBehavior : MonoBehaviour, IProjectileBehavior
    {
        [SerializeField] CrabWalker walkerPrefab;

        public void OnLaunch(Projectile projectile) { }
        public bool OnTick(Projectile projectile) => false;

        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other)
        {
            if (walkerPrefab == null || other.GetComponentInParent<Health>() != null) return false;
            CrabWalker walker = Instantiate(walkerPrefab, new Vector3(point.x, point.y, 0f), Quaternion.identity);
            walker.Init(projectile.Team, projectile.Damage, projectile.Data.craterRadius, projectile.Battlefield);
            projectile.End(ProjectileOutcome.Exploded, point);
            return true;
        }
    }
}
