using CannonDeepSea.Core;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Atomik Füze: dimdik yükselip ekrandan çıkar, sonra haritanın bir yerine kendi başına düşer — kontrol edilemez.
    /// Çoğunlukla düşmanın yarısına iner ama arada bir ortaya, hatta kendi tarafına da düşebilir.
    /// Düşeceği yer, inmeden önce zeminde yanıp sönen bir halkayla iki tarafa da gösterilir.
    /// </summary>
    public sealed class AtomBehavior : MonoBehaviour, IProjectileBehavior
    {
        [SerializeField, Min(1f)] float riseSpeed = 14f;
        [SerializeField, Min(1f)] float fallSpeed = 7f;
        [Tooltip("Düşmanın yarısına inme olasılığı; kalanında haritanın herhangi bir yerine iner.")]
        [SerializeField, Range(0f, 1f)] float enemySideChance = 0.8f;
        [Tooltip("İneceği yeri gösteren işaret (inince silinir).")]
        [SerializeField] GameObject markerPrefab;

        DestructibleTerrain _terrain;
        Rect _bounds;
        bool _falling;
        GameObject _marker;

        public void OnLaunch(Projectile projectile)
        {
            _terrain = projectile.Battlefield != null ? projectile.Battlefield.Terrain : FindAnyObjectByType<DestructibleTerrain>();
            _bounds = _terrain != null ? _terrain.WorldBounds : new Rect(0f, 0f, 32f, 18f);
            projectile.Body.gravityScale = 0f;
            projectile.Body.linearVelocity = Vector2.up * riseSpeed;
        }

        public bool OnTick(Projectile projectile)
        {
            Vector2 position = projectile.Body.position;
            if (_falling) return position.y > _bounds.yMax;
            if (position.y < _bounds.yMax + 3f) return true;

            // Ekrandan çıktı: nereye ineceğine kendi karar verir
            float center = _bounds.center.x;
            float x;
            if (Random.value < enemySideChance)
                {
                // Rakip tarafa: atanın kalesinden uzak yarıya
                float home = CannonDeepSea.AI.AiQueries.TryGetHeadquarters(projectile.Team, out var hq) ? hq.Center.x : center;
                x = home < center ? Random.Range(center + 1f, _bounds.xMax - 1f) : Random.Range(_bounds.xMin + 1f, center - 1f);
            }
            else
                x = Random.Range(_bounds.xMin + 1f, _bounds.xMax - 1f);

            projectile.Body.position = new Vector2(x, _bounds.yMax + 2f);
            projectile.Body.linearVelocity = Vector2.down * fallSpeed;
            projectile.Body.gravityScale = 0.35f;
            _falling = true;

            if (markerPrefab != null && _terrain != null && _terrain.TryGetSurfaceY(x, out float surface))
                _marker = Instantiate(markerPrefab, new Vector3(x, surface + 0.05f, 0f), Quaternion.identity);
            return true;
        }

        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other) => false;

        void OnDestroy()
        {
            if (_marker != null) Destroy(_marker);
        }
    }
}
