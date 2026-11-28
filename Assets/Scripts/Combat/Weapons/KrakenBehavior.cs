using CannonDeepSea.Buildings;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Kraken Çağrısı: deniz kabuğu borusu nişan hattı boyunca bir ses dalgası yollar.
    /// Dalganın değdiği ilk düşman yapısı ya da zemin noktası işaretlenir; kısa bir girdaptan sonra
    /// aşağıdan dev bir dokunaç fırlayıp orayı ezer. Kubbeler sesi durdurmaz (dokunaç alttan gelir).
    /// Çok güçlüdür ama uzun dolum ister ve vuracağı yer iki tarafa da önceden görünür.
    /// </summary>
    public sealed class KrakenBehavior : MonoBehaviour, IProjectileBehavior
    {
        [SerializeField, Min(1f)] float range = 18f;
        [SerializeField] KrakenStrike strikePrefab;
        [Tooltip("Sesin izi (her atışta kopyalanır, söner ve silinir).")]
        [SerializeField] LineRenderer wavePrefab;
        [SerializeField, Min(0.05f)] float waveTime = 0.5f;
        [Tooltip("Dokunacın yarıçap çarpanı (krater yarıçapına göre).")]
        [SerializeField, Min(0.1f)] float radiusScale = 1.3f;

        static readonly RaycastHit2D[] s_hits = new RaycastHit2D[16];

        public void OnLaunch(Projectile projectile)
        {
            Vector2 dir = projectile.Body.linearVelocity.sqrMagnitude > 0.001f ? projectile.Body.linearVelocity.normalized : Vector2.right;
            Vector2 origin = projectile.Body.position;
            DestructibleTerrain terrain = projectile.Battlefield != null ? projectile.Battlefield.Terrain : null;

            Vector2 target;
            bool found = FindTarget(projectile, terrain, origin, dir, out target);
            DrawWave(origin, target);

            if (!found || strikePrefab == null)
            {
                projectile.End(ProjectileOutcome.Expired, target);
                return;
            }

            KrakenStrike strike = Instantiate(strikePrefab, new Vector3(target.x, target.y, 0f), Quaternion.identity);
            strike.Init(projectile.Team, projectile.Damage, projectile.Data.craterRadius * radiusScale, projectile.Battlefield);
            projectile.End(ProjectileOutcome.Exploded, target);
        }

        public bool OnTick(Projectile projectile) => false;
        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other) => false;

        bool FindTarget(Projectile projectile, DestructibleTerrain terrain, Vector2 origin, Vector2 dir, out Vector2 target)
        {
            float terrainDistance = float.MaxValue;
            if (terrain != null)
            {
                for (float d = 0.2f; d <= range; d += 0.06f)
                {
                    if (!terrain.IsSolidAt(origin + dir * d)) continue;
                    terrainDistance = d;
                    break;
                }
            }

            float buildingDistance = float.MaxValue;
            Building hitBuilding = null;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(CannonDeepSea.Core.PhysicsLayers.BuildingMask);
            int count = Physics2D.Raycast(origin, dir, filter, s_hits, range);
            for (int i = 0; i < count; i++)
            {
                Building building = s_hits[i].collider.GetComponentInParent<Building>();
                if (building == null || building.Team == projectile.Team) continue;
                if (s_hits[i].distance < buildingDistance)
                {
                    buildingDistance = s_hits[i].distance;
                    hitBuilding = building;
                }
            }

            if (hitBuilding != null && buildingDistance <= terrainDistance)
            {
                // Dokunaç yapının dibinden çıkar
                target = hitBuilding.transform.position;
                return true;
            }
            if (terrainDistance < float.MaxValue)
            {
                target = origin + dir * terrainDistance;
                return true;
            }

            // Hiçbir şeye değmedi: hattın ucunun altındaki zemine iner
            Vector2 end = origin + dir * range;
            target = end;
            if (terrain != null && terrain.TryGetGroundBelow(end, 30f, out float surface))
            {
                target = new Vector2(end.x, surface);
                return true;
            }
            return false;
        }

        void DrawWave(Vector2 from, Vector2 to)
        {
            if (wavePrefab == null) return;
            LineRenderer wave = Instantiate(wavePrefab);
            wave.gameObject.SetActive(true);
            wave.useWorldSpace = true;
            wave.positionCount = 2;
            wave.SetPosition(0, from);
            wave.SetPosition(1, to);
            wave.gameObject.AddComponent<BeamFade>().Begin(waveTime);
        }
    }
}
