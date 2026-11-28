using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Fener Balığı Lazeri: yerçekimi ve akıntı tanımayan düz bir ışın. Anında vurur, hasarı azdır.
    /// Düşman baloncuk kubbesine çarparsa kubbeyi biraz yorup yansır; ilk zemine ya da düşman yapısına çarptığı yerde biter.
    /// </summary>
    public sealed class LaserBehavior : MonoBehaviour, IProjectileBehavior
    {
        [SerializeField, Min(1f)] float range = 14f;
        [Tooltip("Düşman kubbesinden en fazla kaç kez yansır.")]
        [SerializeField, Range(0, 3)] int domeBounces = 1;
        [Tooltip("Çizilen ışın (her atışta kopyalanır, söner ve silinir).")]
        [SerializeField] LineRenderer beamPrefab;
        [SerializeField, Min(0.05f)] float beamTime = 0.4f;

        static readonly RaycastHit2D[] s_hits = new RaycastHit2D[16];
        readonly List<Vector3> _points = new List<Vector3>();

        public void OnLaunch(Projectile projectile)
        {
            Vector2 dir = projectile.Body.linearVelocity.sqrMagnitude > 0.001f ? projectile.Body.linearVelocity.normalized : Vector2.right;
            Vector2 pos = projectile.Body.position;
            float remaining = range;
            int bounces = 0;
            DestructibleTerrain terrain = projectile.Battlefield != null ? projectile.Battlefield.Terrain : null;

            _points.Clear();
            _points.Add(pos);
            Vector2 end = pos + dir * range;
            bool hit = false;

            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(PhysicsLayers.BuildingMask);

            for (int guard = 0; guard < 8 && remaining > 0.05f; guard++)
            {
                float terrainDistance = TerrainHit(terrain, pos, dir, remaining);
                float bestDistance = float.MaxValue;
                RaycastHit2D best = default;
                ShieldDome dome = null;

                int count = Physics2D.Raycast(pos, dir, filter, s_hits, remaining);
                for (int i = 0; i < count; i++)
                {
                    RaycastHit2D h = s_hits[i];
                    if (h.distance < 0.02f) continue;
                    var d = h.collider.GetComponent<ShieldDome>();
                    if (d != null)
                    {
                        if (!d.IsUp || d.Team == projectile.Team) continue;
                    }
                    else
                    {
                        if (h.collider.isTrigger) continue;
                        var building = h.collider.GetComponentInParent<Building>();
                        if (building == null || building.Team == projectile.Team) continue;
                    }
                    if (h.distance < bestDistance)
                    {
                        bestDistance = h.distance;
                        best = h;
                        dome = d;
                    }
                }

                if (terrainDistance <= bestDistance && terrainDistance < remaining)
                {
                    end = pos + dir * terrainDistance;
                    hit = true;
                    break;
                }

                if (bestDistance < remaining)
                {
                    Vector2 point = best.point;
                    if (dome != null && bounces < domeBounces)
                    {
                        // Kubbeden yansıma
                        dome.Absorb(projectile.Damage * 0.5f);
                        _points.Add(point);
                        Vector2 normal = (point - (Vector2)dome.transform.position).normalized;
                        dir = Vector2.Reflect(dir, normal);
                        remaining -= bestDistance;
                        pos = point + dir * 0.05f;
                        bounces++;
                        continue;
                    }
                    if (dome != null) dome.Absorb(projectile.Damage);
                    end = point;
                    hit = dome == null;
                    break;
                }

                end = pos + dir * remaining;
                break;
            }

            _points.Add(end);
            DrawBeam();
            if (hit) projectile.Explode(end);
            else projectile.End(ProjectileOutcome.Expired, end);
        }

        public bool OnTick(Projectile projectile) => false;
        public bool OnImpact(Projectile projectile, Vector2 point, Collider2D other) => false;

        static float TerrainHit(DestructibleTerrain terrain, Vector2 pos, Vector2 dir, float max)
        {
            if (terrain == null) return float.MaxValue;
            for (float d = 0.1f; d <= max; d += 0.06f)
            {
                if (terrain.IsSolidAt(pos + dir * d)) return d;
            }
            return float.MaxValue;
        }

        void DrawBeam()
        {
            if (beamPrefab == null) return;
            LineRenderer beam = Instantiate(beamPrefab);
            beam.gameObject.SetActive(true);
            beam.useWorldSpace = true;
            beam.positionCount = _points.Count;
            beam.SetPositions(_points.ToArray());
            beam.gameObject.AddComponent<BeamFade>().Begin(beamTime);
        }
    }
}
