using System;
using CannonDeepSea.EnvironmentSystem;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Savaş alanının merkezi: zemin, akıntı ve patlamalar burada buluşur.
    /// Mermiler dünyaya yalnızca bu sınıf üzerinden etki eder.
    /// </summary>
    public sealed class Battlefield : MonoBehaviour
    {
        [SerializeField] DestructibleTerrain terrain;
        [SerializeField] WaterCurrent current;

        [Tooltip("Harita sınırının bu kadar dışına çıkan mermiler yok edilir (üst taraf hariç).")]
        [SerializeField, Min(0f)] float outOfBoundsMargin = 6f;

        /// <summary>Her patlamada tetiklenir. Hasar (ExplosionDamage) ve ileride efektler bunu dinler.</summary>
        public event Action<Explosion> Exploded;

        public DestructibleTerrain Terrain => terrain;

        /// <summary>Haritanın dünya sınırları (zemin yoksa varsayılan 32×18).</summary>
        public Rect Bounds => terrain != null && terrain.Grid != null ? terrain.WorldBounds : new Rect(0f, 0f, 32f, 18f);
        public WaterCurrent Current => current;
        public Vector2 CurrentForce => current != null ? current.Force : Vector2.zero;

        public void Explode(Vector2 point, float radius, float damage = 0f)
        {
            if (terrain != null) terrain.Carve(point, radius);
            Exploded?.Invoke(new Explosion(point, radius, damage));
        }

        public bool IsOutOfBounds(Vector2 point)
        {
            if (terrain == null || terrain.Grid == null) return false;
            Rect r = terrain.WorldBounds;
            return point.x < r.xMin - outOfBoundsMargin
                || point.x > r.xMax + outOfBoundsMargin
                || point.y < r.yMin - outOfBoundsMargin;
        }
    }
}
