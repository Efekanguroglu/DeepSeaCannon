using CannonDeepSea.Buildings;
using CannonDeepSea.Effects;
using CannonDeepSea.Submarine;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Denizanası Şoku: yumuşak süzülen bir denizanası. Çarptığı yerin çevresindeki düşman yapılarını bir süre şoklar:
    /// kuleler ateş edemez, üretim durur, kubbeler söner. Düşman kubbesine girerse yutulmaz, kubbeyi söndürür.
    /// Hasarı azdır; asıl gücü düşmanı susturmaktır. Her güçlendirme seviyesi şok süresini uzatır.
    /// </summary>
    public sealed class JellyBehavior : MonoBehaviour, IProjectileBehavior, IDomeAware
    {
        [SerializeField, Min(0.5f)] float stunSeconds = 5f;
        [SerializeField, Min(0f)] float stunPerLevel = 1.5f;
        [SerializeField, Min(0.2f)] float stunRadius = 1.6f;
        [Tooltip("Yakalanan düşman denizaltısının şok süresi.")]
        [SerializeField, Min(0f)] float submarineStun = 1.5f;
        [SerializeField] StunVisual stunVisual;

        static readonly Collider2D[] s_hits = new Collider2D[16];

        float StunFor(Projectile projectile) => stunSeconds + stunPerLevel * Mathf.Max(0, projectile.Level - 1);

        public void OnLaunch(Projectile projectile) { }
        public bool OnTick(Projectile projectile) => false;

        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other)
        {
            Shock(projectile, point);
            projectile.Explode(point, 0.7f, 1f);
            return true;
        }

        public bool OnDome(Projectile projectile, ShieldDome dome)
        {
            dome.Absorb(100000f);
            Building owner = dome.GetComponentInParent<Building>();
            if (owner != null) StunBuilding(owner, StunFor(projectile));
            Shock(projectile, projectile.Body.position);
            projectile.End(ProjectileOutcome.Absorbed, projectile.Body.position);
            return true;
        }

        void Shock(Projectile projectile, Vector2 point)
        {
            float seconds = StunFor(projectile);
            var filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapCircle(point, stunRadius, filter, s_hits);
            for (int i = 0; i < count; i++)
            {
                Building building = s_hits[i].GetComponentInParent<Building>();
                if (building != null && building.Team != projectile.Team) StunBuilding(building, seconds);
            }

            foreach (SubmarineController sub in FindObjectsByType<SubmarineController>())
            {
                Parry parry = sub.GetComponent<Parry>();
                if (parry != null && parry.Team == projectile.Team) continue;
                if (Vector2.Distance(sub.transform.position, point) > stunRadius + 0.3f) continue;
                sub.Stun(submarineStun);
                StunVisual.Attach(stunVisual, sub.transform, Vector3.zero, 0.9f, submarineStun);
            }
        }

        void StunBuilding(Building building, float seconds)
        {
            building.Stun(seconds);
            StunVisual.Attach(stunVisual, building.transform, new Vector3(0f, building.Size.y * 0.55f, 0f), Mathf.Max(building.Size.x, building.Size.y) * 0.8f, seconds);
        }
    }
}
