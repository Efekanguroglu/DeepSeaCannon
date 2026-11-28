using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Ayrılan Füze: tepe noktasını geçince 5–6 küçük füzeciğe ayrılır ve yelpaze gibi saçılır.
    /// Her güçlendirme seviyesi bir parça ekler. Uçuşun sonucunu orta parça bildirir (rakip atışını ona göre düzeltir).
    /// </summary>
    public sealed class SplitBehavior : MonoBehaviour, IProjectileBehavior
    {
        [SerializeField] Projectile childPrefab;
        [SerializeField] ProjectileData childData;
        [SerializeField, Range(2, 12)] int count = 5;
        [Tooltip("Her silah seviyesinde eklenen parça.")]
        [SerializeField, Min(0)] int extraPerLevel = 1;
        [Tooltip("Parçaların yelpaze açısı (derece).")]
        [SerializeField, Range(5f, 120f)] float spread = 46f;
        [Tooltip("Bundan önce ayrılmaz (sn).")]
        [SerializeField, Min(0f)] float minAge = 0.45f;
        [Tooltip("Ayrılma anındaki kabarcık püskürmesi; mermiden ayrılır ve bitince kendini siler.")]
        [SerializeField] ParticleSystem splitPuff;

        public void OnLaunch(Projectile projectile) { }

        public bool OnTick(Projectile projectile)
        {
            if (projectile.Age < minAge || projectile.Body.linearVelocity.y > 0f) return false;
            Split(projectile);
            return true;
        }

        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other) => false;

        void Split(Projectile projectile)
        {
            Vector2 velocity = projectile.Body.linearVelocity;
            float speed = Mathf.Max(3f, velocity.magnitude * 0.9f);
            float baseAngle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            int n = count + extraPerLevel * Mathf.Max(0, projectile.Level - 1);

            Projectile middle = null;
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0.5f : i / (float)(n - 1);
                float angle = (baseAngle + Mathf.Lerp(-spread * 0.5f, spread * 0.5f, t)) * Mathf.Deg2Rad;
                Projectile child = Instantiate(childPrefab, projectile.Body.position, Quaternion.identity);
                child.DamageMultiplier = projectile.DamageMultiplier;
                child.Launch(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * Random.Range(0.9f, 1.05f), childData, projectile.Battlefield, projectile.Team);
                if (i == n / 2) middle = child;
            }

            if (splitPuff != null)
            {
                splitPuff.transform.SetParent(null, true);
                ParticleSystem.MainModule main = splitPuff.main;
                main.stopAction = ParticleSystemStopAction.Destroy;
                splitPuff.Play(true);
            }

            projectile.HandOver(middle);
            projectile.End(ProjectileOutcome.Expired, projectile.Body.position);
        }
    }
}
